/// Tester av materialtillståndet och detaljen.
module Microsim.Tests.PartTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

/// Glödgat järn: kornstorlek 50 µm, låg dislokationstäthet, rumstemperatur.
let annealedIron () =
    expectOk (MaterialPointState.annealed (Units.um 50.0) 1e11<1 / m ^ 2> (Units.celsius 20.0))

let tests =
    testList "Part" [
        test "glödgat tillstånd är odeformerat och spänningsfritt" {
            let s = annealedIron ()
            Expect.equal s.EquivalentPlasticStrain 0.0 "ε_p = 0"
            Expect.equal s.DeformationGradient Tensor2.identity "F = I"
            Expect.equal s.RecrystallizedFraction 0.0 "X = 0"
            Expect.equal s.ResidualStress Stress.zero "σ_rest = 0"
        }

        test "orimliga utgångsvärden ger fel" {
            let rt = Units.celsius 20.0
            expectError (MaterialPointState.annealed 0.0<m> 1e11<1 / m ^ 2> rt) "kornstorlek noll"
            expectError (MaterialPointState.annealed (Units.um 50.0) -1.0<1 / m ^ 2> rt) "negativ ρ"
            expectError (MaterialPointState.annealed (Units.um 50.0) 1e11<1 / m ^ 2> 0.0<K>) "0 K"
        }

        test "plåten har ett tillstånd per element, lika i alla punkter" {
            let s = annealedIron ()
            let part = expectOk (Part.plate steel (Units.mm 100.0) (Units.mm 2.0) 20 8 s)
            Expect.equal part.State.Length (Mesh.elementCount part.Mesh) "ett per element"
            Expect.allEqual part.State s "samma tillstånd överallt"
        }
    ]
