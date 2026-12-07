namespace Views


/// DEMO: a birthday greeting for Casper. When the app opens, confetti falls behind a dialog that congratulates him;
/// OK closes both and the prototype shows as usual.
module Birthday =

    open Fable.Core
    open Fable.Core.JsInterop
    open Feliz


    let private colors =
        [|
            "primary.main"
            "secondary.main"
            "success.main"
            "warning.main"
            "error.main"
            "info.main"
        |]


    // the confetti lies over the whole screen and above the dialog, without catching a click
    let private layerSx =
        createObj
            [
                "position" ==> "fixed"
                "inset" ==> 0
                "overflow" ==> "hidden"
                "pointerEvents" ==> "none"
                "zIndex" ==> 2000
                "@keyframes confettiFall"
                ==> {|
                        ``0%`` = {| transform = "translateY(-10vh) rotate(0deg)" |}
                        ``100%`` = {| transform = "translateY(110vh) rotate(720deg)" |}
                    |}
            ]


    let private titleSx =
        {|
            fontSize = "1.75rem"
            fontWeight = "bold"
            textAlign = "center"
        |}


    // one piece of confetti: where it falls, how fast, when it starts, its colour and its shape
    let private pieceSx (random: System.Random) i =
        let wide = random.Next(2) = 0

        {|
            position = "absolute"
            top = "-5vh"
            left = $"%i{random.Next(100)}%%"
            width = if wide then 10 else 6
            height = if wide then 6 else 14
            borderRadius = if i % 5 = 0 then "50%" else "2px"
            backgroundColor = colors[i % colors.Length]
            animation =
                $"confettiFall %.1f{3.0 + random.NextDouble() * 3.0}s linear %.1f{random.NextDouble() * 4.0}s infinite"
        |}


    [<JSX.Component>]
    let View () =
        let isOpen, setOpen = React.useState true

        let pieces =
            React.useMemo (
                (fun () ->
                    let random = System.Random()

                    Array.init
                        150
                        (fun i ->
                            let sx = pieceSx random i

                            JSX.jsx
                                $"""
                        import Box from '@mui/material/Box';
                        <Box key={i} sx={sx} />
                        """
                        )
                ),
                [||]
            )

        if not isOpen then
            null
        else
            JSX.jsx
                $"""
            import React from 'react';
            import Box from '@mui/material/Box';
            import Dialog from '@mui/material/Dialog';
            import DialogContent from '@mui/material/DialogContent';
            import DialogActions from '@mui/material/DialogActions';
            import Typography from '@mui/material/Typography';
            import Button from '@mui/material/Button';

            <React.Fragment>
                <Dialog open={true} maxWidth="xs" fullWidth={true}>
                    <DialogContent>
                        <Typography sx={titleSx}>🎉 Gefeliciteerd Casper! 🎂</Typography>
                    </DialogContent>
                    <DialogActions>
                        <Button variant="contained" onClick={fun _ -> setOpen false} autoFocus={true}>OK</Button>
                    </DialogActions>
                </Dialog>
                <Box sx={layerSx}>
                    {pieces |> unbox<seq<ReactElement>> |> React.Fragment}
                </Box>
            </React.Fragment>
            """
            |> unbox
