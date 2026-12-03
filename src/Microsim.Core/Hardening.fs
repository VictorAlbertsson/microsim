namespace Microsim.Core

// Deformationshårdnande enligt Kocks–Mecking.
// Se docs/design/02-materialmodell.md, avsnitt 5.
//
//   dρ/dε_p = M · ( k₁·√ρ − k₂·ρ )
//                   ───────   ─────
//                   lagring   dynamisk återhämtning
//
// Med u = √ρ får ekvationen den exakta lösningen
//
//   u(ε_p) = u_sat + (u₀ − u_sat)·exp(−ε_p / ε_c),   u_sat = k₁/k₂,  ε_c = 2 / (M·k₂)
//
// som används direkt: ingen numerisk integration behövs.

module Hardening =

    /// sv: mättnadsdislokationstäthet, ρ_sat = (k₁/k₂)²
    ///
    /// Den täthet där lagring och återhämtning tar ut varandra.
    let saturationDensity (material: Material) : float<1 / m ^ 2> =
        let u = material.StorageCoefficient / material.RecoveryCoefficient
        u * u

    /// sv: karakteristisk töjning, ε_c = 2 / (M·k₂)
    ///
    /// Töjningen över vilken ρ närmar sig mättnad: efter ε_c har avståndet till
    /// mättnad (i √ρ) minskat till 1/e ≈ 37 %.
    let characteristicStrain (material: Material) : float =
        2.0 / (material.TaylorFactor * material.RecoveryCoefficient)

    /// sv: hårdnandehastighet, dρ/dε_p
    ///
    /// Högerledet i Kocks–Mecking-ekvationen. Används inte i simuleringen (där
    /// används den exakta lösningen), men behövs för att verifiera lösningen i
    /// testerna.
    let rate (material: Material) (density: float<1 / m ^ 2>) : float<1 / m ^ 2> =
        material.TaylorFactor
        * (material.StorageCoefficient * sqrt density - material.RecoveryCoefficient * density)

    /// Dislokationstätheten efter en plastisk töjningsökning Δε_p, enligt den
    /// exakta lösningen. Gäller för godtyckligt stora steg.
    ///
    /// Om ρ ligger under mättnad ökar den; ligger den över (vilket kan hända efter
    /// en sammanslagning av kornpopulationer) minskar den mot mättnad.
    let evolve (material: Material) (density: float<1 / m ^ 2>) (strainIncrement: float) : float<1 / m ^ 2> =
        if strainIncrement = 0.0 then
            // Exakt oförändrat. (√ρ i kvadrat är inte alltid bit-exakt ρ i flyttal.)
            density
        else
            let uSat = material.StorageCoefficient / material.RecoveryCoefficient
            let u0 = sqrt density
            // Samma som u_sat + (u₀ − u_sat)·w, men skrivet som ett viktat medelvärde
            // mellan u₀ och u_sat, vilket är numeriskt stabilare.
            let w = exp (-strainIncrement / characteristicStrain material)
            let u = w * u0 + (1.0 - w) * uSat
            u * u
