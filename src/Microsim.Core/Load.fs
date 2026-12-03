namespace Microsim.Core

// Belastningen: gränssnittet mellan operationer och materialmodell.
// Se docs/design/01-karntyper.md, avsnitt 8.
//
//   Part ──► Operation ──► PointLoad[] ──► Materialmodell ──► nytt tillstånd
//                │
//                └──► nya nodpositioner
//
// Operationen vet hur materialet rör sig och värms, men inget om mikrostruktur.
// Materialmodellen vet hur mikrostrukturen reagerar, men inget om geometri.
// PointLoad är det gemensamma språket mellan dem.

/// sv: punktbelastning
///
/// Vad en operation utsätter en materialpunkt för under ett steg.
type PointLoad =
    {
      /// sv: deformationsinkrement (deformationsökning)
      ///
      /// Den *plastiska* formändringen under steget, ΔF. Ny deformationsgradient =
      /// ΔF · gammal. Enhetstensorn betyder ingen formändring (t.ex. vid glödgning).
      ///
      /// Operationen ansvarar för att skilja elastisk från plastisk deformation;
      /// här ingår bara den plastiska delen. Plastisk deformation bevarar volymen,
      /// så det ΔF = 1. Se docs/design/02-materialmodell.md, avsnitt 3.
      DeformationIncrement: Tensor2

      /// sv: varaktighet
      ///
      /// Stegets varaktighet. Behövs för töjningshastighet och för tidsberoende
      /// processer som återhämtning och rekristallisation.
      Duration: float<s>

      /// sv: temperatur
      ///
      /// Temperatur under steget. Konstant i v1; blir en kurva över tiden i v3.
      Temperature: float<K> }
