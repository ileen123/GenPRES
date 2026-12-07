namespace Components


/// The icon of a total of volume, energy or a macronutrient (issue #2262). The other totals have no icon.
module TotalIcon =

    open Fable.Core
    open Feliz


    let private iconSx =
        {|
            fontSize = 18
            color = "primary.light"
        |}


    /// The icon of the total with this substance name, as in TotalsDisplay.intakeRows; None for a total without an
    /// icon. The icon is hidden from a screen reader, because the name of the total shows next to it.
    let ofName (name: string) =
        match name with
        | "volume" ->
            JSX.jsx
                $"""
            import WaterDropIcon from '@mui/icons-material/WaterDrop';
            <WaterDropIcon aria-hidden="true" sx={iconSx} />
            """
            |> Some
        | "energie" ->
            JSX.jsx
                $"""
            import BoltIcon from '@mui/icons-material/Bolt';
            <BoltIcon aria-hidden="true" sx={iconSx} />
            """
            |> Some
        | "koolhydraat" ->
            JSX.jsx
                $"""
            import GrainIcon from '@mui/icons-material/Grain';
            <GrainIcon aria-hidden="true" sx={iconSx} />
            """
            |> Some
        | "eiwit" ->
            JSX.jsx
                $"""
            import EggAltIcon from '@mui/icons-material/EggAlt';
            <EggAltIcon aria-hidden="true" sx={iconSx} />
            """
            |> Some
        | "vet" ->
            JSX.jsx
                $"""
            import OilBarrelIcon from '@mui/icons-material/OilBarrel';
            <OilBarrelIcon aria-hidden="true" sx={iconSx} />
            """
            |> Some
        | _ -> None
