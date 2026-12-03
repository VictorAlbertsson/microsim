/// Verifieringstester.
///
/// Numerik och fysikmodeller testas mot analytiska lösningar
/// (patch-test, elastisk balk, elastisk-plastisk bockning m.m.).
/// Testerna visar också vad modellerna faktiskt klarar.
///
/// Kör med: dotnet run --project tests/Microsim.Tests
module Microsim.Tests.Program

open Expecto

let allTests =
    testList "Microsim" [
        UnitsTests.tests
        TensorTests.tests
        MeshTests.tests
        PartTests.tests
        OperationTests.tests
        ProcessTests.tests
        StrainTests.tests
        HardeningTests.tests
        StrengthTests.tests
        MaterialModelTests.tests
    ]

[<EntryPoint>]
let main args = runTestsWithCLIArgs [] args allTests
