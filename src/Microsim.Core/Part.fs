namespace Microsim.Core

// Detaljen: geometri plus materialtillstånd i varje punkt.
// Se docs/design/01-karntyper.md, avsnitt 6.

/// sv: detalj (arbetsstycke)
///
/// En detalj.
///
/// Konvention: arrayerna i en Part ändras aldrig efter att de skapats. En operation
/// skapar en ny Part med nya arrayer (t.ex. via Array.map). Det är en konvention,
/// inte något kompilatorn kontrollerar – F#-arrayer kan tekniskt sett ändras.
type Part =
    {
      /// sv: material
      ///
      /// Materialdata (konstanter). Det som ändras under processen finns i State.
      Material: Material
      /// sv: nät
      ///
      /// Geometrin.
      Mesh: Mesh
      /// Ett tillstånd per element, i samma ordning som elementen i nätet.
      State: MaterialPointState[] }

module Part =

    /// sv: plåt
    ///
    /// Rektangulär plåt (tvärsnitt längd × tjocklek) med samma tillstånd i alla punkter.
    let plate
        (material: Material)
        (length: float<m>)
        (thickness: float<m>)
        (nx: int)
        (ny: int)
        (initial: MaterialPointState)
        : Result<Part, string> =
        Mesh.rectangle length thickness nx ny
        |> Result.map (fun mesh ->
            { Material = material
              Mesh = mesh
              State = Array.create (Mesh.elementCount mesh) initial })
