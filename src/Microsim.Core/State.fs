namespace Microsim.Core

// Materialtillståndet i en punkt: allt som beskriver materialets inre tillstånd.
// Se docs/design/01-karntyper.md, avsnitt 5. Planerade tillägg (faser, textur …)
// finns i avsnitt 12.1.

/// sv: materialpunktens tillstånd
///
/// Tillståndet i en materialpunkt.
///
/// Under rekristallisation finns två kornpopulationer samtidigt: de gamla,
/// deformerade kornen (beskrivs av ReferenceGrainSize och DeformationGradient) och
/// de nya, runda kornen (RecrystallizedFraction och RecrystallizedGrainSize).
type MaterialPointState =
    {
      /// sv: ekvivalent plastisk töjning
      ///
      /// Ackumulerad ekvivalent plastisk töjning, ε_p (dimensionslös).
      /// Summerar *all* plastisk deformation längs vägen, även sådan som tar ut
      /// varandra formmässigt (t.ex. bockning fram och tillbaka).
      EquivalentPlasticStrain: float

      /// sv: dislokationstäthet
      ///
      /// Dislokationstäthet ρ i den deformerade (ej rekristalliserade) delen.
      /// Meter dislokationslinje per kubikmeter material, alltså 1/m².
      /// Typiskt 10¹⁰–10¹² i glödgat material, 10¹⁴–10¹⁶ efter kraftig kallbearbetning.
      DislocationDensity: float<1 / m ^ 2>

      /// sv: referenskornstorlek (kornstorlek före deformation)
      ///
      /// Kornstorlek hos de deformerade kornen, mätt innan de deformerades.
      /// Deras nuvarande form fås genom att tillämpa DeformationGradient.
      ReferenceGrainSize: float<m>

      /// sv: deformationsgradient
      ///
      /// Deformationsgradienten F sedan senaste fullständiga rekristallisation.
      /// Bestämmer kornens form: ett runt korn avbildas på en ellips.
      DeformationGradient: Tensor2

      /// sv: rekristalliserad andel
      ///
      /// Andel av volymen som har rekristalliserat, X ∈ [0, 1].
      RecrystallizedFraction: float

      /// sv: rekristalliserad kornstorlek
      ///
      /// Kornstorlek hos de nya, rekristalliserade kornen.
      /// Saknar betydelse när RecrystallizedFraction = 0.
      RecrystallizedGrainSize: float<m>

      /// sv: restspänning
      ///
      /// Spänning som finns kvar när verktygen har tagits bort.
      ResidualStress: Stress

      /// sv: maxtemperatur (topptemperatur)
      ///
      /// Den högsta temperatur punkten har upplevt.
      PeakTemperature: float<K> }

module MaterialPointState =

    /// sv: glödgat
    ///
    /// Glödgat utgångsmaterial: odeformerat, spänningsfritt och utan pågående
    /// rekristallisation.
    ///
    /// Det här är det *enda* stället där ett tillstånd skapas från grunden. När nya
    /// fält läggs till (se designdokumentet, avsnitt 12.1) uppdateras den här
    /// funktionen, och kompilatorn pekar ut övriga ställen som behöver ändras.
    let annealed
        (grainSize: float<m>)
        (dislocationDensity: float<1 / m ^ 2>)
        (temperature: float<K>)
        : Result<MaterialPointState, string> =
        if grainSize <= 0.0<m> then
            Error "Kornstorleken måste vara positiv."
        elif dislocationDensity < 0.0<1 / m ^ 2> then
            Error "Dislokationstätheten kan inte vara negativ."
        elif temperature <= 0.0<K> then
            Error "Temperaturen måste vara över absoluta nollpunkten."
        else
            Ok
                { EquivalentPlasticStrain = 0.0
                  DislocationDensity = dislocationDensity
                  ReferenceGrainSize = grainSize
                  DeformationGradient = Tensor2.identity
                  RecrystallizedFraction = 0.0
                  // Ingen rekristallisation har skett; värdet används inte förrän X > 0.
                  RecrystallizedGrainSize = grainSize
                  ResidualStress = Stress.zero
                  PeakTemperature = temperature }
