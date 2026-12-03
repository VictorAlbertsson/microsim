namespace Microsim.Core

// Hållfasthet och hårdhet.
// Se docs/design/02-materialmodell.md, avsnitt 4 (hållfasthet) och 6 (hårdhet).
//
//   σ = σ₀ + k/√d + M·α·G·b·√ρ
//       ──   ─────   ───────────
//       │      │          └─ dislokationerna hindrar varandra (Taylor)
//       │      └──────────── korngränser (Hall–Petch)
//       └─────────────────── gittret och lösta atomer (friktionsspänning)

module Strength =

    /// sv: korngränsbidrag (Hall–Petch), k / √d
    let hallPetch (material: Material) (grainSize: float<m>) : float<Pa> =
        material.HallPetchCoefficient / sqrt grainSize

    /// sv: dislokationsbidrag (Taylor), M·α·G·b·√ρ
    let taylor (material: Material) (density: float<1 / m ^ 2>) : float<Pa> =
        Material.taylorPrefactor material * sqrt density

    /// Hållfastheten hos en kornpopulation med given kornstorlek och
    /// dislokationstäthet.
    let private populationStrength (material: Material) (grainSize: float<m>) (density: float<1 / m ^ 2>) =
        material.FrictionStress + hallPetch material grainSize + taylor material density

    /// sv: flytspänning efter ytterligare töjning
    ///
    /// Den spänning som krävs för fortsatt plastisk flytning om materialet först
    /// töjs ytterligare `additionalStrain` från sitt nuvarande tillstånd. Tillståndet
    /// ändras inte; det är en "tänk om"-beräkning.
    ///
    /// Delvis rekristalliserat material vägs ihop med blandningsregeln
    /// σ = (1 − X)·σ_deformerad + X·σ_rekristalliserad. Båda delarna hårdnar under den
    /// ytterligare töjningen, var och en från sin egen dislokationstäthet.
    let flowStressAfter (material: Material) (additionalStrain: float) (state: MaterialPointState) : float<Pa> =
        let x = state.RecrystallizedFraction
        let harden density = Hardening.evolve material density additionalStrain
        let deformed =
            populationStrength material state.ReferenceGrainSize (harden state.DislocationDensity)
        let recrystallized =
            populationStrength material state.RecrystallizedGrainSize (harden material.AnnealedDislocationDensity)
        (1.0 - x) * deformed + x * recrystallized

    /// sv: sträckgräns, σ_y
    ///
    /// Spänningen där materialet börjar flyta plastiskt i sitt nuvarande tillstånd.
    let yieldStrength (material: Material) (state: MaterialPointState) : float<Pa> =
        flowStressAfter material 0.0 state

    /// Tabors representativa töjning vid hårdhetsprovning.
    let representativeStrain = 0.08

    /// Tabors faktor mellan hårdhet och flytspänning.
    let taborFactor = 3.0

    /// 1 kgf/mm² uttryckt i pascal. Vickershårdhet anges i kgf/mm².
    let kgfPerSquareMillimetre = 9.80665e6<Pa>

    /// sv: Vickershårdhet, HV
    ///
    /// Tabors samband: H ≈ 3 · σ_flyt(ε_p + 0,08). Materialet under
    /// intryckningen hårdnar under provet, och 8 % är den töjning som i medeltal
    /// representerar det. Resultatet anges som HV (kgf/mm²).
    let vickersHardness (material: Material) (state: MaterialPointState) : float =
        taborFactor * flowStressAfter material representativeStrain state / kgfPerSquareMillimetre
