/// Verifiering av materialmodellens uppdatering av tillståndet.
module Microsim.Tests.MaterialModelTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

let private roomTemperature = Units.celsius 20.0

let private load deformation temperature =
    { DeformationIncrement = deformation
      Duration = 1.0<s>
      Temperature = temperature }

let private apply deformation state =
    expectOk (MaterialModel.applyLoad steel (load deformation roomTemperature) state)

let private relative = { absolute = 0.0; relative = 1e-9 }

let tests =
    testList "MaterialModel" [
        test "ingen deformation ändrar inget utom maxtemperaturen" {
            let s = StrengthTests.annealedSteel ()
            let heated = expectOk (MaterialModel.applyLoad steel (load Tensor2.identity (Units.celsius 300.0)) s)
            Expect.equal { heated with PeakTemperature = s.PeakTemperature } s "övriga fält oförändrade"
            expectClose (Units.toCelsius heated.PeakTemperature) 300.0 "T_max"
        }

        test "maxtemperaturen sjunker inte vid en kallare belastning" {
            let s = { StrengthTests.annealedSteel () with PeakTemperature = Units.celsius 500.0 }
            let after = apply Tensor2.identity s
            expectClose (Units.toCelsius after.PeakTemperature) 500.0 "T_max"
        }

        test "valsning uppdaterar ε_p, ρ och F" {
            let s = StrengthTests.annealedSteel ()
            let f = rollingDeformation 0.3
            let after = apply f s
            let expectedStrain = 2.0 / sqrt 3.0 * log (1.0 / 0.7)
            expectClose after.EquivalentPlasticStrain expectedStrain "ε_p"
            Expect.floatClose
                relative
                (float after.DislocationDensity)
                (float (Hardening.evolve steel s.DislocationDensity expectedStrain))
                "ρ"
            Expect.equal after.DeformationGradient f "F = ΔF · I"
        }

        test "två valsstick ger samma tillstånd som ett stick med samma totala reduktion" {
            let s = StrengthTests.annealedSteel ()
            let twoPasses = s |> apply (rollingDeformation 0.3) |> apply (rollingDeformation 0.3)
            let onePass = s |> apply (rollingDeformation (1.0 - 0.7 * 0.7))
            expectClose twoPasses.EquivalentPlasticStrain onePass.EquivalentPlasticStrain "ε_p"
            Expect.floatClose relative (float twoPasses.DislocationDensity) (float onePass.DislocationDensity) "ρ"
            Expect.isTrue (Tensor2.approxEqual 1e-12 twoPasses.DeformationGradient onePass.DeformationGradient) "F"
        }

        test "bockning fram och tillbaka: F återställs men ε_p och ρ fortsätter att öka" {
            // Skjuvning fram och tillbaka: nettoformen blir oförändrad (F = I), men
            // materialet har deformerats och hårdnat – som när man böjer ett gem.
            let s = StrengthTests.annealedSteel ()
            let forth = Tensor2.create 1.0 0.2 0.0 1.0
            let back = Tensor2.create 1.0 -0.2 0.0 1.0
            let after = s |> apply forth |> apply back
            Expect.isTrue (Tensor2.approxEqual 1e-12 after.DeformationGradient Tensor2.identity) "F = I"
            Expect.isGreaterThan after.EquivalentPlasticStrain 0.2 "ε_p > 0"
            Expect.isGreaterThan after.DislocationDensity (10.0 * s.DislocationDensity) "ρ har ökat"
        }

        test "deformation av delvis rekristalliserat material slår ihop populationerna" {
            let rolled = StrengthTests.coldRolled 0.5
            let half =
                { rolled with
                    RecrystallizedFraction = 0.5
                    RecrystallizedGrainSize = Units.um 10.0 }
            let merged = MaterialModel.mergePopulations steel half
            expectClose merged.RecrystallizedFraction 0.0 "X = 0"
            Expect.floatClose
                relative
                (float merged.DislocationDensity)
                (float ((rolled.DislocationDensity + steel.AnnealedDislocationDensity) / 2.0))
                "ρ är volymviktat medelvärde"
            expectClose (Units.toUm merged.ReferenceGrainSize) 15.0 "d är volymviktat medelvärde"
            expectClose (Tensor2.det merged.DeformationGradient) 1.0 "det F = 1"
            let after = apply (rollingDeformation 0.1) half
            expectClose after.RecrystallizedFraction 0.0 "X = 0 efter deformation"
        }

        test "utan deformation slås populationerna inte ihop" {
            let half = { StrengthTests.coldRolled 0.5 with RecrystallizedFraction = 0.5 }
            let after = apply Tensor2.identity half
            expectClose after.RecrystallizedFraction 0.5 "X oförändrad"
        }

        test "ogiltig formändring ger fel" {
            let s = StrengthTests.annealedSteel ()
            expectError
                (MaterialModel.applyLoad steel (load (Tensor2.create 2.0 0.0 0.0 1.0) roomTemperature) s)
                "volymen bevaras inte"
        }
    ]
