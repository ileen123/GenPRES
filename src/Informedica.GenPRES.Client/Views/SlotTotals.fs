namespace Views


/// DEMO (issue #2262 on the nutrition layout proposal): the daily volume, energy, carbohydrate, protein and fat of one
/// nutrition slot, as chips with an icon in the header of its card. The card asks the server for the totals of its own
/// order itself, outside the state machines; a real build would load them as the other totals are loaded.
module SlotTotals =

    open Fable.Core
    open Fable.Core.JsInterop
    open Fable.Remoting.Client
    open Feliz
    open Informedica.GenPRES.Shared
    open Informedica.GenPRES.Shared.Types
    open Informedica.GenPRES.Client.Core.Models


    let private serverApi =
        Remoting.createApi ()
        |> Remoting.withRouteBuilder Api.routerPaths
        |> Remoting.buildProxy<Api.IServerApi>


    // the totals with an icon, as substance names of the rows in the totals view
    let private substances = [| "volume"; "energie"; "koolhydraat"; "eiwit"; "vet" |]


    let private rowSx =
        {|
            display = "inline-flex"
            alignItems = "center"
            flexWrap = "wrap"
            gap = 2
        |}


    // the chip gives its icon its own colour, so the icon colour is set here again
    let private chipSx =
        createObj [ "fontWeight" ==> "bold"; "& .MuiChip-icon" ==> {| color = "primary.light" |} ]


    /// The totals of the order of the slot with its linked orders turned on, as the totals of the page count them; None
    /// while the slot is not narrowed to a single order, or before the server answers.
    let private useTotals (contexts: OrderContext[]) (plan: OrderPlan) =
        let totals, setTotals = React.useState (None: Totals option)
        let any = contexts.Length > 0

        let key =
            if any then
                JS.JSON.stringify ((contexts |> Array.map _.Scenarios, plan.Norms))
            else
                ""

        React.useEffect (
            (fun () ->
                if not any then
                    setTotals None
                else
                    async {
                        let! result =
                            serverApi.processTotals
                                {
                                    Api.Request.Opened = None
                                    Api.Request.Command =
                                        {
                                            PatientData = plan.PatientData
                                            OrderContexts = contexts
                                            Norms = plan.Norms
                                        }
                                }

                        match result with
                        | Ok reply -> setTotals (Some reply.Response.Totals)
                        | Error _ -> setTotals None
                    }
                    |> Async.StartImmediate
            ),
            [| box key |]
        )

        totals


    /// The chips of the totals of the order of the slot, each with the icon of its total and without its name; the
    /// name is in the tooltip and is read by a screen reader.
    [<JSX.Component>]
    let View
        (props:
            {|
                contexts: OrderContext[]
                plan: OrderPlan
            |})
        =
        let totals = useTotals props.contexts props.plan

        // a total that is not calculated or is 0 is left out of the header; the totals view below still shows it
        let chipOf name =
            let items =
                totals
                |> Option.map (fun totals -> TotalsDisplay.substanceToField totals name)
                |> Option.defaultValue [||]

            let isZero = items.Length < 2 || (items[0] |> ViewHelpers.textItemText |> String.trim) = "0"

            if isZero then
                None
            else
                // the last item is the norm, which the header leaves out
                let value =
                    items[0 .. items.Length - 2]
                    |> Array.map ViewHelpers.textItemText
                    |> String.concat ""

                let icon =
                    Components.TotalIcon.ofName name
                    |> Option.map unbox<ReactElement>
                    |> Option.defaultValue null

                let ariaLabel = $"%s{name}: %s{value}"

                JSX.jsx
                    $"""
                import Tooltip from '@mui/material/Tooltip';
                import Chip from '@mui/material/Chip';

                <Tooltip key={name} title={name}>
                    <Chip icon={icon} label={value} aria-label={ariaLabel} variant="outlined" size="small" sx={chipSx} />
                </Tooltip>
                """
                |> Some

        let chips = substances |> Array.choose chipOf

        JSX.jsx
            $"""
        import React from 'react';
        import Box from '@mui/material/Box';

        <Box sx={rowSx}>
            {chips |> unbox<seq<ReactElement>> |> React.Fragment}
        </Box>
        """
        |> unbox
