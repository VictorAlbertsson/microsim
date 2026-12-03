# Microsim

Simulering av hur tillverknings- och bearbetningsoperationer påverkar ett materials
mikrostruktur och egenskaper. Man utgår från en enkel geometri (plåt, cylinder) och
applicerar en följd av operationer – ett *processträd* – där varje operation har
parametrar som reduktion, vinkel, temperatur och tid.

- **Fält** är simuleringen: varje punkt i materialet bär sitt eget tillstånd.
- **Zoner** är ett sätt att inspektera fälten vid valfritt steg.

## Struktur

| Projekt | Roll |
|---|---|
| `Microsim.Core` | Domän: operationer, materialmodeller, tillstånd, zoner (med måttenheter) |
| `Microsim.Numerics` | Svart låda: gles linjär algebra, FEM, lösare |
| `Microsim.Viz` | Egna Avalonia-kontroller: fältkartor, kornbilder, diagram |
| `Microsim.App` | Skrivbordsapp: Avalonia + FuncUI (Elmish/MVU) |
| `Microsim.Tests` | Verifiering mot analytiska lösningar (Expecto) |

Beroenden: `App → Viz → Core → Numerics`, och `Tests → Core, Numerics`.

## Dokumentation

Designbeslut dokumenteras steg för steg i [`docs/design/`](docs/design/), med motivering
och förklaringar av de begrepp som används:

- [Steg 1: Kärntyperna](docs/design/01-karntyper.md): måttenheter, tensorer, nät,
  materialtillstånd, operationer och historik
- [Steg 2: Materialmodellen](docs/design/02-materialmodell.md): materialdata,
  töjningsmått, hållfasthet (Hall–Petch, Taylor), deformationshårdnande
  (Kocks–Mecking) och hårdhet (Tabor)

## Kodkonventioner

- **Namn på engelska, kommentarer på svenska.** Engelska namn följer litteraturen och
  biblioteken; svenska kommentarer gör förklaringarna lättare att följa.
- **Svensk översättning av facktermer.** Typer och fält med materialtekniska eller
  numeriska facktermer börjar sin dokumentationskommentar med raden `sv: …`, t.ex.
  `DislocationDensity` → `sv: dislokationstäthet`. Översättningen syns när man håller
  muspekaren över namnet i editorn.
- **SI-enheter internt** (m, Pa, K, s) med F#:s måttenheter; mm, µm, MPa och °C bara
  vid in- och utmatning.
- **Ogiltiga värden stoppas när de skapas**, via funktioner som returnerar `Result`.

## Kom igång

Kräver .NET 10 SDK.

```bash
dotnet build
dotnet run --project src/Microsim.App
dotnet run --project tests/Microsim.Tests
```
