/// Tester av nätet.
module Microsim.Tests.MeshTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

let private length = Units.mm 100.0
let private thickness = Units.mm 2.0

let tests =
    testList "Mesh" [
        test "rätt antal noder och element" {
            let mesh = expectOk (Mesh.rectangle length thickness 10 4)
            Expect.equal mesh.Nodes.Length (11 * 5) "noder: (Nx + 1)(Ny + 1)"
            Expect.equal (Mesh.elementCount mesh) 40 "element: Nx · Ny"
        }

        test "hörnnoderna ligger i rektangelns hörn" {
            let mesh = expectOk (Mesh.rectangle length thickness 10 4)
            let corner i j = mesh.Nodes[Mesh.nodeIndex mesh i j]
            Expect.equal (corner 0 0) { X = 0.0<m>; Y = 0.0<m> } "nedre vänstra"
            expectClose (Units.toMm (corner 10 4).X) 100.0 "övre högra, x"
            expectClose (Units.toMm (corner 10 4).Y) 2.0 "övre högra, y"
        }

        test "elementareorna summerar till hela tvärsnittets area" {
            let mesh = expectOk (Mesh.rectangle length thickness 10 4)
            let total = [ 0 .. Mesh.elementCount mesh - 1 ] |> List.sumBy (Mesh.elementArea mesh)
            expectClose (total / 1.0<m ^ 2>) (length * thickness / 1.0<m ^ 2>) "ΣA = L · t"
        }

        test "elementets mittpunkt ligger mitt i elementet" {
            let mesh = expectOk (Mesh.rectangle length thickness 10 4)
            // Element (0, 0) täcker 0–10 mm i x och 0–0,5 mm i y.
            let c = Mesh.elementCentroid mesh (Mesh.elementIndex mesh 0 0)
            expectClose (Units.toMm c.X) 5.0 "x"
            expectClose (Units.toMm c.Y) 0.25 "y"
        }

        test "arean beräknas rätt även för ett snett element" {
            // Skjuv ett nät med ett element: överkanten flyttas 1 m åt höger.
            // Ett parallellogram har samma area som rektangeln (bas · höjd).
            let mesh = expectOk (Mesh.rectangle 2.0<m> 1.0<m> 1 1)
            let sheared =
                { mesh with
                    Nodes = mesh.Nodes |> Array.map (fun p -> { p with X = p.X + p.Y }) }
            expectClose (Mesh.elementArea sheared 0 / 1.0<m ^ 2>) 2.0 "parallellogram"
        }

        test "ogiltiga mått och nätstorlekar ger fel" {
            expectError (Mesh.rectangle 0.0<m> thickness 10 4) "längd noll"
            expectError (Mesh.rectangle length -1.0<m> 10 4) "negativ tjocklek"
            expectError (Mesh.rectangle length thickness 0 4) "inga element i x"
        }
    ]
