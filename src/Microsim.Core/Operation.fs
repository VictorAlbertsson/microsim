namespace Microsim.Core

// Operationerna och deras parametrar.
// Se docs/design/01-karntyper.md, avsnitt 7. Planerade operationer och parametrar
// finns i avsnitt 12.3.

/// sv: valsningsparametrar
///
/// Valsning: plåten passerar mellan två valsar och blir tunnare.
/// I v1 räknas den som en homogen, kall deformation.
type RollingParameters =
    {
      /// sv: tjockleksreduktion
      ///
      /// Relativ tjockleksreduktion r = (t₀ − t) / t₀, där 0 < r < 1.
      ThicknessReduction: float }

/// sv: bockningsparametrar
///
/// Bockning av plåten runt en axel i bredd­riktningen.
type BendingParameters =
    {
      /// sv: bockningsvinkel
      ///
      /// 0 < vinkel ≤ 180°.
      Angle: float<rad>
      /// sv: inre bockningsradie
      ///
      /// Radien på insidan av böjen.
      InnerRadius: float<m> }

/// sv: glödgningsparametrar
///
/// Glödgning: uppvärmning till konstant temperatur under en viss tid.
type AnnealingParameters =
    {
      /// sv: glödgningstemperatur
      Temperature: float<K>
      /// sv: glödgningstid (hålltid)
      Duration: float<s> }

/// sv: operation (bearbetningssteg)
///
/// En operation i processen.
///
/// En varianttyp: ett värde är exakt en av sorterna nedan. När koden hanterar en
/// operation med `match` varnar kompilatorn om någon sort glöms bort.
///
/// Skapa operationer via funktionerna i modulen `Operation`, som kontrollerar att
/// parametrarna är rimliga.
type Operation =
    /// sv: valsning
    | Rolling of RollingParameters
    /// sv: bockning
    | Bending of BendingParameters
    /// sv: glödgning
    | Annealing of AnnealingParameters

module Operation =

    /// Valsning med given relativ tjockleksreduktion (0 < r < 1).
    let rolling (thicknessReduction: float) : Result<Operation, string> =
        if thicknessReduction <= 0.0 || thicknessReduction >= 1.0 then
            Error(sprintf "Tjockleksreduktionen måste ligga mellan 0 och 1, fick %g." thicknessReduction)
        else
            Ok(Rolling { ThicknessReduction = thicknessReduction })

    /// Bockning med given vinkel och inre radie.
    let bending (angle: float<rad>) (innerRadius: float<m>) : Result<Operation, string> =
        if angle <= 0.0<rad> || angle > System.Math.PI * 1.0<rad> then
            Error(sprintf "Bockningsvinkeln måste ligga mellan 0° och 180°, fick %.1f°." (Units.toDegrees angle))
        elif innerRadius <= 0.0<m> then
            Error "Den inre bockningsradien måste vara positiv."
        else
            Ok(Bending { Angle = angle; InnerRadius = innerRadius })

    /// Glödgning vid given temperatur under given tid.
    let annealing (temperature: float<K>) (duration: float<s>) : Result<Operation, string> =
        if temperature <= 0.0<K> then
            Error "Temperaturen måste vara över absoluta nollpunkten."
        elif duration <= 0.0<s> then
            Error "Glödgningstiden måste vara positiv."
        else
            Ok(Annealing { Temperature = temperature; Duration = duration })

    /// Kort beskrivning för gränssnittet, t.ex. "Valsning 30 %".
    ///
    /// `sprintf` formaterar alltid tal på samma sätt (decimalpunkt), oberoende av
    /// datorns språkinställningar. Det gör resultatet förutsägbart och testbart.
    let describe (operation: Operation) : string =
        match operation with
        | Rolling p -> sprintf "Valsning %.0f %%" (p.ThicknessReduction * 100.0)
        | Bending p ->
            sprintf "Bockning %.0f°, R = %.1f mm" (Units.toDegrees p.Angle) (Units.toMm p.InnerRadius)
        | Annealing p ->
            sprintf "Glödgning %.0f °C, %.0f min" (Units.toCelsius p.Temperature) (p.Duration / 60.0<s>)
