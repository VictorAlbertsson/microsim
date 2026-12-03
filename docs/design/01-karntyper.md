# Steg 1: Kärntyperna i `Microsim.Core`

> **Status:** godkänt. Besluten finns i [avsnitt 11](#11-beslut), planerade
> utbyggnader i [avsnitt 12](#12-planerade-utbyggnader).

Det här dokumentet beskriver de grundläggande datatyperna som resten av programmet
bygger på, och **varför** de ser ut som de gör. Typerna är det svåraste att ändra i
efterhand – allt annat (operationer, materialmodeller, visualisering) skrivs mot dem –
så det är värt att tänka igenom dem noggrant innan vi skriver kod.

Dokumentet förutsätter inga förkunskaper utöver grundläggande hållfasthetslära och
F#. Där något är "överkurs" står det, tillsammans med en förklaring.

---

## Innehåll

1. [Översikt: vad behöver vi representera?](#1-översikt-vad-behöver-vi-representera)
2. [Måttenheter](#2-måttenheter)
3. [Tensorer: deformation och spänning](#3-tensorer-deformation-och-spänning)
4. [Nätet: geometrin i tvärsnittet](#4-nätet-geometrin-i-tvärsnittet)
5. [Materialtillståndet i en punkt](#5-materialtillståndet-i-en-punkt)
6. [Detaljen (`Part`)](#6-detaljen-part)
7. [Operationer](#7-operationer)
8. [Belastningen: gränssnittet mellan operation och material](#8-belastningen-gränssnittet-mellan-operation-och-material)
9. [Processen och historiken](#9-processen-och-historiken)
10. [Filstruktur och tester](#10-filstruktur-och-tester)
11. [Beslut](#11-beslut)
12. [Planerade utbyggnader](#12-planerade-utbyggnader)

---

## 1. Översikt: vad behöver vi representera?

Grundidén i Microsim är:

```
Startdetalj ──► Operation 1 ──► Operation 2 ──► … ──► Slutdetalj
   (Part)                                               (Part)
     │               │               │
  tillstånd       tillstånd       tillstånd       ← sparas efter varje steg
  steg 0          steg 1          steg 2
```

En **detalj** (`Part`) består av en **geometri** (var materialet befinner sig) och ett
**materialtillstånd** i varje punkt (hur materialet "mår": hur mycket det deformerats,
hur stora kornen är osv.). En **operation** (valsning, bockning, glödgning) tar en
detalj och ger en ny detalj.

Vi behöver alltså typer för:

| Begrepp | Typ | Avsnitt |
|---|---|---|
| Fysikaliska storheter med enheter | måttenheter (`float<m>`, `float<Pa>` …) | 2 |
| Formändring och spänning | `Tensor2`, `Stress` | 3 |
| Geometrin | `Mesh` | 4 |
| Tillståndet i en punkt | `MaterialPointState` | 5 |
| Detaljen | `Part` | 6 |
| Operationerna och deras parametrar | `Operation` | 7 |
| Vad en operation gör med varje punkt | `PointLoad` | 8 |
| Följden av steg och resultatet efter varje | `Process`, `History` | 9 |

Två principer går igen genom hela designen:

- **Oföränderlighet.** Ingen typ ändras på plats. En operation skapar en *ny* detalj
  och lämnar den gamla orörd. Det gör historiken (tillståndet efter varje steg)
  gratis: vi behåller helt enkelt alla mellanresultat.
- **Ogiltiga värden ska inte gå att skapa.** En valsning med reduktionen 150 % eller en
  negativ temperatur ska stoppas när värdet skapas, inte upptäckas djupt inne i en
  beräkning. Se avsnitt 7.

---

## 2. Måttenheter

### Problemet

Fysikkod räknar med tal som *betyder* något: 2,0 kan vara 2 mm, 2 MPa eller 2 sekunder.
Blandar man ihop dem blir resultatet fel utan att något kraschar. Klassiska fel:

- att addera en spänning i MPa till en i Pa,
- att använda °C där en formel kräver kelvin (vanligt i Arrhenius-uttryck som
  `exp(-Q / (R·T))` – med °C blir svaret helt fel),
- att råka multiplicera där man skulle dividera (t.ex. `k * sqrt d` i stället för
  `k / sqrt d` i Hall–Petch).

### Lösningen: F#:s måttenheter

F# kan märka flyttal med enheter, och kompilatorn kontrollerar att räkningen går ihop:

```fsharp
[<Measure>] type m     // meter
[<Measure>] type s     // sekund
[<Measure>] type K     // kelvin
[<Measure>] type kg    // kilogram
[<Measure>] type mol   // mol

[<Measure>] type N  = kg * m / s^2   // newton
[<Measure>] type Pa = N / m^2        // pascal
[<Measure>] type J  = N * m          // joule

let thickness = 0.002<m>
let time = 3600.0<s>
let wrong = thickness + time   // ← kompileringsfel: m och s går inte att addera
```

Enheterna finns **bara vid kompileringen**. I det färdiga programmet är `float<m>` ett
helt vanligt flyttal – det kostar ingenting i prestanda.

### Beslut: SI-enheter internt, "ingenjörsenheter" i gränssnittet

Inom materialteknik använder man ofta MPa för spänning, µm för kornstorlek och °C för
temperatur. Vi kunde låta koden använda dem direkt, men det gör formlerna krångligare:
varje formel måste då hålla reda på faktorer som 10⁶ och 10⁻⁶.

**Förslag:** alla beräkningar sker i rena SI-enheter (m, Pa, K, s). Omvandlingen till
MPa, µm och °C sker bara när värden visas eller matas in, via hjälpfunktioner:

```fsharp
module Units =
    let mm (x: float) : float<m> = x * 1e-3<m>
    let um (x: float) : float<m> = x * 1e-6<m>        // mikrometer
    let MPa (x: float) : float<Pa> = x * 1e6<Pa>
    let toMPa (p: float<Pa>) : float = p / 1e6<Pa>

let d0 = Units.um 50.0          // 50 µm, lagras som 5e-5<m>
```

**Motivering:** en enda konvention gör att formlerna i koden ser ut precis som i
läroboken, utan omräkningsfaktorer. Felrisken samlas på ett ställe (in- och utmatning)
i stället för att spridas ut i varje formel.

### Ett specialfall värt att förstå: °C

Kelvin och grader Celsius skiljer sig med en **förskjutning** (0 °C = 273,15 K), inte med
en **faktor**. Måttenheter kan bara uttrycka faktorer (1 MPa = 10⁶ Pa). Därför finns °C
inte som enhet hos oss. I stället finns två funktioner:

```fsharp
let celsius (c: float) : float<K> = (c + 273.15) * 1.0<K>
let toCelsius (t: float<K>) : float = float t - 273.15
```

Konsekvensen är att all temperatur i koden är absolut temperatur, vilket är det
fysikaliskt korrekta i alla formler vi kommer att använda.

### Dimensionslösa storheter

Töjning (ε), andelar (t.ex. rekristalliserad andel X) och vinklar i radianer saknar
enhet och är vanliga `float`. Det är korrekt fysikaliskt, men betyder att kompilatorn
inte kan skilja en töjning från en andel. Det accepterar vi; namnen på fälten får
bära den informationen.

---

## 3. Tensorer: deformation och spänning

> *Delvis överkurs.* Tensorer möter du ordentligt i hållfasthetsläran.

### Vad är en tensor?

En tensor (av andra ordningen) är en **linjär funktion från vektorer till vektorer**:
en vektor in, en vektor ut. Matrisen är funktionens "tabell" i ett valt
koordinatsystem.

I programmeringstermer är en tensor en funktion `Vector -> Vector`. Eftersom den är
linjär behöver vi inte lagra hela funktionen – det räcker att veta vad den gör med
koordinataxlarna, eftersom varje vektor är en kombination av dem. Resultaten för
axlarna är matrisens **kolumner**, och det är de fyra talen i `Tensor2`.

- **Spänningstensorn σ:** in går normalen **n** till ett tänkt snitt genom materialet,
  ut kommer kraften per area **t** på det snittet: **t** = σ·**n**. En enda tensor
  ger alltså kraften på *alla* tänkbara snitt genom punkten.
- **Deformationsgradienten F:** in går en liten materiallinje d**X** före
  deformationen, ut kommer samma linje efter: d**x** = F·d**X**.

**Normal- och skjuvspänning.** Första kolumnen i σ är kraften per area på ett snitt
vinkelrätt mot x-axeln: (σxx, σxy). σxx verkar vinkelrätt mot snittet
(normalspänning), σxy längs snittet (skjuvspänning). Diagonalen ger alltså
normalspänningarna och elementen utanför diagonalen skjuvspänningarna.
Spänningstensorn är dessutom **symmetrisk** (σxy = σyx) – annars skulle en liten
materialkub börja rotera av sig själv, i strid med momentjämvikt.

Vrider man snittet ändras fördelningen mellan normal- och skjuvdel. Det finns alltid
riktningar där skjuvspänningen är noll (*huvudspänningsriktningar*) – det är vad
Mohrs cirkel visar.

**F är annorlunda.** För F kan elementen utanför diagonalen också komma från en ren
rotation, utan någon formändring. En vridning 90° ger F = [[0, −1], [1, 0]] utan att
något deformerats. F är därför inte symmetrisk, och regeln "utanför diagonalen =
skjuvning" gäller inte. Att skilja formändring från rotation (polär uppdelning) blir
viktigt när kornen ritas: en rotation gör dem inte avlånga.

Två distinktioner som är lätta att blanda ihop:

- **Tensor och matris.** Vrider man koordinatsystemet ändras matrisens siffror, men
  tensorn – det fysikaliska sambandet – är densamma.
- **Tensor och tensorfält.** En tensor hör till *en* punkt. Ett tensorfält är en
  tensor i varje punkt. Det är vad simuleringen har: ett σ och ett F per
  materialpunkt.

### Plant töjningstillstånd – varför 2D räcker för plåten

Vi simulerar plåten i ett **tvärsnitt**: x-axeln längs plåten, y-axeln genom
tjockleken. Den tredje riktningen, z (plåtens bredd), ritar vi inte.

```
        y (tjocklek)
        ▲
        │ ┌─────────────────────────────┐
        │ │                             │  ← tvärsnitt, L × t
        │ └─────────────────────────────┘
        └──────────────────────────────────► x (längd)
       z (bredd) pekar ut ur pappret
```

Vid valsning och bockning av en bred plåt kan materialet i praktiken inte flyta i
bredd­riktningen – det hålls fast av materialet bredvid. Det kallas **plant
töjningstillstånd** (*plane strain*): ingen töjning i z-led. Därmed beskrivs hela
deformationen av vad som händer i xy-planet.

### Deformationsgradienten F

**F** beskriver hur en liten bit material har ändrat form: hur den sträckts, tryckts
ihop, skjuvats och roterats. Den är en 2×2-matris (i planet):

```fsharp
/// Allmän 2×2-tensor. Dimensionslös.
type Tensor2 = { XX: float; XY: float; YX: float; YY: float }
```

Exempel: en valsning från tjockleken t₀ till t ger (eftersom volymen bevaras och
bredden är konstant):

```
F = | t₀/t   0    |      materialet förlängs i x-led
    |  0    t/t₀  |      och blir tunnare i y-led
```

**Varför vi behöver F:** den bestämmer hur kornen ser ut. Ett runt korn som utsätts för
F blir en ellips – precis det vi vill rita i kornbilden. Vi lagrar F räknat från
**senaste rekristallisationen**: när nya korn bildas är de runda igen, och F
nollställs till enhetsmatrisen.

### Spänning

Spänningen (i pascal) är symmetrisk (σxy = σyx). Den har dessutom en z-komponent trots
att töjningen i z är noll – materialet *vill* ändra bredd (tvärkontraktion) men hindras,
och då uppstår en spänning i z-led:

```fsharp
/// Spänningstensor i plant töjningstillstånd.
/// σzz ≠ 0 eftersom bredden hålls fast.
type Stress = { XX: float<Pa>; YY: float<Pa>; ZZ: float<Pa>; XY: float<Pa> }
```

Vi använder `Stress` för **restspänningar**: spänningar som finns kvar i materialet när
verktygen tagits bort. De uppstår t.ex. vid bockning (se steg i v1) och är viktiga
senare för de magnetiska egenskaperna.

### Varför egna typer och inte ett matrisbibliotek?

Våra tensorer är små och fasta (2×2), och fälten heter `XX`, `XY` … vilket gör formlerna
läsbara och direkt jämförbara med läroboken. Ett generellt matrisbibliotek skulle
tillföra indexering (`F.[0,1]`) och förlora enheterna. Vi lägger till de operationer vi
behöver (multiplikation, determinant, invers) som små funktioner.

---

## 4. Nätet: geometrin i tvärsnittet

### Idén

Vi delar tvärsnittet i små rektanglar – **element** – i ett regelbundet rutnät.
Hörnen kallas **noder**.

```
  noder: ●     element: [ ]

  ●───●───●───●───●
  │ 0 │ 1 │ 2 │ 3 │      nx = 4 element i x-led
  ●───●───●───●───●      ny = 2 element i y-led
  │ 4 │ 5 │ 6 │ 7 │
  ●───●───●───●───●
```

```fsharp
type Point2 = { X: float<m>; Y: float<m> }

type Mesh = {
    /// Antal element i x- respektive y-led.
    Nx: int
    Ny: int
    /// Nodernas *aktuella* positioner. Index: j * (Nx + 1) + i.
    Nodes: Point2[]
}
```

### Varför strukturerat nät?

| Alternativ | För | Emot |
|---|---|---|
| **Strukturerat rutnät** (förslag) | Enkelt att förstå och indexera, grannar hittas direkt, räcker för plåt och cylinder | Klarar inte godtyckliga former |
| Ostrukturerat nät (trianglar) | Godtyckliga former | Mer komplex datastruktur, behöver nätgenerator |
| Voxlar (fasta pixlar) | Mycket enkelt | Kan inte följa materialet när det deformeras |

Vi arbetar med enkla geometrier, så det strukturerade nätet räcker – och det är
precis vad den finita elementmetoden (FEM) senare behöver. Nätet **följer med
materialet**: när plåten valsas flyttas noderna. Det gör att varje element alltid
innehåller "samma" material, och dess tillstånd kan följas genom hela processen.

### Var lagras tillståndet?

I **elementens mittpunkter** – en *materialpunkt* per element. Tillståndsfältet är
alltså en array med `Nx * Ny` värden. Med FEM i v2 kan det bli flera punkter per
element (s.k. Gausspunkter, *överkurs*), men en punkt räcker för v1.

### Enheter i nätet – en avvägning

Numerics-projektet (FEM, lösare) arbetar med rena flyttal. Nätet ligger däremot i
Core och har enheter. När FEM kommer i v2 översätts nätet till rena tal vid gränsen
mellan projekten. Det är en medveten avvägning: enheterna skyddar domänkoden, och
numeriken behöver dem inte.

---

## 5. Materialtillståndet i en punkt

Detta är hjärtat i simuleringen: allt som beskriver materialets *inre* tillstånd i en
punkt.

```fsharp
type MaterialPointState = {
    /// Ackumulerad ekvivalent plastisk töjning, ε_p (dimensionslös).
    EquivalentPlasticStrain: float

    /// Dislokationstäthet i den *deformerade* (ej rekristalliserade) delen, ρ.
    /// Enhet: meter dislokationslinje per kubikmeter = 1/m².
    DislocationDensity: float<1/m^2>

    /// Kornstorlek hos de ursprungliga kornen, mätt innan de deformerades.
    ReferenceGrainSize: float<m>

    /// Deformationsgradient sedan senaste rekristallisationen. Ger kornens form.
    DeformationGradient: Tensor2

    /// Andel av volymen som rekristalliserat, X ∈ [0, 1].
    RecrystallizedFraction: float

    /// Kornstorlek hos de nya, rekristalliserade kornen.
    RecrystallizedGrainSize: float<m>

    /// Restspänning.
    ResidualStress: Stress

    /// Högsta temperatur punkten upplevt (för zoner som "värmepåverkad").
    PeakTemperature: float<K>
}
```

Varje fält är motiverat nedan.

### ε_p och F – varför båda?

De låter som samma sak men är det inte. **F** beskriver nettoformändringen; **ε_p**
summerar *all* plastisk deformation längs vägen.

Exempel: bocka en plåt fram och tillbaka tio gånger. Formen är ungefär densamma som
från början (F ≈ enhetsmatrisen), men materialet har deformerats kraftigt – det har
hårdnat och kan till och med spricka (det är så man bryter av ett gem). ε_p är stor.

- **F** → kornens form (bilden)
- **ε_p** → deformationshårdnande (egenskaperna)

### Dislokationstäthet ρ

Plastisk deformation sker genom att **dislokationer** – linjedefekter i kristallgittret
– rör sig. När materialet deformeras bildas fler, de trasslar in sig i varandra, och
materialet blir hårdare (*deformationshårdnande*). Sambandet mellan ρ och
sträckgränsen (Taylor-sambandet, σ ∝ √ρ) kommer i materialmodellen.

Varför inte bara använda ε_p för hårdheten? För att ρ kan **minska utan att ε_p
ändras**: vid glödgning ordnar dislokationerna om sig och förintar varandra
(*återhämtning*), och materialet mjuknar. ε_p är historik; ρ är tillstånd.

Typiska värden: 10¹⁰–10¹² /m² i glödgat material, 10¹⁴–10¹⁶ /m² i kraftigt kallbearbetat.

### Två kornpopulationer under rekristallisation

Under glödgning av kallbearbetat material bildas nya, dislokationsfria korn som
växer och äter upp de gamla deformerade kornen. Mitt i processen finns **båda**:

```
  X = 0           X = 0,4              X = 1
  ╱╱╱╱╱╱╱╱       ╱╱╱○○╱╱○             ○○○○○○○○
  ╱╱╱╱╱╱╱╱       ╱○○○╱╱╱╱             ○○○○○○○○
  deformerat     blandat              helt rekristalliserat
```

Därför finns:

- `ReferenceGrainSize` + `DeformationGradient` → de gamla, utdragna kornen
- `RecrystallizedFraction` + `RecrystallizedGrainSize` → de nya, runda kornen
- `DislocationDensity` gäller den deformerade delen (de nya kornen har låg ρ)

När X når 1 "återställs" tillståndet: de nya kornen blir referensen, F blir
enhetsmatrisen och X sätts till 0. Då kan en ny kallbearbetning följa.

### PeakTemperature

Den högsta temperaturen punkten varit med om. Används för zoner ("har denna del
värmts över rekristallisationstemperaturen?") och blir central när svetsning och
härdning kommer i senare versioner.

### Vad som *inte* är med – och varför

Tidigare pratade vi om att reservera plats för faser och textur. **Mitt förslag är att
inte lägga in tomma platshållarfält.** Ett fält som alltid är tomt är förvirrande
("används det här?") och bär ingen information.

Det som gör senare tillägg billiga är i stället att tillståndet bara skapas på **ett
ställe**:

```fsharp
module MaterialPointState =
    /// Glödgat utgångsmaterial. Ger Error vid orimliga värden (t.ex. negativ kornstorlek).
    let annealed (grainSize: float<m>) (dislocationDensity: float<1/m^2>) (temperature: float<K>)
        : Result<MaterialPointState, string> = …
```

När faser läggs till i v4 lägger vi till ett fält och uppdaterar den här funktionen;
kompilatorn visar sedan exakt vilka andra ställen som behöver ändras. Det är en av de
stora fördelarna med F#: ändringar av typer är säkra eftersom kompilatorn hittar
alla berörda ställen.

---

## 6. Detaljen (`Part`)

```fsharp
type Part = {
    Mesh: Mesh
    /// Ett tillstånd per element, i samma ordning som elementen i nätet.
    State: MaterialPointState[]
}
```

Plus en funktion som skapar en rektangulär plåt:

```fsharp
module Part =
    /// Rektangulär plåt, längd × tjocklek, i glödgat tillstånd.
    val plate : length: float<m> -> thickness: float<m>
                -> nx: int -> ny: int
                -> initial: MaterialPointState -> Result<Part, string>
```

**Materialdata** (elasticitetsmodul, hårdnandeparametrar, aktiveringsenergier …) finns
inte med i `Part` än. Den kommer i nästa steg tillsammans med materialmodellen,
eftersom det är först där vi vet exakt vilka parametrar som behövs.

### En detalj om arrayer och oföränderlighet

F#-arrayer *kan* ändras på plats, till skillnad från listor och records. Vi använder
ändå arrayer för fälten eftersom de är snabba och indexerbara, men med regeln att
**ingen kod ändrar en array efter att den skapats** – nya fält skapas med t.ex.
`Array.map`. Detta är en konvention, inte något kompilatorn garanterar, så den
dokumenteras här och i koden.

---

## 7. Operationer

### Varianttyp

Operationerna är en **varianttyp** (*discriminated union*): ett värde är *exakt en*
av de uppräknade sorterna, och varje sort har sina egna parametrar.

```fsharp
type RollingParameters = {
    /// Relativ tjockleksreduktion, r = (t₀ − t) / t₀, där 0 < r < 1.
    ThicknessReduction: float
}

type BendingParameters = {
    /// Bockningsvinkel, 0 < vinkel ≤ 180°.
    Angle: float<rad>
    /// Inre bockningsradie.
    InnerRadius: float<m>
}

type AnnealingParameters = {
    Temperature: float<K>
    Duration: float<s>
}

type Operation =
    | Rolling of RollingParameters
    | Bending of BendingParameters
    | Annealing of AnnealingParameters
```

Parametertyperna har suffixet `Parameters` för att inte krocka med varianternas namn
(`Rolling` är varianten, `RollingParameters` dess data).

Fördelen: när koden hanterar en operation med `match`, varnar kompilatorn om en sort
glöms bort. Lägger vi senare till `Upsetting` (stukning) pekar kompilatorn ut varje
ställe som behöver uppdateras.

### Vad som medvetet saknas i v1

- **Valsens radie och temperatur vid valsning.** I v1 räknar vi valsning som en
  homogen, kall deformation. Då beror resultatet bara på reduktionen. Att ha med
  parametrar som inte påverkar något vore missvisande. De läggs till när modellen
  faktiskt använder dem (radien för inhomogen skjuvning nära ytan, temperaturen i
  varmbearbetningen i v3).
- **Flera stick.** Valsning i tre stick blir helt enkelt tre `Rolling`-operationer i
  följd. Det är både enklare och mer realistiskt (mellan sticken kan man t.ex. glödga).

### Validering: "smarta konstruktorer"

En reduktion på 150 % eller en negativ glödgningstid är meningslös. I stället för att
kontrollera det överallt där värdena används, kontrolleras det **när värdet skapas**:

```fsharp
module Operation =
    let rolling (thicknessReduction: float) : Result<Operation, string> =
        if thicknessReduction <= 0.0 || thicknessReduction >= 1.0 then
            Error (sprintf "Tjockleksreduktionen måste ligga mellan 0 och 1, fick %g." thicknessReduction)
        else
            Ok (Rolling { ThicknessReduction = thicknessReduction })

    // Motsvarande: Operation.bending, Operation.annealing
```

`Result` är F#:s sätt att säga "antingen ett giltigt värde (`Ok`) eller ett felmeddelande
(`Error`)". Gränssnittet kan visa felmeddelandet direkt för användaren.

*Begränsning:* i F# går det fortfarande att skapa `{ ThicknessReduction = 1.5 }` direkt
och kringgå kontrollen. Det finns sätt att förhindra det (privata konstruktorer), men
de gör koden tyngre. Vi använder konventionen "skapa alltid via funktionerna i
`Operation`", och operationerna kontrollerar dessutom själva sina indata.

---

## 8. Belastningen: gränssnittet mellan operation och material

Det här är det viktigaste designbeslutet i steget.

### Separationen

Vi har tidigare bestämt att:

- **operationer** vet hur materialet *rör sig och värms* men inget om mikrostruktur,
- **materialmodellen** vet hur mikrostrukturen *reagerar* men inget om geometri.

De behöver ett gemensamt språk – en beskrivning av vad som händer i varje punkt
under ett steg. Det är `PointLoad`:

```fsharp
/// Vad en operation utsätter en materialpunkt för under ett steg.
type PointLoad = {
    /// Den *plastiska* formändringen under steget, ΔF. Ny F = ΔF · gammal F.
    /// (Preciserat i steg 2: operationen skiljer elastiskt från plastiskt.)
    DeformationIncrement: Tensor2
    /// Hur lång tid steget tar (för töjningshastighet och tidsberoende processer).
    Duration: float<s>
    /// Temperatur under steget (konstant i v1).
    Temperature: float<K>
}
```

```
               ┌────────────┐   PointLoad[]   ┌────────────────┐
  Part ──────► │ Operation  │ ──────────────► │ Materialmodell │ ──► nytt tillstånd
               │ (geometri) │                 │ (mikrostruktur)│
               └────────────┘                 └────────────────┘
                     │
                     └──► nya nodpositioner
```

Exempel:

- **Valsning:** ΔF enligt avsnitt 3, rumstemperatur, kort tid.
- **Bockning:** ΔF varierar genom tjockleken – sträckning på utsidan, kompression på
  insidan, ingenting i mitten (neutrala lagret).
- **Glödgning:** ΔF = enhetsmatrisen (ingen formändring), hög temperatur, lång tid.

**Motivering:** med den här uppdelningen kan vi byta materialmodell (t.ex. från
järn till aluminium) utan att röra operationerna, och förbättra en operation (t.ex.
byta en analytisk bockningsformel mot FEM) utan att röra materialmodellen.

*Senare utökning:* i v3 blir temperaturen en kurva över tiden i stället för ett
konstant värde, och restspänningar från bockningen behöver också följa med. Det blir
fält som läggs till här.

---

## 9. Processen och historiken

```fsharp
/// En process: en startdetalj och en följd av operationer.
type Process = {
    Initial: Part
    Operations: Operation list
}

/// Resultatet av ett steg.
type Step = {
    Operation: Operation
    /// Belastningen i varje punkt (sparas för att kunna visa punktens historik).
    Loads: PointLoad[]
    /// Detaljen *efter* steget.
    After: Part
}

/// Hela simuleringens resultat.
type History = {
    Initial: Part
    Steps: Step list
}
```

Från `History` kan gränssnittet:

- visa detaljen efter valfritt steg (stegreglaget),
- följa en enskild punkt genom alla steg ("hur ändrades hårdheten här?"),
- räkna om från ett visst steg när en parameter ändras: stegen före kan återanvändas.

### Lista, inte träd – än så länge

Vi har kallat det ett "processträd", men i v1 är det en **lista**: ett steg i taget. Ett
riktigt träd skulle tillåta *förgreningar*: samma start, två olika processvägar, och
jämförelse sida vid sida ("glödga före eller efter bockningen?"). Det är en spännande
utbyggnad, men listan räcker för v1, och en förgrening kan läggas ovanpå senare
(två `Process` med samma `Initial`).

---

## 10. Filstruktur och tester

I F# spelar filordningen roll: en fil kan bara använda det som definierats ovanför
den. Ordningen speglar därför beroendena:

```
src/Microsim.Core/
├─ Units.fs        måttenheter och omvandlingar (mm, µm, MPa, °C)
├─ Tensor.fs       Tensor2, Stress och räkneoperationer
├─ Mesh.fs         Point2, Mesh, skapa rektangulärt nät
├─ State.fs        MaterialPointState
├─ Part.fs         Part, skapa plåt
├─ Operation.fs    Operation + smarta konstruktorer
├─ Load.fs         PointLoad
└─ Process.fs      Process, Step, History
```

Steg 1 innehåller **inga beräkningar** – operationerna gör ingenting ännu. Testerna
kontrollerar därför att typerna och hjälpfunktionerna är rätt:

| Test | Vad det säkerställer |
|---|---|
| `mm 2.0 = 0.002<m>`, `MPa 1.0 = 1e6<Pa>`, °C ↔ K fram och tillbaka | omvandlingar |
| Tensorer: identitet, determinant, multiplikation, invers | räkneoperationerna |
| `det F = 1` för valsningens F | volymbevarande (ett fysikaliskt kontrolltest) |
| Plåtens nät: rätt antal noder/element, elementareorna summerar till L·t | nätgenereringen |
| Ogiltiga parametrar ger `Error` (reduktion ≤ 0 eller ≥ 1, negativ tid …) | valideringen |
| Startdetaljen har samma tillstånd i alla punkter | konstruktionen |

---

## 11. Beslut

Alla förslag godkändes.

| # | Beslut | Förkastat alternativ | Uppföljning |
|---|---|---|---|
| 1 | SI-enheter internt, MPa/µm/°C bara i in- och utmatning | ingenjörsenheter direkt i koden | – |
| 2 | Inga tomma platshållarfält; tillståndet skapas på *ett* ställe | tomma fält för faser och textur | [12.1](#121-tillägg-i-materialtillståndet) |
| 3 | Valsning i v1 utan valsradie och temperatur | ta med dem oanvända | [12.3](#123-tillägg-i-operationerna) |
| 4 | En materialpunkt per element (i mittpunkten) | flera punkter per element | [12.2](#122-när-en-materialpunkt-per-element-inte-räcker) |
| 5 | Linjär process (lista) i v1 | träd från början | [12.4](#124-målet-ett-riktigt-processträd) |
| 6 | Materialdata kommer med materialmodellen | definiera dem nu | – |

---

## 12. Planerade utbyggnader

Det här avsnittet håller reda på vad som medvetet lämnats utanför v1, så att det inte
glöms bort och så att det framgår *när* och *varför* det behövs.

### 12.1 Tillägg i materialtillståndet

| Version | Nya fält i `MaterialPointState` | Varför |
|---|---|---|
| v2 | inga nya fält; restspänningen beräknas med FEM i stället för analytiskt | – |
| v3 | temperaturhistorik (eller sammanfattningar av den, t.ex. tid över vissa temperaturer) | varmbearbetning och dynamisk rekristallisation beror på hur temperaturen varierat, inte bara maxvärdet |
| v4 | **fasandelar** (ferrit, perlit, bainit, martensit, austenit, cementit) | faserna styr hårdhet och senare magnetiska egenskaper |
| v4 | **sammansättning** per punkt (t.ex. kolhalt) och fasernas egna sammansättningar | sätthärdning och avkolning ger kolhaltsgradienter; martensitens hårdhet beror på dess kolhalt |
| v4 | **austenitkornstorlek** | styr härdbarheten |
| v4 | löst respektive utskiljt legeringsinnehåll | utskiljningshärdning; påverkar även resistiviteten |
| v5 | **textur** (fördelning av kornens kristallorienteringar) | anisotropi: olika egenskaper i olika riktningar, t.ex. i elektroplåt |

Rutinen för varje tillägg: lägg till fältet, uppdatera konstruktionsfunktionen
(`MaterialPointState.annealed`), och följ kompilatorns felmeddelanden till alla
ställen som behöver ändras.

### 12.2 När en materialpunkt per element inte räcker

En punkt per element betyder att varje element har *ett* tillstånd. Det fungerar så
länge tillståndet varierar långsamt jämfört med elementstorleken. Det behöver byggas
ut i följande fall:

1. **FEM i v2 (säkert).** I den finita elementmetoden räknar man ut spänningar i
   flera punkter inne i varje element (*Gausspunkter*, typiskt 2×2 för våra
   fyrhörningselement). *Överkurs:* med bara en punkt per element kan elementen
   deformeras i vissa "timglasformer" utan att punkten märker någon töjning, och
   lösningen blir instabil. Tillståndet ska då lagras i varje Gausspunkt, och
   `State` blir `Nx · Ny · 4` långt i stället för `Nx · Ny`.

2. **Brant varierande tillstånd.** Vid bockning varierar töjningen linjärt genom
   tjockleken, från drag på utsidan till tryck på insidan. Med för få element genom
   tjockleken blir variationen grov. Tumregel: minst 8–10 element genom tjockleken
   för bockning. Det löses i första hand med fler element, inte fler punkter.

3. **Lokala operationer (senare versioner).** Svetsning, lokal uppvärmning och
   ythärdning ger zoner som kan vara tunnare än ett element. Då behövs ett finare
   nät lokalt – vilket det strukturerade nätet inte klarar. Det är den troliga
   punkten där vi behöver ett ostrukturerat nät eller lokal förfining.

### 12.3 Tillägg i operationerna

| Version | Tillägg | Varför |
|---|---|---|
| v2 | Valsens radie, friktion | inhomogen deformation: mer skjuvning nära ytan än i mitten |
| v2 | `Upsetting` (stukning), `Drawing` (dragning) för cylinder | cylindergeometrin |
| v3 | temperatur och hastighet i valsning | varmvalsning, töjningshastighetens inverkan |
| v4 | `Austenitizing`, `Quenching` (släckmedium), `Tempering` (anlöpning) | härdning |
| v4+ | lokala operationer: uppvärmning, svetsning, kulpening, bearbetning | zoner med skarpa gränser |

Även `PointLoad` byggs ut: temperaturen blir en kurva över tiden (v3), och
restspänningar från operationen följer med (v2).

### 12.4 Målet: ett riktigt processträd

Målet är ett **träd** av processvägar: en startdetalj, och från varje steg kan
flera alternativa fortsättningar förgrena sig.

```
                         ┌─ Bockning 90° ──── Glödgning 400 °C     (väg A)
  Plåt ── Valsning 30 % ─┤
                         └─ Glödgning 400 °C ── Bockning 90°       (väg B)
```

Det gör det möjligt att:

- **jämföra processvägar sida vid sida** – t.ex. besvara "spelar det någon roll om
  man glödgar före eller efter bockningen?" med en bild i stället för ett påstående,
- **räkna gemensamma steg en gång**: valsningen ovan räknas bara en gång och delas av
  båda vägarna, eftersom tillstånden är oföränderliga och kan delas säkert,
- **utforska** genom att lägga till en ny gren utan att förstöra de befintliga.

En trolig typ:

```fsharp
type ProcessTree =
    | Node of operation: Operation * children: ProcessTree list
```

Den linjära `Process` i v1 är ett specialfall (ett träd utan förgreningar), så
övergången kräver ingen omskrivning av operationer eller materialmodell – bara av
hur stegen körs och visas.
