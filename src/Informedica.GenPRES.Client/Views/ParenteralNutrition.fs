namespace Views


module Client = Informedica.GenPRES.Client.Core.Client

#nowarn "1104"

/// Shows the parenteral part of the nutrition page: a collapsible slot per parenteral order with its components, and a
/// button that prints the orders.
module ParenteralNutrition =

    open Informedica.GenPRES.Client.Core.Models
    open Informedica.GenPRES.Client.Core.Helpers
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


    /// Shows one parenteral order in a collapsible panel. The summary shows the administration and a
    /// remove button; the details show the composition and dose type, the components and the
    /// administration fields.
    [<JSX.Component>]
    let private SlotView
        (props:
            {|
                // the id of the card, so one card on the page is open at a time
                cardId: string
                nutritionContext: OrderContext
                plan: OrderPlan
                evaluateContext: string * Api.OrderViewCommand -> unit
                // Called when the recalculation list closes without a selection.
                planRestore: unit -> unit
                localizationTerms: Deferred<string[][]>
                onRemove: (unit -> unit) option
                // DEMO (nutrition layout proposal): the order of the slot is in the plan already.
                prescribed: bool
                // DEMO (issue #2262): the orders counted in the totals in the header
                totalsContexts: OrderContext[]
                // whether a request for the slot is under way, so the card shows the busy layer
                loading: bool
                busy: bool
            |})
        =
        let slot =
            useSlot
                {|
                    nutritionContext = props.nutritionContext
                    plan = props.plan
                    evaluateContext = props.evaluateContext
                    planRestore = props.planRestore
                    localizationTerms = props.localizationTerms
                    busy = props.busy
                    fieldMinWidth = None
                |}

        let context: Global.Context = React.useContext Global.context
        let getTerm = Global.getLocalizedTerm props.localizationTerms context.Localization

        // The controls that send a request also wait while a field counts its step clicks. The page
        // itself stays enabled then, because the counting field is on the page.
        let counting = React.useContext Global.counting
        let held = props.busy || counting.Counting

        let genericFilter = slot.GenericFilter
        let doseTypeFilter = slot.DoseTypeFilter

        // DEMO (nutrition layout proposal): the intake slider sets the dose of a TPN, so its dose is only shown.
        let doseQuantity =
            if props.nutritionContext |> isOneOf [ NutritionCategory.TPN ] then
                slot.DoseQuantityDisplay
            else
                slot.DoseQuantityControl

        // The dose, the rate and the time in the columns of the component rows, stacked as those are.
        // The time has no buttons, so it drops the room for them.
        let administrationRow =
            JSX.jsx
                $"""
            import Box from '@mui/material/Box';
            <Box sx={Components.QuantityField.dropUnusedSlotsSx}>
                <Box sx={cmpRowEndSx}>
                    <Box>
                        {doseQuantity}
                    </Box>
                    <Box sx={cmpMiddleSx}>
                        {slot.RateField}
                    </Box>
                    <Box sx={cmpRightSx}>
                        {slot.TimeDisplay}
                    </Box>
                </Box>
            </Box>
            """

        // The share of the full intake the TPN gives, beside its total volume. The slider sets the
        // dose once the TPN is composed and its dose count has a single value.
        let intakeSlider =
            if props.nutritionContext |> isOneOf [ NutritionCategory.TPN ] then
                Components.IntakeSlider.View
                    {|
                        labelId = $"intake-label-%s{props.nutritionContext.Id}"
                        share = slot.DoseQuantityShare
                        disabled = not slot.CanSetDoseShare || held
                        onCommit = slot.SetDoseQuantityPerc
                        order = box slot.Order
                        texts = ViewHelpers.intakeSliderTexts getTerm
                    |}
            else
                null

        // The total volume sits in the quantity column of the component rows, with the intake slider
        // in the range column.
        let totalVolumeRow =
            JSX.jsx
                $"""
            import Box from '@mui/material/Box';
            import Typography from '@mui/material/Typography';
            <Box sx={cmpRowSx}>
                <Box>
                    <Typography variant="body1">Totaal volume</Typography>
                </Box>
                <Box sx={cmpMiddleSx}>
                    <Box sx={cmpQtySx}>
                        {slot.TotalVolumeDisplay}
                    </Box>
                </Box>
                <Box>
                    {intakeSlider}
                </Box>
            </Box>
            """

        // DEMO (nutrition layout proposal): the slot ends in the reset bar; one button below the page prescribes
        // every slot that is ready
        let actionBar = slot.ResetBar

        // The components with their total volume, as one block.
        let preparationSection =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            <Stack direction="column" spacing={2}>
                {blockTitle "Componenten"}
                {slot.ComponentHeader}
                {slot.ComponentRows |> unbox<seq<ReactElement>> |> React.Fragment}
                {slot.CompositionNotice}
                {totalVolumeRow}
            </Stack>
            """

        // the administration fields under their title, as one block
        let administrationSection =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            <Stack direction="column" spacing={2}>
                {slot.AdministrationHeading}
                {administrationRow}
            </Stack>
            """


        let filterControls =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            <Stack direction="column" spacing={2}>
                {blockTitle "Samenstelling en doseertype"}
                {compositionRow genericFilter doseTypeFilter slot.DoseTypeHint}
                {slot.IndicationFilter}
                {slot.ScenarioNotice}
            </Stack>
            """

        let hasOrder = slot.Order.IsSome

        // The blocks of the slot under each other, with room and a line between them, so each block
        // reads as one part: the composition, then once there is an order the components and the
        // administration.
        let blocks =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            import Divider from '@mui/material/Divider';
            <Stack direction="column" spacing={4} divider={{<Divider flexItem />}} sx={columnsContainerSx}>
                {filterControls}
                {if hasOrder then preparationSection else null}
                {if hasOrder then administrationSection else null}
            </Stack>
            """

        // the bar with reset and prescribe ends the card, once there is an order
        let footer =
            if hasOrder && not props.prescribed then
                slotFooter actionBar
            else
                null

        let expanded, toggle = useCardOpen props.cardId

        let removeButton =
            match props.onRemove with
            | Some onRemove ->
                // The remove button waits during a request, because the plan takes one change at a time.
                Components.RemoveIconButton.View
                    {|
                        label = Terms.``Delete`` |> getTerm "Delete"
                        onRemove = onRemove
                        busy = held
                    |}
            | None -> null

        let summary =
            // DEMO (issue #2262): the header shows the totals with their icons instead of the frequency and dose
            let totalsChips =
                SlotTotals.View
                    {|
                        contexts = props.totalsContexts
                        plan = props.plan
                    |}

            JSX.jsx
                $"""
            import Typography from '@mui/material/Typography';
            import Box from '@mui/material/Box';

            <Box sx={flexOverflowSx}>
                <Typography sx={summaryLabelSx}>{slot.Label}</Typography>
                {totalsChips}
                <Box sx={autoMarginSx}>
                    {if props.prescribed then prescribedChip else null}
                    {removeButton}
                </Box>
            </Box>
            """

        let children = slotBody (if props.prescribed then prescribedBody blocks else blocks) footer

        Components.Disclosure.View
            {|
                isOpen = expanded
                onToggle = toggle
                summary = summary
                children = children
                summaryPlacement = Components.Disclosure.SummaryPlacement.Stacks
                isMobile = slot.IsMobile
                detailsPaddingTop = if slot.IsMobile then None else Some 3
                ariaControls = None
                summaryId = None
                highlightOnlyWhenOpen = true
            |}
        |> busySlotCard props.loading


    /// Shows the parenteral section: a heading with the print button, a collapsible panel per slot, and
    /// the buttons that start a new slot.
    [<JSX.Component>]
    let Section
        (props:
            {|
                plan: OrderPlan
                slots: Client.SlotView list
                nutrition: AppEnv.INutrition
                // True while a change to the plan is under way; no slot can be prescribed then.
                planChanging: bool
                localizationTerms: Deferred<string[][]>
                busy: bool
            |})
        =
        let context: Global.Context = React.useContext Global.context
        let getTerm = Global.getLocalizedTerm props.localizationTerms context.Localization

        // The controls that send a request also wait while a field counts its step clicks. The page
        // itself stays enabled then, because the counting field is on the page.
        let counting = React.useContext Global.counting
        let held = props.busy || counting.Counting

        let printOpen, setPrintOpen = React.useState false

        let plan = props.plan

        let slotsShown =
            props.slots
            |> List.choose (fun slot -> contextOf slot |> Option.map (fun ctx -> slot, ctx))
            |> List.filter (snd >> isOneOf parenteral)

        // The print shows the parenteral orders of the plan, then the parenteral slots on the page, with
        // the totals of the plan and the slots that show a single order.
        let printed =
            Array.append
                (plan.OrderContexts |> Array.filter (isOneOf parenteral))
                (slotsShown |> List.map snd |> List.toArray)

        // A slot that is being prescribed takes no input, its remove button included.
        let slotOf (slot: Client.SlotView, nc: OrderContext) =
            SlotView
                {|
                    cardId = slot.Id
                    nutritionContext = nc
                    plan = plan
                    evaluateContext = fun (_, cmd) -> props.nutrition.SlotCommand(slot.Id, cmd)
                    planRestore = fun () -> props.nutrition.SlotRestore slot.Id
                    localizationTerms = props.localizationTerms
                    onRemove = Some(fun () -> props.nutrition.RemoveSlot slot.Id)
                    prescribed = slot.Prescribed
                    totalsContexts = slot.TotalsContexts
                    loading =
                        match slot.Context with
                        | OrderContextMachine.OrderContextView.Changing _ -> true
                        | _ -> false
                    busy = props.busy || slot.Prescribing
                |}

        let slots = slotsShown |> List.map slotOf |> List.toArray

        let addButtons =
            [|
                NutritionCategory.TPN, Terms.``Nutrition TPN`` |> getTerm "Total Parenteral Nutrition"
                NutritionCategory.Lipid, Terms.``Nutrition Lipids`` |> getTerm "Lipids"
                NutritionCategory.ElectrolyteGlucose,
                Terms.``Nutrition Electrolytes Glucose`` |> getTerm "Electrolytes/Glucose"
            |]
            |> Array.map (fun (category, label) ->
                Components.AddButton.View
                    {|
                        label = label
                        onClick = fun () -> props.nutrition.StartSlot category
                        disabled = held
                    |}
            )

        let printDisabled = printed |> Array.isEmpty

        let printDialog =
            if printOpen then
                let totals = props.nutrition.Totals |> Option.defaultValue plan.Totals

                ParenteralPrint.View
                    {|
                        plan =
                            { plan with
                                OrderContexts = printed
                                Totals = totals
                            }
                        onClose = fun () -> setPrintOpen false
                        title = Terms.``Nutrition Parenteral`` |> getTerm "Parenteral Nutrition"
                        header =
                            Terms.``Nutrition Parenteral Print Header``
                            |> getTerm "INFUSION ORDERS CENTRAL VENOUS CATHETERS"
                        stateLabels = Components.TotalStateIcon.labels getTerm
                        normAdjustedFor =
                            Terms.``Totals Norm Adjusted For``
                            |> getTerm "The norm is adjusted for this patient for"
                    |}
            else
                null

        JSX.jsx
            $"""
        import React from 'react';
        import Stack from '@mui/material/Stack';
        import Typography from '@mui/material/Typography';
        import Button from '@mui/material/Button';
        import PrintIcon from '@mui/icons-material/Print';

        <Stack direction="column" spacing={3}>
            <Stack direction="row" sx={alignCenterSx} spacing={1}>
                <Typography variant="h6">{Terms.``Nutrition Parenteral Section`` |> getTerm "Parenteral"}</Typography>
                <Button color="primary" size="small" disabled={printDisabled} onClick={fun _ -> setPrintOpen true} startIcon={{<PrintIcon />}}>
                    {Terms.Print |> getTerm "Print"}
                </Button>
            </Stack>
            {slots |> unbox<seq<ReactElement>> |> React.Fragment}
            <Stack direction="row" spacing={1}>
                {addButtons |> unbox<seq<ReactElement>> |> React.Fragment}
            </Stack>
            {printDialog}
        </Stack>
        """
