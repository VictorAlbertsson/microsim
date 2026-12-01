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

/// Jämför två flyttal med relativ tolerans 1e-12.
let expectClose (actual: float) (expected: float) (message: string) : unit =
    Expect.floatClose Accuracy.veryHigh actual expected message
