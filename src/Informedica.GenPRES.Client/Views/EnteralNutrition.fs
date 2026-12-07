namespace Views


#nowarn "1104"

/// Shows the enteral part of the nutrition page: one collapsible section with the feeding slots, each with its fields
/// on one row and its supplements.
module EnteralNutrition =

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


    /// Lays out the fields of a feeding or a supplement on one row: the first item, the frequency, the
    /// dose quantity and the dose per time, so a feeding and its supplements share the same columns.
    /// When the row is narrower than the items need, all items stack in one column; they never wrap
    /// part of the way and never scroll sideways. A container query on the row width decides this, not
    /// the window width. A field that has no buttons here drops the room for them.
    let private fieldRow
        (first: JSX.Element)
        (frequency: JSX.Element)
        (doseQuantity: JSX.Element)
        (dosePerTime: JSX.Element)
        (action: JSX.Element)
        =
        let containerSx =
            {| Components.QuantityField.dropUnusedSlotsSx with
                containerType = "inline-size"
                width = "100%"
            |}

        // The least row width: the first item with the room for a severity mark, the frequency with its
        // inner buttons, the dose with all its buttons, the dose per time without buttons, the column of
        // the remove button, and the gaps.
        let rowWidth =
            200
            + Components.QuantityField.markWidth
            + Components.QuantityField.fieldWidthInnerSlots
            + Components.QuantityField.fieldWidth
            + Components.QuantityField.fieldWidthWithoutSlots
            + 40
            + 4 * 16

        let flexSx =
            createObj
                [
                    "display" ==> "flex"
                    "flexWrap" ==> "nowrap"
                    "gap" ==> 2
                    "alignItems" ==> "flex-end"
                    $"@container (max-width: %i{rowWidth - 1}px)"
                    ==> {|
                            flexDirection = "column"
                            alignItems = "stretch"
                        |}
                ]

        // The first item reserves the room for a severity mark, as the fields do, so all gaps look the
        // same.
        let itemSx =
            {|
                flex = "1 1 0%"
                minWidth = 200
                paddingRight = $"%i{Components.QuantityField.markWidth}px"
                ``& .MuiFormControl-root`` = {| width = "100%" |}
                ``& .MuiAutocomplete-root`` = {| minWidth = "unset" |}
            |}

        // Each column has the least width of the widest form of its field, whatever buttons the field
        // shows, so a feeding and its supplements get the same columns: the frequency with its inner
        // buttons, whether it is selected or stepped; the dose with all its buttons; the dose per time
        // without buttons.
        let columnSx minWidth =
            {|
                flex = "1 1 0%"
                minWidth = minWidth
            |}

        let frequencyItemSx = columnSx Components.QuantityField.fieldWidthInnerSlots
        let doseQuantityItemSx = columnSx Components.QuantityField.fieldWidth
        let dosePerTimeItemSx = columnSx Components.QuantityField.fieldWidthWithoutSlots

        // The last column holds the remove button of a supplement, at the right edge where the remove
        // button of the feeding stands in its heading; the feeding row leaves it empty, so the columns
        // of the feeding and its supplements stay in line.
        let actionItemSx =
            {|
                flex = "0 0 40px"
                display = "flex"
                justifyContent = "flex-end"
                alignItems = "center"
                minHeight = 40
            |}

        JSX.jsx
            $"""
        import Box from '@mui/material/Box';
        <Box sx={containerSx}>
            <Box sx={flexSx}>
                <Box sx={itemSx}>
                    {first}
                </Box>
                <Box sx={frequencyItemSx}>
                    {frequency}
                </Box>
                <Box sx={doseQuantityItemSx}>
                    {doseQuantity}
                </Box>
                <Box sx={dosePerTimeItemSx}>
                    {dosePerTime}
                </Box>
                <Box sx={actionItemSx}>
                    {action}
                </Box>
            </Box>
        </Box>
        """


    /// Shows one supplement offer that is switched on: its name with a remove button that switches it
    /// off, then the frequency, the dose and the dose per time in the columns of the feeding. It has no
    /// filters, because the link rule sets the composition, indication and dose type, and a nutrition
    /// order has no form to select.
    [<JSX.Component>]
    let private OfferView
        (props:
            {|
                offer: OrderContextMachine.LinkedOffer
                index: int
                slotId: string
                nutrition: AppEnv.INutrition
                plan: OrderPlan
                localizationTerms: Deferred<string[][]>
                busy: bool
            |})
        =
        let slot =
            useSlot
                {|
                    nutritionContext = props.offer.Context
                    plan = props.plan
                    evaluateContext = fun (_, cmd) -> props.nutrition.OfferCommand(props.slotId, props.index, cmd)
                    planRestore = fun () -> props.nutrition.SlotRestore props.slotId
                    localizationTerms = props.localizationTerms
                    busy = props.busy
                    fieldMinWidth = None
                |}

        let context: Global.Context = React.useContext Global.context
        let getTerm = Global.getLocalizedTerm props.localizationTerms context.Localization

        let counting = React.useContext Global.counting
        let waiting = props.busy || counting.Counting

        let bin =
            Components.RemoveIconButton.View
                {|
                    label = Terms.``Delete`` |> getTerm "Delete"
                    onRemove =
                        fun () ->
                            props.nutrition.TurnOffer(props.slotId, props.index, OrderContextMachine.OfferSwitch.Off)
                    busy = waiting
                |}

        let nameSx =
            {|
                display = "flex"
                alignItems = "center"
                minHeight = 40
            |}

        let name =
            JSX.jsx
                $"""
            import Box from '@mui/material/Box';
            import Typography from '@mui/material/Typography';

            <Box sx={nameSx}>
                <Typography>{OrderContextText.offerName props.offer.Context}</Typography>
            </Box>
            """

        JSX.jsx
            $"""
        import Stack from '@mui/material/Stack';
        <Stack direction="column" spacing={1}>
            {slot.ScenarioNotice}
            {fieldRow name slot.FrequencyControl slot.DoseQuantityControl slot.DosePerTimeAdjustDisplay bin}
        </Stack>
        """


    /// Shows the button that adds a supplement. It opens a menu with the names of the offers that are
    /// switched off; a selection switches that offer on. The menu is anchored to the box around the button.
    [<JSX.Component>]
    let private AddOfferMenu
        (props:
            {|
                label: string
                // The offers that are switched off, each with its index among all offers of the slot.
                offers: (int * string)[]
                onPick: int -> unit
                disabled: bool
            |})
        =
        let anchor = React.useElementRef ()
        let isOpen, setOpen = React.useState false

        let handleClose _ = setOpen false

        let pick index _ =
            setOpen false
            props.onPick index

        let items =
            props.offers
            |> Array.map (fun (index, name) ->
                JSX.jsx
                    $"""
                import MenuItem from '@mui/material/MenuItem';
                <MenuItem key={index} onClick={pick index}>{name}</MenuItem>
                """
            )

        let addButton =
            Components.AddButton.View
                {|
                    label = props.label
                    onClick = fun () -> setOpen true
                    disabled = props.disabled
                |}

        JSX.jsx
            $"""
        import React from 'react';
        import Box from '@mui/material/Box';
        import Menu from '@mui/material/Menu';

        <React.Fragment>
            <Box component="span" ref={anchor}>
                {addButton}
            </Box>
            <Menu anchorEl={anchor.current} open={isOpen} onClose={handleClose}>
                {items |> unbox<seq<ReactElement>> |> React.Fragment}
            </Menu>
        </React.Fragment>
        """


    /// Shows one feeding: its name with a remove button, the filters, the frequency, the dose and the dose
    /// per time on one row, the supplements its link rules offer, and the bar with the prescribe button.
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
                // The offers of the feeding that are switched on.
                offers: JSX.Element[]
                // The button with the menu of the offers that are switched off; None when every offer is on.
                addOffer: JSX.Element option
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

        let genericFilter = slot.GenericFilter
        let frequencyControl = slot.FrequencyControl
        let doseQtyControl = slot.DoseQuantityControl
        let dosePerTimeAdjDisplay = slot.DosePerTimeAdjustDisplay

        let frequencyDoseRow = fieldRow genericFilter frequencyControl doseQtyControl dosePerTimeAdjDisplay null

        let context: Global.Context = React.useContext Global.context
        let getTerm = Global.getLocalizedTerm props.localizationTerms context.Localization

        let offersHeading =
            if props.offers |> Array.isEmpty && props.addOffer.IsNone then
                null
            else
                Terms.``Nutrition Enteral Supplements``
                |> getTerm "Enteral supplements"
                |> blockTitle

        let hasOrder = slot.Order.IsSome

        // The choice of the feeding as one block, as in the parenteral cards. Once there is an order,
        // the composition filter moves into the row with the fields.
        let filterControls =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            <Stack direction="column" spacing={2}>
                {blockTitle "Samenstelling en doseertype"}
                {if hasOrder then
                     slot.DoseTypeFilter
                 else
                     compositionRow genericFilter slot.DoseTypeFilter slot.DoseTypeHint}
                {slot.IndicationFilter}
                {slot.ScenarioNotice}
            </Stack>
            """

        // the administration fields under their title, as one block
        let administrationSection =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            <Stack direction="column" spacing={2}>
                {slot.AdministrationHeading}
                {frequencyDoseRow}
                {slot.RateControl}
            </Stack>
            """

        // the supplements of the feeding with the button that adds one, as one block
        let offersSection =
            if props.offers |> Array.isEmpty && props.addOffer.IsNone then
                null
            else
                JSX.jsx
                    $"""
                import Stack from '@mui/material/Stack';
                import Box from '@mui/material/Box';
                <Stack direction="column" spacing={2}>
                    {Terms.``Nutrition Enteral Supplements``
                     |> getTerm "Enteral supplements"
                     |> blockTitle}
                    {props.offers |> unbox<seq<ReactElement>> |> React.Fragment}
                    <Box>
                        {props.addOffer |> Option.defaultValue null}
                    </Box>
                </Stack>
                """

        // Once there is an order, the composition moves into the row with the fields; the block is left
        // out when nothing else is in it.
        let filterBlock =
            if
                hasOrder
                && isNull slot.DoseTypeFilter
                && isNull slot.IndicationFilter
                && isNull slot.ScenarioNotice
            then
                null
            else
                filterControls

        // The blocks of the card under each other, with room and a line between them, as in the
        // parenteral cards.
        let blocks =
            JSX.jsx
                $"""
            import Stack from '@mui/material/Stack';
            import Divider from '@mui/material/Divider';
            <Stack direction="column" spacing={4} divider={{<Divider flexItem />}} sx={columnsContainerSx}>
                {filterBlock}
                {if hasOrder then administrationSection else null}
                {if hasOrder then offersSection else null}
            </Stack>
            """

        // DEMO (nutrition layout proposal): the reset bar ends the card, once there is an order; one button
        // below the page prescribes every slot that is ready
        let footer =
            if hasOrder && not props.prescribed then
                slot.ResetBar |> slotFooter
            else
                null

        // The controls that send a request also wait while a field counts its step clicks. The page
        // itself stays enabled then, because the counting field is on the page.
        let counting = React.useContext Global.counting
        let waiting = props.busy || counting.Counting

        let expanded, toggle = useCardOpen props.cardId

        let removeButton =
            match props.onRemove with
            | Some onRemove ->
                // The remove button waits during a request, because the plan takes one change at a time.
                Components.RemoveIconButton.View
                    {|
                        label = Terms.``Delete`` |> getTerm "Delete"
                        onRemove = onRemove
                        busy = waiting
                    |}
            | None -> null

        // The summary of the card shows the chosen feeding, or the category before one is chosen, its
        // administration, and the remove button at the right edge, as in the parenteral cards.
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
                <Typography sx={summaryLabelSx}>{props.nutritionContext.Filter.Generic |> Option.defaultValue slot.Label}</Typography>
                {totalsChips}
                <Box sx={autoMarginSx}>
                    {if props.prescribed then prescribedChip else null}
                    {removeButton}
                </Box>
            </Box>
            """

        Components.Disclosure.View
            {|
                isOpen = expanded
                onToggle = toggle
                summary = summary
                children = slotBody (if props.prescribed then prescribedBody blocks else blocks) footer
                summaryPlacement = Components.Disclosure.SummaryPlacement.Stacks
                isMobile = slot.IsMobile
                detailsPaddingTop = if slot.IsMobile then None else Some 3
                ariaControls = None
                summaryId = None
                highlightOnlyWhenOpen = true
            |}
        |> busySlotCard props.loading


    /// Shows the enteral section: a card per feeding slot, as the parenteral section shows a card per
    /// slot, and below them the button that starts a feeding slot. A supplement is offered inside a
    /// feeding slot and is not started on its own.
    [<JSX.Component>]
    let Section
        (props:
            {|
                plan: OrderPlan
                slots: Informedica.GenPRES.Client.Core.Client.SlotView list
                nutrition: AppEnv.INutrition
                // True while a change to the plan is under way; no slot can be prescribed then.
                planChanging: bool
                localizationTerms: Deferred<string[][]>
                busy: bool
            |})
        =
        let context: Global.Context = React.useContext Global.context
        let getTerm = Global.getLocalizedTerm props.localizationTerms context.Localization

        let plan = props.plan

        // The controls that send a request also wait while a field counts its step clicks. The page
        // itself stays enabled then, because the counting field is on the page.
        let counting = React.useContext Global.counting
        let waiting = props.busy || counting.Counting

        let slotsShown =
            props.slots
            |> List.choose (fun slot -> contextOf slot |> Option.map (fun ctx -> slot, ctx))
            |> List.filter (snd >> isOneOf enteral)

        // A slot that is being prescribed takes no input, its remove button and its offers included.
        let slotOf (slot: Informedica.GenPRES.Client.Core.Client.SlotView, nc: OrderContext) =
            let busy = props.busy || slot.Prescribing

            // Each offer with its index among the offers of the slot; the commands name an offer by
            // this index.
            let offersOn, offersOff =
                slot.Offers
                |> Array.indexed
                |> Array.partition (fun (_, offer) -> offer.Switch = OrderContextMachine.OfferSwitch.On)

            let offers =
                offersOn
                |> Array.map (fun (index, offer) ->
                    let view =
                        OfferView
                            {|
                                offer = offer
                                index = index
                                slotId = slot.Id
                                nutrition = props.nutrition
                                plan = plan
                                localizationTerms = props.localizationTerms
                                busy = busy
                            |}

                    JSX.jsx
                        $"""
                    import React from 'react';
                    <React.Fragment key={index}>{view}</React.Fragment>
                    """
                )

            let addOffer =
                if offersOff |> Array.isEmpty then
                    None
                else
                    AddOfferMenu
                        {|
                            label = Terms.``Nutrition Add Supplement`` |> getTerm "Add supplement"
                            offers =
                                offersOff
                                |> Array.map (fun (index, offer) -> index, OrderContextText.offerName offer.Context)
                            onPick =
                                fun index ->
                                    props.nutrition.TurnOffer(slot.Id, index, OrderContextMachine.OfferSwitch.On)
                            disabled = busy || waiting
                        |}
                    |> Some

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
                    offers = offers
                    addOffer = addOffer
                    busy = busy
                |}

        let slots = slotsShown |> List.map slotOf |> List.toArray

        let feedingAddButton =
            Components.AddButton.View
                {|
                    label = Terms.``Nutrition Enteral Feeding`` |> getTerm "Enteral feeding"
                    onClick = fun () -> props.nutrition.StartSlot NutritionCategory.EnteralFeeding
                    disabled = waiting
                |}

        JSX.jsx
            $"""
        import React from 'react';
        import Stack from '@mui/material/Stack';
        import Typography from '@mui/material/Typography';

        <Stack direction="column" spacing={3}>
            <Typography variant="h6">{Terms.``Nutrition Enteral Section`` |> getTerm "Enteral"}</Typography>
            {slots |> unbox<seq<ReactElement>> |> React.Fragment}
            <Stack direction="row" spacing={1}>
                {feedingAddButton}
            </Stack>
        </Stack>
        """
