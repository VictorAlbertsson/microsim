namespace Microsim.Core

// Materialdata.
// Se docs/design/02-materialmodell.md, avsnitt 2 (värden) och 5 (k₁, k₂).

/// sv: material (materialdata)
///
/// Materialkonstanter som materialmodellen behöver. Konstanterna beskriver
/// materialet i sig och ändras inte under processen – det som ändras finns i
/// `MaterialPointState`.
type Material =
    {
      /// sv: namn
      Name: string

      /// sv: elasticitetsmodul, E
      YoungsModulus: float<Pa>

      /// sv: tvärkontraktionstal, ν
      PoissonsRatio: float

      /// sv: Burgersvektor (dess längd), b
      ///
      /// Storleken på det "steg" i gittret som en dislokation motsvarar.
      BurgersVector: float<m>

      /// sv: Taylorfaktor, M
      ///
      /// Räknar om mellan skjuvning på kristallernas glidplan och drag i ett
      /// material med många korn i olika orienteringar.
      TaylorFactor: float

      /// sv: Taylorkonstant, α
      ///
      /// Hur starkt dislokationerna hindrar varandra.
      TaylorConstant: float

      /// sv: friktionsspänning, σ₀
      ///
      /// Gittrets och de lösta atomernas motstånd mot dislokationsrörelse.
      FrictionStress: float<Pa>

      /// sv: Hall–Petch-koefficient, k
      ///
      /// Korngränsernas bidrag till hållfastheten är k / √d.
      HallPetchCoefficient: float<Pa * m ^ (1 / 2)>

      /// sv: lagringskoefficient, k₁ (Kocks–Mecking)
      ///
      /// Hur snabbt nya dislokationer lagras under deformation.
      StorageCoefficient: float<1 / m>

      /// sv: återhämtningskoefficient, k₂ (Kocks–Mecking)
      ///
      /// Hur snabbt dislokationer förintar varandra under deformation (dynamisk
      /// återhämtning).
      RecoveryCoefficient: float

      /// sv: dislokationstäthet i glödgat tillstånd, ρ₀
      AnnealedDislocationDensity: float<1 / m ^ 2> }

module Material =

    /// sv: skjuvmodul, G
    ///
    /// G = E / (2(1 + ν)). Räknas ut i stället för att lagras, så att E, ν och G
    /// aldrig kan bli inkonsistenta.
    let shearModulus (material: Material) : float<Pa> =
        material.YoungsModulus / (2.0 * (1.0 + material.PoissonsRatio))

    /// Förfaktorn M·α·G·b i Taylor-sambandet σ_ρ = M·α·G·b·√ρ.
    let taylorPrefactor (material: Material) : float<Pa * m> =
        material.TaylorFactor * material.TaylorConstant * shearModulus material * material.BurgersVector

    /// Räknar ut Kocks–Mecking-koefficienterna (k₁, k₂) ur två storheter som går att
    /// avläsa i en flytkurva:
    ///
    /// - θ₀: initial hårdnandehastighet dσ/dε_p, θ₀ = M²·α·G·b·k₁ / 2
    /// - σ_sat: dislokationsbidragets mättnadsvärde, σ_sat = M·α·G·b·k₁ / k₂
    ///
    /// Använder materialets M, α, G och b. Se designdokumentet, avsnitt 5.
    let hardeningCoefficients
        (initialHardeningRate: float<Pa>)
        (saturationStress: float<Pa>)
        (material: Material)
        : float<1 / m> * float =
        let prefactor = taylorPrefactor material
        let k1 = 2.0 * initialHardeningRate / (material.TaylorFactor * prefactor)
        let k2 = prefactor * k1 / saturationStress
        (k1, k2)

    /// Som `hardeningCoefficients`, men kontrollerar indata och returnerar ett
    /// material med de nya koefficienterna. Avsett för kalibrering mot mätdata.
    let withHardeningFromFlowCurve
        (initialHardeningRate: float<Pa>)
        (saturationStress: float<Pa>)
        (material: Material)
        : Result<Material, string> =
        if initialHardeningRate <= 0.0<Pa> || saturationStress <= 0.0<Pa> then
            Error "Hårdnandehastighet och mättnadsspänning måste vara positiva."
        else
            let k1, k2 = hardeningCoefficients initialHardeningRate saturationStress material
            Ok { material with StorageCoefficient = k1; RecoveryCoefficient = k2 }

    /// sv: lågkolhaltigt stål
    ///
    /// Lågkolhaltigt djupdragningsstål (motsvarande t.ex. DC04), modellerat som ren
    /// ferrit (α-järn, BCC).
    ///
    /// Typiska litteraturvärden, inte uppmätta på ett specifikt stål. k₁ och k₂ är
    /// anpassade till θ₀ = 3 000 MPa och σ_sat = 500 MPa så att modellen ger rimlig
    /// hållfasthet och hårdhet. Se designdokumentet, avsnitt 2 och 5.
    let lowCarbonSteel : Material =
        // Ferritens gitterparameter; i BCC är Burgersvektorn b = a·√3 / 2.
        let latticeParameter = 0.2866e-9<m>
        let withoutHardening =
            { Name = "Lågkolhaltigt stål (DC04-typ)"
              YoungsModulus = Units.MPa 211_000.0
              PoissonsRatio = 0.29
              BurgersVector = latticeParameter * sqrt 3.0 / 2.0
              TaylorFactor = 2.75
              TaylorConstant = 0.3
              FrictionStress = Units.MPa 50.0
              HallPetchCoefficient = 0.6e6<Pa * m ^ (1 / 2)>
              StorageCoefficient = 0.0<1 / m>
              RecoveryCoefficient = 0.0
              AnnealedDislocationDensity = 1e11<1 / m ^ 2> }
        let k1, k2 = hardeningCoefficients (Units.MPa 3000.0) (Units.MPa 500.0) withoutHardening
        { withoutHardening with StorageCoefficient = k1; RecoveryCoefficient = k2 }
