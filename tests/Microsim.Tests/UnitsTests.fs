/// Tester av måttenhetsomvandlingarna.
module Microsim.Tests.UnitsTests

open Expecto
open Microsim.Core
open Microsim.Tests.Helpers

let tests =
    testList "Units" [
        test "millimeter och mikrometer omvandlas till meter" {
            expectClose (Units.mm 2.0 / 1.0<m>) 0.002 "2 mm"
            expectClose (Units.um 50.0 / 1.0<m>) 5e-5 "50 µm"
        }

        test "megapascal omvandlas till pascal" {
            expectClose (Units.MPa 1.0 / 1.0<Pa>) 1e6 "1 MPa"
        }

        test "0 °C är 273,15 K" {
            expectClose (Units.celsius 0.0 / 1.0<K>) 273.15 "0 °C"
        }

        test "omvandlingarna går fram och tillbaka utan förlust" {
            expectClose (Units.toMm (Units.mm 3.5)) 3.5 "mm"
            expectClose (Units.toUm (Units.um 42.0)) 42.0 "µm"
            expectClose (Units.toMPa (Units.MPa 250.0)) 250.0 "MPa"
            expectClose (Units.toCelsius (Units.celsius 400.0)) 400.0 "°C"
            expectClose (Units.toDegrees (Units.degrees 90.0)) 90.0 "grader"
        }

        test "180° är π radianer" {
            expectClose (Units.degrees 180.0 / 1.0<rad>) System.Math.PI "180°"
        }
    ]
