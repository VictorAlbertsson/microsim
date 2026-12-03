namespace Microsim.Core

// Från formändring till töjning.
// Se docs/design/02-materialmodell.md, avsnitt 3.
//
// Formändringen ΔF delas (tänkt) upp i en rotation och en sträckning. Rotationen
// deformerar inte materialet och räknas inte. Sträckningen beskrivs av två
// huvudsträckningar λ₁, λ₂ i planet (λ₃ = 1 i plant töjningstillstånd), och den
// ekvivalenta plastiska töjningen räknas ut ur deras logaritmer.

module Strain =

    /// Tolerans för volymbevarande: |det ΔF − 1| får inte vara större än så här.
    let volumeTolerance = 1e-6

    /// sv: huvudsträckningar, λ₁ ≥ λ₂
    ///
    /// Hur mycket materialet förlängs i de två vinkelräta riktningar där
    /// deformationen är en ren sträckning. Fås som rötterna ur egenvärdena till
    /// C = ΔFᵀ·ΔF, där rotationen har tagits bort.
    let principalStretches (deformation: Tensor2) : float * float =
        let c = Tensor2.mul (Tensor2.transpose deformation) deformation
        let trace = c.XX + c.YY
        let det = Tensor2.det c
        let discriminant = sqrt (max 0.0 (trace * trace - 4.0 * det))
        let largestSquared = (trace + discriminant) / 2.0
        // Det minsta egenvärdet räknas ut ur produkten (det C = λ₁²·λ₂²) i stället
        // för (spår − diskriminant) / 2, som ger stora avrundningsfel när
        // sträckningen är stor.
        let smallestSquared = det / largestSquared
        (sqrt largestSquared, sqrt smallestSquared)

    /// sv: ekvivalent plastisk töjning (ökning), Δε_p
    ///
    /// Δε_p = √(2/3 · (e₁² + e₂² + e₃²)), där eᵢ = ln λᵢ är de logaritmiska
    /// huvudtöjningarna och e₃ = 0 (plant töjningstillstånd).
    ///
    /// Ger Error om ΔF inte bevarar volymen: plastisk deformation gör alltid det,
    /// så ett annat det ΔF tyder på ett fel i operationen som skapade ΔF.
    let equivalentPlasticStrain (deformation: Tensor2) : Result<float, string> =
        let det = Tensor2.det deformation
        if det <= 0.0 then
            Error(sprintf "Formändringen vänder materialet ut och in (det ΔF = %g)." det)
        elif abs (det - 1.0) > volumeTolerance then
            Error(sprintf "Plastisk formändring måste bevara volymen, men det ΔF = %g." det)
        else
            let stretch1, stretch2 = principalStretches deformation
            let e1 = log stretch1
            let e2 = log stretch2
            Ok(sqrt (2.0 / 3.0 * (e1 * e1 + e2 * e2)))
