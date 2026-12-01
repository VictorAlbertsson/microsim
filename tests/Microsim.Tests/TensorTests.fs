/// Tester av tensorräkningen.
module Microsim.Tests.TensorTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

/// Deformationsgradienten för valsning med tjockleksreduktion r i plant
/// töjningstillstånd: tjockleken t₀ → t₀(1 − r), längden ökar så att volymen bevaras.
let private rollingF (r: float) = Tensor2.create (1.0 / (1.0 - r)) 0.0 0.0 (1.0 - r)

let private tolerance = 1e-12

let tests =
    testList "Tensor2" [
        test "enhetstensorn avbildar varje vektor på sig själv" {
            let x, y = Tensor2.apply Tensor2.identity (3.0<m>, -2.0<m>)
            expectClose (x / 1.0<m>) 3.0 "x"
            expectClose (y / 1.0<m>) -2.0 "y"
        }

        test "kolumnerna är vart axlarna avbildas" {
            let t = Tensor2.create 1.0 2.0 3.0 4.0
            let x1, y1 = Tensor2.apply t (1.0, 0.0)
            let x2, y2 = Tensor2.apply t (0.0, 1.0)
            Expect.equal (x1, y1) (1.0, 3.0) "x-axeln → första kolumnen"
            Expect.equal (x2, y2) (2.0, 4.0) "y-axeln → andra kolumnen"
        }

        test "produkt med enhetstensorn ändrar ingenting" {
            let t = Tensor2.create 1.0 2.0 3.0 4.0
            Expect.equal (Tensor2.mul t Tensor2.identity) t "T·I"
            Expect.equal (Tensor2.mul Tensor2.identity t) t "I·T"
        }

        test "produkten motsvarar att tillämpa tensorerna efter varandra" {
            let a = Tensor2.create 1.0 2.0 3.0 4.0
            let b = Tensor2.create 0.5 -1.0 2.0 1.5
            let v = (0.7, -1.3)
            let viaProduct = Tensor2.apply (Tensor2.mul a b) v
            let stepByStep = Tensor2.apply a (Tensor2.apply b v)
            expectClose (fst viaProduct) (fst stepByStep) "x"
            expectClose (snd viaProduct) (snd stepByStep) "y"
        }

        test "determinanten av en produkt är produkten av determinanterna" {
            let a = Tensor2.create 1.0 2.0 3.0 4.0
            let b = Tensor2.create 0.5 -1.0 2.0 1.5
            expectClose (Tensor2.det (Tensor2.mul a b)) (Tensor2.det a * Tensor2.det b) "det(ab)"
        }

        test "inversen tar tillbaka avbildningen" {
            let t = Tensor2.create 2.0 1.0 1.0 3.0
            let inv = expectOk (Tensor2.inverse t)
            Expect.isTrue (Tensor2.approxEqual tolerance (Tensor2.mul inv t) Tensor2.identity) "T⁻¹·T = I"
            Expect.isTrue (Tensor2.approxEqual tolerance (Tensor2.mul t inv) Tensor2.identity) "T·T⁻¹ = I"
        }

        test "en tensor med determinant noll saknar invers" {
            expectError (Tensor2.inverse (Tensor2.create 1.0 2.0 2.0 4.0)) "kolumnerna är parallella"
        }

        test "transponatet speglar över diagonalen" {
            Expect.equal
                (Tensor2.transpose (Tensor2.create 1.0 2.0 3.0 4.0))
                (Tensor2.create 1.0 3.0 2.0 4.0)
                "Tᵀ"
        }

        // Fysikaliskt kontrolltest: plastisk deformation bevarar volymen.
        test "valsningens deformationsgradient bevarar volymen (det F = 1)" {
            for r in [ 0.1; 0.3; 0.5; 0.9 ] do
                expectClose (Tensor2.det (rollingF r)) 1.0 $"reduktion {r}"
        }

        // Fysikaliskt kontrolltest: två stick ska ge samma form som ett stick med
        // samma totala reduktion. 30 % följt av 30 % ger 1 − 0,7² = 51 %.
        test "två valsstick motsvarar ett stick med samma totala reduktion" {
            let twoPasses = Tensor2.mul (rollingF 0.3) (rollingF 0.3)
            let onePass = rollingF (1.0 - 0.7 * 0.7)
            Expect.isTrue (Tensor2.approxEqual tolerance twoPasses onePass) "F₂·F₁"
        }
    ]
