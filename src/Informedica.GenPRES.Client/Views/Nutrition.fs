namespace Views


#nowarn "1104"

/// Shows the nutrition page: the patient notice, the enteral section and the parenteral section. Shows no sections
/// without patient data.
module Nutrition =

    open Informedica.GenPRES.Client.Core.Policies
    open Informedica.GenPRES.Client.Core.StateMachines

    open Fable.Core
    open Fable.Core.JsInterop
    open Fable.React
    open Feliz
    open Informedica.GenPRES.Shared
    open Informedica.GenPRES.Shared.Types
    open Informedica.GenPRES.Shared.Models
    open Informedica.GenPRES.Shared.Models.Order
    open Elmish
    open Utils
    open FSharp.Core
    open OrderPlanMachine
    open NutritionSlot


    let private dividerSx =
        {|
            marginTop = 1
            marginBottom = 1
        |}


    let private barSx =
        {|
            display = "flex"
            alignItems = "center"
            justifyContent = "space-between"
            gap = 2
            paddingY = 1.5
            borderBottom = 1
            borderBottomColor = "divider"
            marginBottom = 1
        |}


    /// DEMO (nutrition layout proposal): one prescribe button for the whole page, above the totals, so it is always
    /// in view. It prescribes every slot that is ready and not prescribed yet, one after the other, because the
    /// plan takes one change at a time, and then opens the order plan. A slot that is prescribed stays on the page.
    [<JSX.Component>]
    let PrescribeAll
        (props:
            {|
                nutrition: AppEnv.INutrition
                planChanging: bool
                goToPlan: unit -> unit
            |})
        =
        let slots = props.nutrition.Slots

        let ready =
            slots
            |> List.filter (fun s -> s.PrescribeOrderId.IsSome && not s.Prescribed && not s.Prescribing)

        let prescribedCount = slots |> List.filter _.Prescribed |> List.length

        // the slots still to prescribe while the button runs; None while it does not
        let queue, setQueue = React.useState (None: string list option)
        // the slot sent last, and whether its plan change has started
        let sent = React.useRef (None: string option)
        let sawChanging = React.useRef false

        React.useEffect (fun () ->
            match queue with
            | None -> ()
            | Some q ->
                let slotOf id = slots |> List.tryFind (fun s -> s.Id = id)

                let next () =
                    match q with
                    | [] ->
                        setQueue None
                        props.goToPlan ()
                    | id :: rest ->
                        match slotOf id with
                        | Some s when s.PrescribeOrderId.IsSome && not s.Prescribed ->
                            sent.current <- Some id
                            sawChanging.current <- false
                            props.nutrition.Prescribe(id, s.PrescribeOrderId.Value)
                        | _ -> ()

                        setQueue (Some rest)

                match sent.current with
                | Some id ->
                    if props.planChanging then
                        sawChanging.current <- true

                    if slotOf id |> Option.exists _.Prescribed then
                        sent.current <- None
                        if not props.planChanging then
                            next ()
                    elif sawChanging.current && not props.planChanging then
                        // the plan refused the order: stop, the page shows the error
                        sent.current <- None
                        setQueue None
                | None ->
                    if not props.planChanging then
                        next ()
        )

        let running = queue.IsSome

        let text =
            match ready.Length, prescribedCount with
            | 0, 0 -> "Nog niets klaar om voor te schrijven"
            | 0, p -> $"Alles is voorgeschreven (%i{p})"
            | 1, _ -> "1 onderdeel klaar om voor te schrijven"
            | n, _ -> $"%i{n} onderdelen klaar om voor te schrijven"

        let onClick () = ready |> List.map _.Id |> Some |> setQueue

        let icon =
            if running then
                JSX.jsx
                    $"""
                import CircularProgress from '@mui/material/CircularProgress';
                <CircularProgress size={{16}} color="inherit" />
                """
            else
                JSX.jsx
                    $"""
                import AddIcon from '@mui/icons-material/Add';
                <AddIcon />
                """

        JSX.jsx
            $"""
        import Box from '@mui/material/Box';
        import Button from '@mui/material/Button';
        import Typography from '@mui/material/Typography';

        <Box sx={barSx}>
            <Typography variant="body2" color="text.secondary">{text}</Typography>
            <Button variant="contained" disabled={ready.IsEmpty || running || props.planChanging} onClick={fun _ -> onClick ()} startIcon={icon}>
                Voorschrijven
            </Button>
        </Box>
        """


    [<JSX.Component>]
    let View (props: {| appEnv: obj |}) =
        // The nutrition slots are not in the order plan until they are prescribed. The order plan exists
        // only with patient data.
        let envOrderPlan = AppEnv.asEnv<AppEnv.IOrderPlan> props.appEnv
        let orderPlan = envOrderPlan.OrderPlan
        let nutrition = AppEnv.asEnv<AppEnv.INutrition> props.appEnv

        let localizationTerms = (AppEnv.asEnv<AppEnv.ILocalization> props.appEnv).LocalizationTerms

        // Without patient data, the notice tells what is missing.
        let patientNotice =
            Components.PatientNotice.View
                {|
                    appEnv = props.appEnv
                    needs = PatientReadinessPolicy.Needs.Calculation
                |}

        // True while a request that changes the page is under way. A disabled page only blocks clicks,
        // so the intake effect of a slot, which sends without a click, checks this value itself. A field
        // that counts its step clicks does not disable the page, because the field is on the page; the
        // controls that send a request wait for the count. A prescribe under way does not disable the
        // page: only the slot being prescribed waits, and the other slots can still be composed.
        let busy = (AppEnv.asEnv<AppEnv.IBusy> props.appEnv).Page Global.Pages.Nutrition

        // One card on the page is open at a time. A card that is added opens, and so closes the others.
        let openId, setOpenId = React.useState (None: string option)
        let knownIds = React.useRef (nutrition.Slots |> List.map _.Id |> Set.ofList)
        let slotIds = nutrition.Slots |> List.map _.Id

        React.useEffect (
            (fun () ->
                let ids = slotIds |> Set.ofList
                let added = slotIds |> List.filter (fun id -> knownIds.current |> Set.contains id |> not)
                knownIds.current <- ids

                match added |> List.tryLast with
                | Some id -> setOpenId (Some id)
                | None -> ()
            ),
            [| box (slotIds |> String.concat ",") |]
        )

        // the values the user cannot change show as chips on this page
        let provideChips (el: JSX.Element) : JSX.Element =
            Components.QuantityField.chipWhenFixed.Provider(true, React.Fragment [ unbox el ])
            |> unbox

        let openCard: OpenCard =
            {
                OpenId = openId
                SetOpen = setOpenId
            }

        let content =
            match orderPlan with
            | OrderPlanView.Settled(plan, _)
            | OrderPlanView.Changing(plan, _) ->
                let sectionProps =
                    {|
                        plan = plan
                        slots = nutrition.Slots
                        nutrition = nutrition
                        planChanging = orderPlan.IsChanging
                        localizationTerms = localizationTerms
                        busy = busy
                    |}

                let lines = LinesNutrition.Section {| localizationTerms = localizationTerms |}
                let enteral = EnteralNutrition.Section sectionProps
                let parenteral = ParenteralNutrition.Section sectionProps

                JSX.jsx
                    $"""
                import Stack from '@mui/material/Stack';
                import Divider from '@mui/material/Divider';

                <Stack direction="column" spacing={4}>
                    {lines}
                    <Divider sx={dividerSx} />
                    {enteral}
                    <Divider sx={dividerSx} />
                    {parenteral}
                </Stack>
                """
            | OrderPlanView.NoPatientData -> null

        JSX.jsx
            $"""
        import Box from '@mui/material/Box';

        <Box>
            {patientNotice}
            {content |> provideOpenCard openCard |> provideChips}
        </Box>
        """
