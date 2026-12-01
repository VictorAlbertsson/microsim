namespace Microsim.Core

// Måttenheter.
//
// All beräkning sker i SI-enheter (m, Pa, K, s). Ingenjörsenheter som mm, µm, MPa
// och °C används bara vid in- och utmatning, via funktionerna i modulen `Units`.
// Se docs/design/01-karntyper.md, avsnitt 2.
//
// Enheterna kontrolleras av kompilatorn och försvinner i det färdiga programmet:
// ett `float<m>` är ett helt vanligt flyttal när programmet körs.

/// Meter.
[<Measure>] type m
/// Sekund.
[<Measure>] type s
/// Kelvin (absolut temperatur).
[<Measure>] type K
/// Kilogram.
[<Measure>] type kg
/// Mol (substansmängd), behövs t.ex. i Arrhenius-uttryck: exp(−Q / (R·T)).
[<Measure>] type mol
/// Radian. Egentligen dimensionslös, men en egen enhet hindrar att grader
/// av misstag används där radianer krävs.
[<Measure>] type rad

/// Newton: kg·m/s².
[<Measure>] type N = kg * m / s ^ 2
/// Pascal: N/m². Spänning och tryck.
[<Measure>] type Pa = N / m ^ 2
/// Joule: N·m. Energi.
[<Measure>] type J = N * m

/// Omvandling mellan ingenjörsenheter och de SI-enheter som används internt.
module Units =

    /// Millimeter → meter.
    let mm (x: float) : float<m> = x * 1e-3<m>

    /// Mikrometer (µm) → meter. Typisk enhet för kornstorlek.
    let um (x: float) : float<m> = x * 1e-6<m>

    /// Megapascal → pascal. Typisk enhet för spänning.
    let MPa (x: float) : float<Pa> = x * 1e6<Pa>

    /// Grader → radianer.
    let degrees (x: float) : float<rad> = x * System.Math.PI / 180.0 * 1.0<rad>

    /// Grader Celsius → kelvin.
    ///
    /// °C är *inte* en måttenhet hos oss: Celsius och kelvin skiljer sig med en
    /// förskjutning (0 °C = 273,15 K), inte med en faktor, och F#:s måttenheter kan
    /// bara uttrycka faktorer. Därför finns all temperatur i koden som kelvin.
    let celsius (x: float) : float<K> = (x + 273.15) * 1.0<K>

    /// Meter → millimeter.
    let toMm (x: float<m>) : float = x / 1e-3<m>

    /// Meter → mikrometer.
    let toUm (x: float<m>) : float = x / 1e-6<m>

    /// Pascal → megapascal.
    let toMPa (x: float<Pa>) : float = x / 1e6<Pa>

    /// Radianer → grader.
    let toDegrees (x: float<rad>) : float = x / 1.0<rad> * 180.0 / System.Math.PI

    /// Kelvin → grader Celsius.
    let toCelsius (x: float<K>) : float = x / 1.0<K> - 273.15
