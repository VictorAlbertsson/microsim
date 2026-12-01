/// Tester av operationernas validering och beskrivning.
module Microsim.Tests.OperationTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

let tests =
    testList "Operation" [
        test "giltiga parametrar ger en operation" {
            expectOk (Operation.rolling 0.3) |> ignore
            expectOk (Operation.bending (Units.degrees 90.0) (Units.mm 4.0)) |> ignore
            expectOk (Operation.annealing (Units.celsius 400.0) 3600.0<s>) |> ignore
        }

        test "valsning kräver 0 < reduktion < 1" {
            expectError (Operation.rolling 0.0) "ingen reduktion"
            expectError (Operation.rolling 1.0) "hela tjockleken"
            expectError (Operation.rolling 1.5) "över 100 %"
            expectError (Operation.rolling -0.1) "negativ"
        }

        test "bockning kräver vinkel i (0°, 180°] och positiv radie" {
            expectError (Operation.bending 0.0<rad> (Units.mm 4.0)) "vinkel noll"
            expectError (Operation.bending (Units.degrees 200.0) (Units.mm 4.0)) "över 180°"
            expectError (Operation.bending (Units.degrees 90.0) 0.0<m>) "radie noll"
            expectOk (Operation.bending (Units.degrees 180.0) (Units.mm 4.0)) |> ignore
        }

        test "glödgning kräver positiv temperatur och tid" {
            expectError (Operation.annealing 0.0<K> 3600.0<s>) "0 K"
            expectError (Operation.annealing (Units.celsius 400.0) 0.0<s>) "ingen tid"
        }

        test "beskrivningarna är läsbara" {
            Expect.equal (Operation.describe (expectOk (Operation.rolling 0.3))) "Valsning 30 %" "valsning"
            Expect.equal
                (Operation.describe (expectOk (Operation.bending (Units.degrees 90.0) (Units.mm 4.0))))
                "Bockning 90°, R = 4.0 mm"
                "bockning"
            Expect.equal
                (Operation.describe (expectOk (Operation.annealing (Units.celsius 400.0) 3600.0<s>)))
                "Glödgning 400 °C, 60 min"
                "glödgning"
        }
    ]
