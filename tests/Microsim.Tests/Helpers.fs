/// Hjälpfunktioner som delas av testerna.
module Microsim.Tests.Helpers

open Expecto

/// Plockar ut värdet ur ett `Ok`, eller låter testet misslyckas med felmeddelandet.
let expectOk (result: Result<'T, string>) : 'T =
    match result with
    | Ok value -> value
    | Error message -> failtestf "Förväntade Ok, fick Error: %s" message

/// Kontrollerar att ett resultat är ett `Error`.
let expectError (result: Result<'T, string>) (because: string) : unit =
    match result with
    | Ok value -> failtestf "Förväntade Error (%s), fick Ok: %A" because value
    | Error _ -> ()

/// Jämför två flyttal med Expectos högsta noggrannhetsnivå (`Accuracy.veryHigh`).
let expectClose (actual: float) (expected: float) (message: string) : unit =
    Expect.floatClose Accuracy.veryHigh actual expected message

/// Kontrollerar att ett värde ligger i ett intervall. Används för rimlighetstester.
let expectBetween (low: float) (high: float) (actual: float) (message: string) : unit =
    Expect.isTrue (actual >= low && actual <= high) $"{message}: {actual:F1} ligger inte i [{low}, {high}]"

/// Deformationsgradienten för valsning med tjockleksreduktion r i plant
/// töjningstillstånd: tjockleken t₀ → t₀(1 − r), längden ökar så att volymen bevaras.
let rollingDeformation (reduction: float) : Microsim.Core.Tensor2 =
    Microsim.Core.Tensor2.create (1.0 / (1.0 - reduction)) 0.0 0.0 (1.0 - reduction)

/// Materialet som används i testerna.
let steel = Microsim.Core.Material.lowCarbonSteel
