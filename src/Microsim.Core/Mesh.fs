namespace Microsim.Core

// Nätet: tvärsnittet uppdelat i ett regelbundet rutnät av fyrhörningselement.
// Se docs/design/01-karntyper.md, avsnitt 4.
//
// Numrering (exempel med Nx = 3, Ny = 2):
//
//   noder                    element
//   8 ── 9 ── 10 ── 11       ┌───┬───┬───┐
//   │    │    │     │        │ 3 │ 4 │ 5 │
//   4 ── 5 ── 6 ─── 7        ├───┼───┼───┤
//   │    │    │     │        │ 0 │ 1 │ 2 │
//   0 ── 1 ── 2 ─── 3        └───┴───┴───┘
//
// x växer åt höger (plåtens längd), y uppåt (tjockleken).

/// En punkt i planet.
type Point2 = { X: float<m>; Y: float<m> }

/// sv: nät (elementnät)
///
/// Strukturerat nät (eng. *structured mesh*) av element (eng. *element*) och noder
/// (eng. *node*).
///
/// Nätet följer materialet: när detaljen deformeras flyttas noderna, men varje
/// element innehåller fortfarande samma material.
type Mesh =
    {
      /// Antal element i x-led.
      Nx: int
      /// Antal element i y-led (genom tjockleken).
      Ny: int
      /// Nodernas aktuella positioner, (Nx + 1) · (Ny + 1) stycken.
      /// Nod (i, j) har index j · (Nx + 1) + i.
      Nodes: Point2[] }

module Mesh =

    /// Index för nod (i, j), där 0 ≤ i ≤ Nx och 0 ≤ j ≤ Ny.
    let nodeIndex (mesh: Mesh) (i: int) (j: int) : int = j * (mesh.Nx + 1) + i

    /// Index för element (i, j), där 0 ≤ i < Nx och 0 ≤ j < Ny.
    let elementIndex (mesh: Mesh) (i: int) (j: int) : int = j * mesh.Nx + i

    /// Antal element.
    let elementCount (mesh: Mesh) : int = mesh.Nx * mesh.Ny

    /// Elementets fyra noder, moturs med start i nedre vänstra hörnet.
    let elementNodes (mesh: Mesh) (element: int) : Point2[] =
        let i = element % mesh.Nx
        let j = element / mesh.Nx
        [| mesh.Nodes[nodeIndex mesh i j]
           mesh.Nodes[nodeIndex mesh (i + 1) j]
           mesh.Nodes[nodeIndex mesh (i + 1) (j + 1)]
           mesh.Nodes[nodeIndex mesh i (j + 1)] |]

    /// Elementets mittpunkt, beräknad som medelvärdet av hörnen.
    /// Här sitter elementets materialpunkt.
    let elementCentroid (mesh: Mesh) (element: int) : Point2 =
        let nodes = elementNodes mesh element
        { X = (nodes |> Array.sumBy _.X) / 4.0
          Y = (nodes |> Array.sumBy _.Y) / 4.0 }

    /// Elementets area, beräknad med "skosnöresformeln" (shoelace formula).
    /// Fungerar för godtyckliga fyrhörningar, alltså även efter deformation.
    let elementArea (mesh: Mesh) (element: int) : float<m ^ 2> =
        let p = elementNodes mesh element
        let mutable twiceArea = 0.0<m ^ 2>
        for k in 0..3 do
            let a = p[k]
            let b = p[(k + 1) % 4]
            twiceArea <- twiceArea + (a.X * b.Y - b.X * a.Y)
        abs twiceArea / 2.0

    /// Rektangulärt nät, längd × tjocklek, med nedre vänstra hörnet i origo.
    let rectangle (length: float<m>) (thickness: float<m>) (nx: int) (ny: int) : Result<Mesh, string> =
        if length <= 0.0<m> || thickness <= 0.0<m> then
            Error "Längd och tjocklek måste vara positiva."
        elif nx < 1 || ny < 1 then
            Error "Nätet måste ha minst ett element i varje riktning."
        else
            let dx = length / float nx
            let dy = thickness / float ny
            let nodes =
                [| for j in 0..ny do
                       for i in 0..nx do
                           { X = float i * dx; Y = float j * dy } |]
            Ok { Nx = nx; Ny = ny; Nodes = nodes }
