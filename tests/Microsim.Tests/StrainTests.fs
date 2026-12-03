/// Verifiering av töjningsmåttet: från formändring ΔF till ekvivalent plastisk töjning.
module Microsim.Tests.StrainTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

let private strainOf deformation = expectOk (Strain.equivalentPlasticStrain deformation)

/// Rotationsmatris för vinkeln θ.
let private rotation (angle: float<rad>) =
    let c = cos (float angle)
    let s = sin (float angle)
    Tensor2.create c -s s c

/// Ren skjuvning: x-led förskjuts proportionellt mot y.
let private shear (gamma: float) = Tensor2.create 1.0 gamma 0.0 1.0

let tests =
    testList "Strain" [
        test "ingen deformation ger ingen töjning" {
            expectClose (strainOf Tensor2.identity) 0.0 "ΔF = I"
        }

        test "en ren rotation ger ingen töjning" {
            for degrees in [ 10.0; 45.0; 90.0; 180.0 ] do
                Expect.floatClose
                    { absolute = 1e-12; relative = 0.0 }
                    (strainOf (rotation (Units.degrees degrees)))
                    0.0
                    $"rotation {degrees}°"
        }

        test "valsning ger (2/√3)·ln(1/(1−r))" {
            for r in [ 0.1; 0.3; 0.5; 0.8 ] do
                expectClose (strainOf (rollingDeformation r)) (2.0 / sqrt 3.0 * log (1.0 / (1.0 - r))) $"r = {r}"
        }

        // Kontrollerar det avrundade värdet i designdokumentet (avsnitt 3).
        test "valsning 50 % ger ungefär 0,80" {
            expectBetween 0.795 0.805 (strainOf (rollingDeformation 0.5)) "Δε_p"
        }

        // Den logaritmiska töjningen är additiv: två stick på 30 % = ett stick på 51 %.
        test "töjningen är additiv vid upprepad valsning" {
            let twoPasses = strainOf (rollingDeformation 0.3) + strainOf (rollingDeformation 0.3)
            expectClose twoPasses (strainOf (rollingDeformation (1.0 - 0.7 * 0.7))) "ε(30 %) + ε(30 %) = ε(51 %)"
        }

        test "töjningen beror inte på en efterföljande rotation" {
            let rolled = rollingDeformation 0.4
            let rolledAndRotated = Tensor2.mul (rotation (Units.degrees 30.0)) rolled
            expectClose (strainOf rolledAndRotated) (strainOf rolled) "R·ΔF"
        }

        // För skjuvning är huvudsträckningen λ₁ = γ/2 + √(1 + γ²/4), så att
        // ln λ₁ = arsinh(γ/2) och Δε_p = 2·arsinh(γ/2)/√3 exakt.
        test "skjuvning ger exakt 2·arsinh(γ/2)/√3" {
            for gamma in [ 0.1; 0.5; 2.0 ] do
                expectClose (strainOf (shear gamma)) (2.0 * System.Math.Asinh(gamma / 2.0) / sqrt 3.0) $"γ = {gamma}"
        }

        test "liten skjuvning ger ungefär γ/√3" {
            let gamma = 1e-4
            Expect.floatClose
                { absolute = 0.0; relative = 1e-6 }
                (strainOf (shear gamma))
                (gamma / sqrt 3.0)
                "γ/√3"
        }

        test "stor sträckning ger noggranna huvudsträckningar" {
            let s1, s2 = Strain.principalStretches (rollingDeformation 0.999)
            expectClose s1 1000.0 "λ₁"
            expectClose s2 0.001 "λ₂"
        }

        test "formändring som inte bevarar volymen ger fel" {
            expectError (Strain.equivalentPlasticStrain (Tensor2.create 2.0 0.0 0.0 1.0)) "det ΔF = 2"
            expectError (Strain.equivalentPlasticStrain (Tensor2.create -1.0 0.0 0.0 1.0)) "spegling (det ΔF = −1)"
        }
    ]
