/// Tester av historiken.
module Microsim.Tests.ProcessTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

/// En historik med två steg där detaljerna går att skilja åt (olika antal element).
/// Stegen innehåller ingen riktig fysik – operationerna är inte implementerade än.
let private sampleHistory () =
    let s = PartTests.annealedIron ()
    let plate nx = expectOk (Part.plate steel (Units.mm 100.0) (Units.mm 2.0) nx 2 s)
    let step nx =
        { Operation = expectOk (Operation.rolling 0.1)
          Loads = [||]
          After = plate nx }
    { Initial = plate 1; Steps = [ step 2; step 3 ] }

let tests =
    testList "History" [
        test "steg 0 är startdetaljen och sista steget är slutresultatet" {
            let h = sampleHistory ()
            Expect.equal (History.stepCount h) 2 "två steg"
            Expect.equal (expectOk (History.partAt 0 h)).Mesh.Nx 1 "steg 0"
            Expect.equal (expectOk (History.partAt 1 h)).Mesh.Nx 2 "steg 1"
            Expect.equal (expectOk (History.partAt 2 h)).Mesh.Nx 3 "steg 2"
        }

        test "steg utanför historiken ger fel" {
            let h = sampleHistory ()
            expectError (History.partAt -1 h) "negativt steg"
            expectError (History.partAt 3 h) "efter sista steget"
        }
    ]
