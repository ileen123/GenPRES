namespace Views


#nowarn "1104"

/// DEMO ONLY: a Lines section that shows how flushes of lines (issue #2227) could look on the
/// nutrition page, in the same cards as the enteral and parenteral sections. It calculates nothing:
/// a line card holds a fixed example, and nothing is sent to the server or added to the totals.
module LinesNutrition =

    open Informedica.GenPRES.Client.Core.Models
    open Informedica.GenPRES.Client.Core.Helpers

    open Fable.Core
    open Fable.Core.JsInterop
    open Fable.React
    open Feliz
    open Informedica.GenPRES.Shared
    open Utils
    open NutritionSlot


    let private lineKinds = [| "Arteriële lijn"; "Centraal veneuze lijn (CVL)"; "Perifeer infuus (PVL)" |]

    let private fieldsRowSx =
        createObj
            [
                "display" ==> "grid"
                "gridTemplateColumns" ==> "minmax(0, 1fr)"
                "gap" ==> 3
                "alignItems" ==> "start"
                columnsQuery ==> {| gridTemplateColumns = "minmax(0, 1fr) minmax(0, 1fr)" |}
                "& .MuiFormControl-root" ==> {| width = "100%" |}
            ]

    let private chipFieldSx =
        {|
            display = "flex"
            flexDirection = "column"
            gap = 0.5
        |}

    let private chipRowSx =
        {|
            display = "flex"
            alignItems = "center"
            minHeight = "56px"
        |}


    /// One line with an example flush. The line kind can be picked, the rest is fixed.
    [<JSX.Component>]
    let private LineCard
        (props:
            {|
                cardId: string
                getTerm: string -> Terms -> string
                onRemove: unit -> unit
            |})
        =
        let kind, setKind = React.useState lineKinds[0]
        let expanded, toggle = useCardOpen props.cardId

        let kindItems =
            lineKinds
            |> Array.map (fun k ->
                JSX.jsx
                    $"""
                import MenuItem from '@mui/material/MenuItem';
                <MenuItem key={k} value={k}>{k}</MenuItem>
                """
            )

        let solutionName = "Heparine 1 IE/mL in NaCl 0,9%"

        let onKindChange (e: Browser.Types.Event) = setKind (e.target?value)

        let lineBlock =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            import Box from '@mui/material/Box';
            import TextField from '@mui/material/TextField';
            import MenuItem from '@mui/material/MenuItem';
            <Stack direction="column" spacing={2}>
                {blockTitle "Lijn en oplossing"}
                <Box sx={fieldsRowSx}>
                    <TextField select label="Lijn" value={kind} onChange={onKindChange}>
                        {kindItems}
                    </TextField>
                    <TextField select label="Oplossing" value="hep">
                        <MenuItem value="hep">{solutionName}</MenuItem>
                    </TextField>
                </Box>
            </Stack>
            """

        let unit =
            JSX.jsx
                $"""
            import InputAdornment from '@mui/material/InputAdornment';
            <InputAdornment position="end">mL/uur</InputAdornment>
            """

        let rateSlotProps = {| input = {| endAdornment = unit |} |}
        // the dose follows from the rate, so it is shown as a result, like the read-only values of the other cards
        let doseChip =
            Components.ValueChip.View
                {|
                    value = "4,8 mL/kg/dag"
                    severity = Severity.Normal
                    label = None
                |}

        let doseField =
            JSX.jsx
                $"""
            import Box from '@mui/material/Box';
            import Typography from '@mui/material/Typography';
            <Box sx={chipFieldSx}>
                <Typography variant="caption" color="text.secondary">dosering</Typography>
                <Box sx={chipRowSx}>{doseChip}</Box>
            </Box>
            """

        let administrationBlock =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            import Box from '@mui/material/Box';
            import TextField from '@mui/material/TextField';
            <Stack direction="column" spacing={2}>
                {blockTitle "Toediening"}
                <Box sx={fieldsRowSx}>
                    <TextField label="infuussnelheid" defaultValue="1" slotProps={rateSlotProps} />
                    {doseField}
                </Box>
            </Stack>
            """

        let blocks =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            import Divider from '@mui/material/Divider';
            <Stack direction="column" spacing={4} divider={{<Divider flexItem />}} sx={columnsContainerSx}>
                {lineBlock}
                {administrationBlock}
            </Stack>
            """

        let resetAction: Components.ActionBar.Action =
            {|
                label = Terms.Reset |> props.getTerm "Reset"
                kind = Components.ActionBar.Kind.Secondary
                onClick = ignore
                disabled = false
                icon = Some Mui.Icons.RefreshIcon
            |}

        let footer = Components.ActionBar.View {| actions = [| resetAction |] |} |> slotFooter

        let removeButton =
            Components.RemoveIconButton.View
                {|
                    label = Terms.``Delete`` |> props.getTerm "Delete"
                    onRemove = props.onRemove
                    busy = false
                |}

        let summary =
            let adminSummary =
                Components.AdministrationSummary.View
                    {|
                        name = "Heparine"
                        parts =
                            [|
                                {|
                                    text = "1 mL/uur"
                                    severity = Severity.Normal
                                |}
                                {|
                                    text = "24 mL/dag"
                                    severity = Severity.Normal
                                |}
                                {|
                                    text = "4,8 mL/kg/dag"
                                    severity = Severity.Normal
                                |}
                            |]
                    |}

            JSX.jsx
                $"""
            import Typography from '@mui/material/Typography';
            import Box from '@mui/material/Box';

            <Box sx={flexOverflowSx}>
                <Typography sx={summaryLabelSx}>{kind}</Typography>
                {adminSummary}
                <Box sx={autoMarginSx}>
                    {removeButton}
                </Box>
            </Box>
            """

        Components.Disclosure.View
            {|
                isOpen = expanded
                onToggle = toggle
                summary = summary
                children = slotBody blocks footer
                summaryPlacement = Components.Disclosure.SummaryPlacement.Stacks
                isMobile = false
                detailsPaddingTop = Some 3
                ariaControls = None
                summaryId = None
                highlightOnlyWhenOpen = true
            |}
        |> slotCard


    /// The Lines section: a card per line and, below them, the button that adds one.
    [<JSX.Component>]
    let Section (props: {| localizationTerms: Deferred<string[][]> |}) =
        let context: Global.Context = React.useContext Global.context
        let getTerm = Global.getLocalizedTerm props.localizationTerms context.Localization
        let oc = React.useContext openCard

        let lines, setLines = React.useState ([]: int list)
        let next, setNext = React.useState 1

        let cardIdOf n = $"lijn-%i{n}"

        let add () =
            setLines (lines @ [ next ])
            oc.SetOpen(Some(cardIdOf next))
            setNext (next + 1)

        let cards =
            lines
            |> List.map (fun n ->
                let card =
                    LineCard
                        {|
                            cardId = cardIdOf n
                            getTerm = getTerm
                            onRemove = fun () -> setLines (lines |> List.filter ((<>) n))
                        |}

                JSX.jsx
                    $"""
                import React from 'react';
                <React.Fragment key={n}>{card}</React.Fragment>
                """
            )
            |> List.toArray

        let addButton =
            Components.AddButton.View
                {|
                    label = "Lijn"
                    onClick = add
                    disabled = false
                |}

        JSX.jsx
            $"""
        import React from 'react';
        import Stack from '@mui/material/Stack';
        import Typography from '@mui/material/Typography';

        <Stack direction="column" spacing={3}>
            <Typography variant="h6">Lijnen</Typography>
            {cards |> unbox<seq<ReactElement>> |> React.Fragment}
            <Stack direction="row" spacing={1}>
                {addButton}
            </Stack>
        </Stack>
        """
