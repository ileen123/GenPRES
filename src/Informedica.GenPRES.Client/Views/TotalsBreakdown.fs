namespace Views


/// DEMO (issue #2262 on the nutrition layout proposal): what each order adds to the totals of volume, energy,
/// carbohydrate, protein and fat, shown when the pointer rests on the name of such a total. The page asks the server for
/// the totals of each order of its totals query on its own, outside the state machines; a real build would load them
/// as the other totals are loaded.
module TotalsBreakdown =

    open Fable.Core
    open Fable.Remoting.Client
    open Feliz
    open Informedica.GenPRES.Shared
    open Informedica.GenPRES.Shared.Types
    open Informedica.GenPRES.Client.Core.Models


    let private serverApi =
        Remoting.createApi ()
        |> Remoting.withRouteBuilder Api.routerPaths
        |> Remoting.buildProxy<Api.IServerApi>


    // the name of an order: its generic, or else the name of its scenario
    let private nameOf (ctx: OrderContext) =
        match ctx.Filter.Generic, ctx.Scenarios with
        | Some generic, _ -> generic
        | None, [| sc |] -> sc.Name
        | _ -> "order"


    /// The totals of each order in the query, with the name of the order; empty without a query or before the server
    /// answers.
    let useOrderTotals (query: Api.TotalsQuery option) =
        let totals, setTotals = React.useState ([||]: (string * Totals)[])

        let key =
            query
            |> Option.map (fun q -> JS.JSON.stringify ((q.OrderContexts |> Array.map _.Scenarios, q.Norms)))
            |> Option.defaultValue ""

        React.useEffect (
            (fun () ->
                match query with
                | None -> setTotals [||]
                | Some q ->
                    q.OrderContexts
                    |> Array.map (fun ctx ->
                        async {
                            let! result =
                                serverApi.processTotals
                                    {
                                        Api.Request.Opened = None
                                        Api.Request.Command = { q with OrderContexts = [| ctx |] }
                                    }

                            return
                                match result with
                                | Ok reply -> Some(nameOf ctx, reply.Response.Totals)
                                | Error _ -> None
                        }
                    )
                    |> Async.Parallel
                    |> fun all ->
                        async {
                            let! answers = all
                            setTotals (answers |> Array.choose id)
                        }
                    |> Async.StartImmediate
            ),
            [| box key |]
        )

        totals


    /// For the substance name of a total, the name of each order with a value that is not 0, with that value without
    /// the norm.
    let partsOf (orderTotals: (string * Totals)[]) (name: string) =
        orderTotals
        |> Array.choose (fun (order, totals) ->
            let items = TotalsDisplay.substanceToField totals name

            if items.Length < 2 || (items[0] |> ViewHelpers.textItemText |> String.trim) = "0" then
                None
            else
                let value =
                    items[0 .. items.Length - 2]
                    |> Array.map ViewHelpers.textItemText
                    |> String.concat ""

                Some(order, value)
        )
