/// Skrivbordsappen: Avalonia + FuncUI enligt Model–View–Update (Elmish).
///
/// Hela appens tillstånd är ett oföränderligt värde (`Model`). Händelser
/// blir meddelanden (`Msg`) som `update` omvandlar till ett nytt tillstånd,
/// och `view` beskriver gränssnittet som en funktion av tillståndet.
module Microsim.App.Program

open Avalonia
open Avalonia.Controls
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.FuncUI.Hosts
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Themes.Fluent
open Elmish
open Avalonia.FuncUI.Elmish

module Shell =
    type Model = { Title: string }

    type Msg = | NoOp

    let init () : Model = { Title = "Microsim" }

    let update (msg: Msg) (model: Model) : Model =
        match msg with
        | NoOp -> model

    let view (model: Model) (_dispatch: Msg -> unit) : IView =
        TextBlock.create [
            TextBlock.text $"{model.Title}: skelett, ingen simulering ännu"
            TextBlock.horizontalAlignment HorizontalAlignment.Center
            TextBlock.verticalAlignment VerticalAlignment.Center
        ]

type MainWindow() as this =
    inherit HostWindow()
    do
        base.Title <- "Microsim"
        base.Width <- 900.0
        base.Height <- 600.0

        Program.mkSimple Shell.init Shell.update Shell.view
        |> Program.withHost this
        |> Program.run

type App() =
    inherit Application()

    override this.Initialize() =
        this.Styles.Add(FluentTheme())

    override this.OnFrameworkInitializationCompleted() =
        match this.ApplicationLifetime with
        | :? IClassicDesktopStyleApplicationLifetime as desktop ->
            desktop.MainWindow <- MainWindow()
        | _ -> ()

[<EntryPoint>]
let main args =
    AppBuilder
        .Configure<App>()
        .UsePlatformDetect()
        .StartWithClassicDesktopLifetime(args)
