/// Verifiering av Kocks–Mecking-hårdnandet och materialdata.
module Microsim.Tests.HardeningTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

let private rho0 = steel.AnnealedDislocationDensity

/// Löser dρ/dε = rate(ρ) numeriskt med Runge–Kuttas fjärde ordningens metod.
/// Oberoende av den exakta lösningen, så att den kan användas för att kontrollera den.
let private integrateNumerically (density: float<1 / m ^ 2>) (strain: float) (steps: int) =
    let h = strain / float steps
    let f = Hardening.rate steel
    let mutable rho = density
    for _ in 1..steps do
        let k1 = f rho
        let k2 = f (rho + h / 2.0 * k1)
        let k3 = f (rho + h / 2.0 * k2)
        let k4 = f (rho + h * k3)
        rho <- rho + h / 6.0 * (k1 + 2.0 * k2 + 2.0 * k3 + k4)
    rho

let private relative = { absolute = 0.0; relative = 1e-9 }

let tests =
    testList "Hardening" [
        test "skjuvmodulen följer av E och ν" {
            Expect.floatClose Accuracy.medium (Units.toMPa (Material.shearModulus steel)) 81_783.0 "G ≈ 81,8 GPa"
        }

        test "k₁ och k₂ ger tillbaka θ₀ och σ_sat" {
            let prefactor = Material.taylorPrefactor steel
            let theta0 = steel.TaylorFactor * prefactor * steel.StorageCoefficient / 2.0
            let sigmaSat = prefactor * steel.StorageCoefficient / steel.RecoveryCoefficient
            expectClose (Units.toMPa theta0) 3000.0 "θ₀"
            expectClose (Units.toMPa sigmaSat) 500.0 "σ_sat"
        }

        test "kalibrering kräver positiva värden" {
            expectError (Material.withHardeningFromFlowCurve 0.0<Pa> (Units.MPa 500.0) steel) "θ₀ = 0"
            expectError (Material.withHardeningFromFlowCurve (Units.MPa 3000.0) -1.0<Pa> steel) "σ_sat < 0"
        }

        test "ingen töjning ändrar inte ρ" {
            Expect.floatClose relative (float (Hardening.evolve steel rho0 0.0)) (float rho0) "ρ"
        }

        test "exakta lösningen stämmer med numerisk integration" {
            for strain in [ 0.01; 0.1; 0.5; 2.0 ] do
                let exact = Hardening.evolve steel rho0 strain
                let numeric = integrateNumerically rho0 strain 20_000
                Expect.floatClose { absolute = 0.0; relative = 1e-8 } (float exact) (float numeric) $"ε = {strain}"
        }

        test "ett stort steg ger samma resultat som många små" {
            let oneStep = Hardening.evolve steel rho0 0.8
            let manySteps = List.replicate 80 0.01 |> List.fold (Hardening.evolve steel) rho0
            Expect.floatClose relative (float oneStep) (float manySteps) "ε = 0,8"
        }

        test "ρ går mot mättnadsvärdet (k₁/k₂)²" {
            let saturated = Hardening.evolve steel rho0 10.0
            Expect.floatClose relative (float saturated) (float (Hardening.saturationDensity steel)) "ρ_sat"
        }

        test "vid mättnad ändras ρ inte" {
            let rhoSat = Hardening.saturationDensity steel
            Expect.floatClose relative (float (Hardening.evolve steel rhoSat 0.5)) (float rhoSat) "ρ_sat"
            // Lagringstermen är ~10¹⁶ /m²; jämför hastigheten med den skalan.
            let storageTerm = steel.TaylorFactor * steel.StorageCoefficient * sqrt rhoSat
            Expect.floatClose
                { absolute = 1e-12; relative = 0.0 }
                (Hardening.rate steel rhoSat / storageTerm)
                0.0
                "dρ/dε = 0 (relativt lagringstermen)"
        }

        test "ρ ökar under mättnad och minskar över mättnad" {
            let rhoSat = Hardening.saturationDensity steel
            Expect.isGreaterThan (Hardening.evolve steel rho0 0.1) rho0 "under mättnad"
            Expect.isLessThan (Hardening.evolve steel (2.0 * rhoSat) 0.1) (2.0 * rhoSat) "över mättnad"
        }

        test "mättnadsvärden har rimlig storleksordning" {
            expectBetween 1e14 1e16 (float (Hardening.saturationDensity steel)) "ρ_sat [1/m²]"
            expectBetween 0.1 0.3 (Hardening.characteristicStrain steel) "ε_c"
        }
    ]
