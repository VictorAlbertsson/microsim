/// Tester av hållfasthet och hårdhet: verifiering av formlerna och rimlighet för stålet.
module Microsim.Tests.StrengthTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

/// Glödgat stål med kornstorleken 20 µm (typiskt för DC04).
let annealedSteel () =
    expectOk (MaterialPointState.annealed (Units.um 20.0) steel.AnnealedDislocationDensity (Units.celsius 20.0))

/// Glödgat stål efter kallvalsning med given reduktion.
let coldRolled (reduction: float) =
    let load =
        { DeformationIncrement = rollingDeformation reduction
          Duration = 1.0<s>
          Temperature = Units.celsius 20.0 }
    expectOk (MaterialModel.applyLoad steel load (annealedSteel ()))

let tests =
    testList "Strength" [
        testList "verifiering" [
            test "sträckgränsen är summan av de tre bidragen" {
                let s = annealedSteel ()
                let expected =
                    steel.FrictionStress
                    + Strength.hallPetch steel s.ReferenceGrainSize
                    + Strength.taylor steel s.DislocationDensity
                expectClose (Units.toMPa (Strength.yieldStrength steel s)) (Units.toMPa expected) "σ_y"
            }

            test "Hall–Petch: en fjärdedel så stora korn fördubblar bidraget" {
                let d = Units.um 40.0
                expectClose
                    (Units.toMPa (Strength.hallPetch steel (d / 4.0)))
                    (2.0 * Units.toMPa (Strength.hallPetch steel d))
                    "k/√(d/4) = 2·k/√d"
            }

            // Kontrollerar det avrundade värdet i designdokumentet (avsnitt 4).
            test "Hall–Petch vid 20 µm är ungefär 134 MPa" {
                expectBetween 133.5 134.5 (Units.toMPa (Strength.hallPetch steel (Units.um 20.0))) "k/√d [MPa]"
            }

            test "blandningsregeln: X = 0 och X = 1 ger de rena populationerna" {
                let deformed = coldRolled 0.5
                let fullyRecrystallized =
                    { deformed with
                        RecrystallizedFraction = 1.0
                        RecrystallizedGrainSize = Units.um 15.0 }
                let fresh = expectOk (MaterialPointState.annealed (Units.um 15.0) steel.AnnealedDislocationDensity (Units.celsius 20.0))
                expectClose
                    (Units.toMPa (Strength.yieldStrength steel fullyRecrystallized))
                    (Units.toMPa (Strength.yieldStrength steel fresh))
                    "X = 1 är som nytt, glödgat material"
                let half = { fullyRecrystallized with RecrystallizedFraction = 0.5 }
                expectClose
                    (Units.toMPa (Strength.yieldStrength steel half))
                    ((Units.toMPa (Strength.yieldStrength steel deformed) + Units.toMPa (Strength.yieldStrength steel fresh)) / 2.0)
                    "X = 0,5 är medelvärdet"
            }

            test "hårdheten följer Tabors samband" {
                let s = annealedSteel ()
                let expected = 3.0 * Strength.flowStressAfter steel 0.08 s / 9.80665e6<Pa>
                expectClose (Strength.vickersHardness steel s) expected "HV"
            }
        ]

        // Rimlighetstester: jämförelse med typiska värden för lågkolhaltigt stål.
        // Grova intervall, inte en validering mot mätningar.
        testList "rimlighet" [
            test "glödgat stål: sträckgräns och hårdhet" {
                let s = annealedSteel ()
                expectBetween 140.0 220.0 (Units.toMPa (Strength.yieldStrength steel s)) "σ_y [MPa]"
                expectBetween 90.0 130.0 (Strength.vickersHardness steel s) "HV"
            }

            test "kallvalsat 50 %: sträckgräns och hårdhet" {
                let s = coldRolled 0.5
                expectBetween 550.0 800.0 (Units.toMPa (Strength.yieldStrength steel s)) "σ_y [MPa]"
                expectBetween 170.0 250.0 (Strength.vickersHardness steel s) "HV"
            }

            test "hårdheten ökar monotont med valsreduktionen" {
                let hardnesses =
                    [ 0.1 .. 0.1 .. 0.8 ] |> List.map (coldRolled >> Strength.vickersHardness steel)
                let increasing = hardnesses |> List.pairwise |> List.forall (fun (a, b) -> b > a)
                Expect.isTrue increasing $"HV: %A{hardnesses}"
            }

            test "hårdheten ökar relativt mindre än sträckgränsen vid kallvalsning" {
                // Glödgat material hårdnar mycket under hårdhetsprovet, kallvalsat nästan
                // inte alls. Därför ökar HV relativt mindre än σ_y (Tabor, avsnitt 6).
                let a = annealedSteel ()
                let r = coldRolled 0.5
                let yieldRatio = Strength.yieldStrength steel r / Strength.yieldStrength steel a
                let hardnessRatio = Strength.vickersHardness steel r / Strength.vickersHardness steel a
                Expect.isLessThan hardnessRatio yieldRatio "HV-kvot < σ_y-kvot"
            }
        ]
    ]
