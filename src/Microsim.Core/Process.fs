namespace Microsim.Core

// Processen och historiken.
// Se docs/design/01-karntyper.md, avsnitt 9. Målet med ett riktigt processträd
// beskrivs i avsnitt 12.4.

/// En process: en startdetalj och en följd av operationer.
/// I v1 en lista (ingen förgrening).
type Process =
    { Initial: Part
      Operations: Operation list }

/// Resultatet av ett steg i processen.
type Step =
    {
      /// Operationen som utfördes.
      Operation: Operation
      /// Belastningen i varje materialpunkt. Sparas för att kunna visa en punkts
      /// historik i gränssnittet.
      Loads: PointLoad[]
      /// Detaljen efter steget.
      After: Part }

/// Hela simuleringens resultat: startdetaljen och alla steg.
///
/// Eftersom detaljerna är oföränderliga kan alla mellanresultat sparas utan att de
/// påverkar varandra.
type History =
    { Initial: Part
      Steps: Step list }

module History =

    /// Antal steg.
    let stepCount (history: History) : int = List.length history.Steps

    /// Detaljen efter steg k, där k = 0 är startdetaljen och k = stepCount är
    /// slutresultatet. Används av stegreglaget i gränssnittet.
    let partAt (k: int) (history: History) : Result<Part, string> =
        if k = 0 then
            Ok history.Initial
        elif k >= 1 && k <= stepCount history then
            Ok (List.item (k - 1) history.Steps).After
        else
            Error $"Steg {k} finns inte; historiken har {stepCount history} steg."
