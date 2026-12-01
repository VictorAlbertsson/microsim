namespace Microsim.Core

// Tensorer i planet.
//
// En tensor (av andra ordningen) är en linjär funktion från vektorer till vektorer.
// Eftersom den är linjär räcker det att lagra vad den gör med koordinataxlarna –
// matrisens kolumner. Se docs/design/01-karntyper.md, avsnitt 3.

/// sv: tensor (av andra ordningen)
///
/// Allmän 2×2-tensor, dimensionslös. Används för deformationsgradienten
/// (eng. *deformation gradient*) F.
///
///     | XX  XY |
///     | YX  YY |
///
/// Första kolumnen (XX, YX) är vart x-axeln avbildas, andra kolumnen (XY, YY) vart
/// y-axeln avbildas.
type Tensor2 =
    { XX: float
      XY: float
      YX: float
      YY: float }

module Tensor2 =

    /// Skapar en tensor radvis: | xx xy ; yx yy |.
    let create xx xy yx yy : Tensor2 = { XX = xx; XY = xy; YX = yx; YY = yy }

    /// Enhetstensorn I: avbildar varje vektor på sig själv.
    /// Som deformationsgradient betyder den "ingen formändring".
    let identity : Tensor2 = create 1.0 0.0 0.0 1.0

    /// Tillämpar tensorn på en vektor (x, y): beräknar T·v.
    /// Generisk över enheter: en tensor applicerad på en vektor i meter ger meter.
    let apply (t: Tensor2) (x: float<'u>, y: float<'u>) : float<'u> * float<'u> =
        (t.XX * x + t.XY * y, t.YX * x + t.YY * y)

    /// Matrisprodukt a·b. Som funktioner: först b, sedan a.
    ///
    /// Används för att kombinera deformationer: om F₁ är den hittillsvarande
    /// deformationen och ΔF ett nytt steg, är den totala F = ΔF · F₁.
    let mul (a: Tensor2) (b: Tensor2) : Tensor2 =
        create
            (a.XX * b.XX + a.XY * b.YX) (a.XX * b.XY + a.XY * b.YY)
            (a.YX * b.XX + a.YY * b.YX) (a.YX * b.XY + a.YY * b.YY)

    /// Transponat: speglar över diagonalen.
    let transpose (t: Tensor2) : Tensor2 = create t.XX t.YX t.XY t.YY

    /// Determinant.
    ///
    /// För en deformationsgradient är det = (ny area) / (ursprunglig area) i planet.
    /// Plastisk deformation bevarar volymen, så där är det F = 1.
    let det (t: Tensor2) : float = t.XX * t.YY - t.XY * t.YX

    /// Invers tensor, om den finns. Inversen "tar tillbaka" avbildningen: T⁻¹·T = I.
    /// Finns inte om determinanten är noll (avbildningen plattar ihop planet till
    /// en linje, och det går inte att avgöra varifrån en punkt kom).
    let inverse (t: Tensor2) : Result<Tensor2, string> =
        let d = det t
        if abs d < 1e-14 then
            Error "Tensorn saknar invers (determinanten är noll)."
        else
            Ok(create (t.YY / d) (-t.XY / d) (-t.YX / d) (t.XX / d))

    /// Jämför två tensorer element för element med given tolerans.
    let approxEqual (tolerance: float) (a: Tensor2) (b: Tensor2) : bool =
        abs (a.XX - b.XX) <= tolerance
        && abs (a.XY - b.XY) <= tolerance
        && abs (a.YX - b.YX) <= tolerance
        && abs (a.YY - b.YY) <= tolerance

/// sv: spänning (spänningstensor)
///
/// Spänningstensor i plant töjningstillstånd (eng. *plane strain*).
///
/// XX, YY, ZZ är normalspänningar (eng. *normal stress*), XY är skjuvspänning
/// (eng. *shear stress*).
///
/// Symmetrisk (σxy = σyx, av momentjämvikt), så bara XY lagras. ZZ är i allmänhet
/// skild från noll: materialet vill ändra bredd men hindras, och då uppstår en
/// spänning i bredd­riktningen. XZ och YZ är noll i plant töjningstillstånd.
type Stress =
    { XX: float<Pa>
      YY: float<Pa>
      ZZ: float<Pa>
      XY: float<Pa> }

module Stress =

    /// Spänningsfritt tillstånd.
    let zero : Stress = { XX = 0.0<Pa>; YY = 0.0<Pa>; ZZ = 0.0<Pa>; XY = 0.0<Pa> }
