namespace Microsim.Core

// Materialmodellen: hur tillståndet i en punkt förändras under en belastning.
// Se docs/design/02-materialmodell.md, avsnitt 7.
//
// I steg 2 hanteras bara kall deformation. Tidsberoende processer vid uppvärmning
// (återhämtning, rekristallisation, korntillväxt) kommer i steg 4.

module MaterialModel =

    /// Gräns under vilken en töjningsökning räknas som ingen deformation alls.
    let private strainThreshold = 1e-12

    /// sv: sammanslagning av kornpopulationer
    ///
    /// Slår ihop den deformerade och den rekristalliserade populationen till en
    /// enda deformerad population. Används innan delvis rekristalliserat material
    /// (0 < X < 1) deformeras.
    ///
    /// - ρ och kornstorlek blir volymviktade medelvärden.
    /// - F blir det volymviktade medelvärdet av den deformerade delens F och
    ///   enhetstensorn (de nya kornen är odeformerade), skalat så att det F = 1.
    /// - X sätts till 0.
    ///
    /// En approximation (beslut 8 i designdokumentet). Målet är separata
    /// populationer; se designdokumentet, avsnitt 13.1.
    let mergePopulations (material: Material) (state: MaterialPointState) : MaterialPointState =
        let x = state.RecrystallizedFraction
        if x <= 0.0 then
            state
        else
            let mix (deformed: float<'u>) (recrystallized: float<'u>) = (1.0 - x) * deformed + x * recrystallized
            let f = state.DeformationGradient
            let mixed =
                Tensor2.create
                    (mix f.XX 1.0) (mix f.XY 0.0)
                    (mix f.YX 0.0) (mix f.YY 1.0)
            // Skala så att volymen bevaras. Medelvärdet av två tensorer med
            // det = 1 har i allmänhet inte det = 1; skalan återställer det.
            let scale = 1.0 / sqrt (Tensor2.det mixed)
            { state with
                DislocationDensity = mix state.DislocationDensity material.AnnealedDislocationDensity
                ReferenceGrainSize = mix state.ReferenceGrainSize state.RecrystallizedGrainSize
                DeformationGradient =
                    Tensor2.create
                        (scale * mixed.XX) (scale * mixed.XY)
                        (scale * mixed.YX) (scale * mixed.YY)
                RecrystallizedFraction = 0.0 }

    /// sv: tillämpa belastning
    ///
    /// Uppdaterar tillståndet i en materialpunkt under en belastning:
    ///
    /// 1. Δε_p ur ΔF.
    /// 2. Om materialet deformeras och är delvis rekristalliserat: slå ihop
    ///    populationerna.
    /// 3. ε_p ← ε_p + Δε_p.
    /// 4. ρ ← exakta Kocks–Mecking-lösningen.
    /// 5. F ← ΔF · F (även en ren rotation vrider kornen).
    /// 6. T_max ← max(T_max, T).
    ///
    /// Kornstorlekar, rekristalliserad andel och restspänning ändras inte vid kall
    /// deformation. Ger Error om ΔF inte är en giltig plastisk formändring.
    let applyLoad (material: Material) (load: PointLoad) (state: MaterialPointState) : Result<MaterialPointState, string> =
        Strain.equivalentPlasticStrain load.DeformationIncrement
        |> Result.map (fun strainIncrement ->
            let deforms = strainIncrement > strainThreshold
            let before = if deforms then mergePopulations material state else state
            { before with
                EquivalentPlasticStrain = before.EquivalentPlasticStrain + strainIncrement
                DislocationDensity = Hardening.evolve material before.DislocationDensity strainIncrement
                DeformationGradient = Tensor2.mul load.DeformationIncrement before.DeformationGradient
                PeakTemperature = max before.PeakTemperature load.Temperature })
