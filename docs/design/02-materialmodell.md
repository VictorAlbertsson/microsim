# Steg 2: Materialmodellen för kall deformation

> **Status:** godkänt. Besluten finns i [avsnitt 12](#12-beslut), planerade
> utbyggnader i [avsnitt 13](#13-planerade-utbyggnader).

Steg 1 gav oss *typerna* för materialtillståndet. Det här steget handlar om
*fysiken*: hur tillståndet förändras när materialet deformeras, och hur man räknar
ut egenskaper som sträckgräns och hårdhet ur tillståndet.

Dokumentet är längre än det förra, eftersom varje modell har en fysikalisk
bakgrund som är värd att förstå. Avsnitt markerade *överkurs* går att skumma första
gången – det viktiga är då att veta *vad* de gör, inte exakt *hur*.

---

## Innehåll

1. [Vad materialmodellen gör – och inte gör](#1-vad-materialmodellen-gör--och-inte-gör)
2. [Materialet: lågkolhaltigt ferritiskt stål](#2-materialet-lågkolhaltigt-ferritiskt-stål)
3. [Från formändring till töjning](#3-från-formändring-till-töjning)
4. [Hållfasthet: tre bidrag](#4-hållfasthet-tre-bidrag)
5. [Deformationshårdnande: Kocks–Mecking](#5-deformationshårdnande-kocksmecking)
6. [Hårdhet](#6-hårdhet)
7. [Uppdateringen steg för steg](#7-uppdateringen-steg-för-steg)
8. [Typer och moduler](#8-typer-och-moduler)
9. [Tester](#9-tester)
10. [Begränsningar och kalibrering](#10-begränsningar-och-kalibrering)
11. [Reviderad stegplan för v1](#11-reviderad-stegplan-för-v1)
12. [Beslut](#12-beslut)
13. [Planerade utbyggnader](#13-planerade-utbyggnader)

---

## 1. Vad materialmodellen gör – och inte gör

Från steg 1 vet vi att materialmodellen sitter mellan operationen och det nya
tillståndet:

```
                PointLoad                     nytt
  Operation ──────────────► Materialmodell ──────────► tillstånd
                (ΔF, tid, T)       │
                                   └──► egenskaper (sträckgräns, hårdhet)
```

Materialmodellen har alltså två uppgifter:

1. **Utveckla tillståndet.** Givet en belastning: hur mycket plastisk töjning blev
   det, hur många nya dislokationer bildades, hur ändrades kornens form?
2. **Beräkna egenskaper.** Givet ett tillstånd: vilken sträckgräns och hårdhet har
   materialet?

### Avgränsning

Steg 2 omfattar bara **kall deformation**, alltså deformation vid rumstemperatur där
materialet hinner deformeras men inte "läka". Det som händer vid uppvärmning –
återhämtning, rekristallisation och korntillväxt – är en egen, stor modell och får
ett eget steg (se [avsnitt 11](#11-reviderad-stegplan-för-v1)).

Det betyder att efter steg 2 kan vi svara på frågan *"hur hårt blir materialet om
jag valsar det 50 %?"*, men inte *"vad händer om jag sedan glödgar det?"*.

---

## 2. Materialet: lågkolhaltigt ferritiskt stål

### Val av material

Vi bestämde tidigare lågkolhaltigt stål eller rent järn. **Förslaget är ett
lågkolhaltigt stål av djupdragningstyp** (motsvarande t.ex. DC04, kolhalt under
0,08 %), modellerat som **ren ferrit**.

- **Ferrit** (α-järn) är järnets fas vid rumstemperatur. Den har en
  rymdcentrerad kubisk kristallstruktur (BCC, *body-centred cubic*).
- Den lilla kolhalten bildar normalt lite perlit (lameller av ferrit och cementit,
  Fe₃C). Vid så låg kolhalt är perlitandelen liten, och vi **bortser från den** i v1.
  Faser kommer i v4.

**Motivering:** ett riktigt stål som används i verkligheten (karosseriplåt,
djupdragna detaljer) gör att resultaten går att jämföra med datablad och
laborationer. Samtidigt är det, med god approximation, en enda fas.

### Materialdata

| Storhet | Symbol | Värde | Typiskt intervall | Används till |
|---|---|---|---|---|
| Elasticitetsmodul | E | 211 GPa | 200–215 GPa | återfjädring vid bockning (steg 3) |
| Tvärkontraktionstal | ν | 0,29 | 0,28–0,30 | återfjädring, plant töjningstillstånd |
| Skjuvmodul | G = E / (2(1 + ν)) | 81,8 GPa | – | dislokationshärdning |
| Burgersvektorns längd | b | 0,248 nm | – | dislokationshärdning |
| Taylorfaktor | M | 2,75 | 2,7–3,1 | omräkning mellan kristall och polykristall |
| Taylorkonstant | α | 0,3 | 0,2–0,5 | dislokationshärdning |
| Friktionsspänning | σ₀ | 50 MPa | 30–80 MPa | grundhållfasthet |
| Hall–Petch-koefficient | k | 0,6 MPa·√m | 0,5–0,75 MPa·√m | korngränshärdning |
| Dislokationstäthet, glödgat | ρ₀ | 10¹¹ /m² | 10¹⁰–10¹² /m² | utgångstillstånd |
| Lagringskoefficient | k₁ | 1,3·10⁸ /m | – | deformationshårdnande (avsnitt 5) |
| Återhämtningskoefficient | k₂ | 4,4 | – | deformationshårdnande (avsnitt 5) |

Burgersvektorn följer av ferritens gitterparameter a = 0,2866 nm: i BCC är
b = a·√3 / 2. Skjuvmodulen räknas ut ur E och ν i koden i stället för att anges
separat, så att de aldrig kan bli inkonsistenta.

### En ärlig reservation

Värdena är **typiska litteraturvärden**, valda inom de intervall som anges i
standardläroböcker (t.ex. Dieter, *Mechanical Metallurgy*). De är inte uppmätta
på ett specifikt stål. k₁ och k₂ är dessutom *anpassade* så att modellen ger
rimliga resultat (se [avsnitt 5](#5-deformationshårdnande-kocksmecking)).

Modellen ska därför ge **rätt trender och rätt storleksordning** – inte exakta
siffror för en viss leverans av plåt. Hur parametrarna kan kalibreras mot verkliga
mätningar (gärna från dina egna laborationer) beskrivs i
[avsnitt 10](#10-begränsningar-och-kalibrering).

---

## 3. Från formändring till töjning

Operationen beskriver vad som händer med en punkt med ΔF, formändringen under
steget (steg 1, avsnitt 8). Hårdnandet beror däremot på **hur mycket** materialet
deformerats, ett enda tal: den ekvivalenta plastiska töjningen Δε_p. Vi behöver
alltså översätta en tensor till ett tal.

### Idén *(delvis överkurs)*

En formändring kan alltid delas upp i en **rotation** och en **sträckning** längs
två vinkelräta riktningar (*polär uppdelning*). Rotationen deformerar inte
materialet – ett korn som bara vrids blir inte hårdare – så bara sträckningen
räknas.

Sträckningen beskrivs av två **huvudsträckningar** λ₁ och λ₂: hur mycket materialet
förlängs i respektive riktning. I plant töjningstillstånd är λ₃ = 1 (ingen ändring i
bredd). De får man ur egenvärdena till ΔFᵀΔF:

```
C = ΔFᵀ·ΔF                                     (symmetrisk 2×2, rotationen borttagen)
λ₁², λ₂² = (spår(C) ± √(spår(C)² − 4·det C)) / 2
```

Den **logaritmiska töjningen** i varje riktning är eᵢ = ln λᵢ, och den ekvivalenta
töjningen är

```
Δε_p = √( 2/3 · (e₁² + e₂² + e₃²) )
```

Varför logaritmisk töjning? Den är additiv: två valsstick på 30 % ger samma totala
töjning som ett stick på 51 %, precis som formändringen. Den vanliga
"ingenjörstöjningen" Δl/l₀ saknar den egenskapen och blir fel vid stora
deformationer, som vid valsning.

Varför ekvivalent töjning? Den gör olika deformationssätt jämförbara: en dragprovstav
som töjs 10 % och en plåt som valsas med motsvarande Δε_p har (i den här modellen)
hårdnat lika mycket. Faktorn 2/3 är vald så att Δε_p blir lika med töjningen i ett
vanligt dragprov.

### Exempel

| Deformation | ΔF | Δε_p |
|---|---|---|
| Ingen | I | 0 |
| Ren rotation | rotationsmatris | 0 – rotation hårdnar inte |
| Valsning, reduktion r | diag(1/(1−r), 1−r) | (2/√3)·ln(1/(1−r)) |
| Valsning 50 % | diag(2, 0,5) | 0,80 |
| Liten skjuvning γ | [[1, γ], [0, 1]] | ≈ γ/√3 |

### Två antaganden

1. **Rak väg inom ett steg.** Formeln förutsätter att deformationen inom steget sker
   jämnt, i samma riktningar hela tiden. Det stämmer för valsning och bockning.
   Vill man modellera en krokig väg delar man upp den i fler steg.

2. **Elastiska töjningar räknas inte här.** Elastiska töjningar är små (≈ 0,1–0,3 %)
   jämfört med de plastiska vid valsning. Men vid bockning är töjningen nära det
   neutrala lagret liten och delvis elastisk. **Förslaget är att operationen ansvarar
   för att skilja elastiskt från plastiskt**, och att ΔF i `PointLoad` betyder den
   *plastiska* formändringen. Bockningsoperationen (steg 3) behöver ändå räkna
   elastiskt-plastiskt för att få fram återfjädring och restspänningar. Det kräver
   en liten ändring av dokumentationen till `PointLoad` från steg 1.

---

## 4. Hållfasthet: tre bidrag

Sträckgränsen σ_y är den spänning där materialet börjar flyta plastiskt. Plastisk
flytning sker genom att dislokationer rör sig, och allt som hindrar dem gör
materialet starkare. Vi räknar med tre hinder och lägger ihop dem:

```
σ_y = σ₀ + k/√d + M·α·G·b·√ρ
      ──   ─────   ───────────
      │      │          └─ dislokationerna hindrar varandra  (deformationshårdnande)
      │      └──────────── korngränser                       (Hall–Petch)
      └─────────────────── gittret självt och lösta atomer   (friktionsspänning)
```

### σ₀ – friktionsspänningen

Det motstånd en dislokation möter även i en perfekt, oändligt stor kristall:
från själva atomgittret och från lösta främmande atomer (kol, mangan).
Det är en materialkonstant.

### k/√d – Hall–Petch

Korngränser är hinder: kristallorienteringen byter riktning vid gränsen, och
dislokationer kan inte fortsätta rakt igenom. De **köar upp** mot gränsen. Ju större
korn, desto längre kö, och desto lättare blir det för kön att trycka igenom. Därför
är **finkornigt material starkare**, och sambandet med 1/√d är väl belagt
experimentellt.

Exempel: d = 20 µm ger k/√d = 0,6 / √(20·10⁻⁶) ≈ 134 MPa. Halveras kornstorleken
ökar bidraget med √2 ≈ 41 %.

**Vilken kornstorlek?** Vid kallvalsning plattas kornen till. Deras tjocklek minskar,
och då borde korngränsbidraget öka. Förslaget för v1 är ändå att använda
**referenskornstorleken** (kornstorleken före deformation), eftersom
dislokationsbidraget helt dominerar i kraftigt deformerat material. Att i stället
använda kornens minsta dimension, som F redan ger oss, är en möjlig förfining.

### M·α·G·b·√ρ – Taylor-sambandet

Dislokationer har spänningsfält runt sig och hindrar varandra. Med fler dislokationer
blir avståndet mellan dem mindre (det går som 1/√ρ), och motståndet större. Det är
förklaringen till **deformationshårdnande**: deformation skapar dislokationer, och
fler dislokationer gör materialet starkare.

- **G·b** sätter skalan: styvare gitter (större G) och större dislokationer (större
  b) ger mer motstånd.
- **α ≈ 0,3** är en dimensionslös konstant för hur starkt dislokationerna växelverkar.
- **M ≈ 2,75**, Taylorfaktorn *(överkurs)*: dislokationer glider på bestämda
  kristallplan, så det är skjuvspänningen på dem som räknas. I ett material med
  många korn i olika orienteringar räknar M om mellan skjuvspänning på glidplanen
  och dragspänning i provet.

Exempel: glödgat (ρ = 10¹¹ /m²) ger ≈ 5 MPa – försumbart. Kraftigt kallvalsat, nära
mättnad (ρ ≈ 9·10¹⁴ /m², se avsnitt 5), ger ≈ 500 MPa – det dominerande bidraget.

### Varför addera?

Det enklaste antagandet är att bidragen är oberoende och kan läggas ihop linjärt.
Det finns andra varianter i litteraturen (t.ex. att addera kvadrater). Linjär
addition är vanligast i ingenjörsmodeller och ger rimliga resultat för vårt stål.

### Delvis rekristalliserat material

Ett tillstånd med rekristalliserad andel X består av två delar (steg 1, avsnitt 5):
deformerade korn med hög ρ och nya korn med låg ρ. Förslaget är en **blandningsregel**:

```
σ_y = (1 − X)·σ_y(deformerad del) + X·σ_y(rekristalliserad del)
```

där den rekristalliserade delen har ρ = ρ₀ och kornstorleken d_rex. Det blir aktuellt
först med glödgningen, men formeln hör hemma här, i hållfasthetsmodellen.

---

## 5. Deformationshårdnande: Kocks–Mecking

### Frågan

Hur många dislokationer bildas när materialet töjs med Δε_p? Svaret ges av hur
ρ utvecklas med töjningen.

### Modellen *(delvis överkurs)*

Kocks–Mecking-modellen beskriver två processer som pågår samtidigt under
deformation:

```
dρ/dε_p = M · ( k₁·√ρ  −  k₂·ρ )
               ───────    ─────
                 │          └─ dynamisk återhämtning: dislokationer möts och förintar varandra
                 └──────────── lagring: rörliga dislokationer fastnar i skogen av andra
```

- **Lagring (k₁·√ρ).** En rörlig dislokation glider en sträcka innan den fastnar.
  Sträckan är ungefär avståndet mellan dislokationerna, ∝ 1/√ρ. Ju tätare, desto
  oftare fastnar de, och desto fler lagras per töjningsenhet.
- **Dynamisk återhämtning (k₂·ρ).** Dislokationer med motsatt tecken som kommer nära
  varandra kan förintas. Det sker oftare ju fler som finns, alltså ∝ ρ.

I början dominerar lagringen och ρ växer snabbt. Efter hand ökar förintelsen, och till
slut tar de ut varandra: ρ **mättas** vid ρ_sat = (k₁/k₂)².

### En exakt lösning

Ekvationen har en exakt lösning. Med u = √ρ blir den

```
du/dε_p = (M/2)·(k₁ − k₂·u)

u(ε_p) = u_sat + (u₀ − u_sat)·exp(−ε_p / ε_c)      där  u_sat = k₁/k₂,  ε_c = 2 / (M·k₂)
```

Det betyder att vi **inte behöver integrera numeriskt**: för en töjningsökning Δε_p
räknar vi ut det nya ρ direkt, exakt, oavsett hur stort steget är. Det tar bort en hel
klass av numeriska fel.

Sätter man in lösningen i Taylor-sambandet får man flytspänningen som funktion av
töjningen:

```
σ_ρ(ε_p) = σ_sat − (σ_sat − σ_ρ,0)·exp(−ε_p / ε_c)
```

Det är **Voce-lagen**, ett vanligt empiriskt samband för flytkurvor. Det är ett bra
exempel på hur en fysikalisk modell (dislokationer) kan förklara ett empiriskt samband.

### Hur k₁ och k₂ valdes

k₁ och k₂ går inte att mäta direkt, men de hänger ihop med två storheter som syns i en
flytkurva:

| Storhet | Betydelse | Formel | Valt värde |
|---|---|---|---|
| θ₀ | initial hårdnandehastighet, dσ/dε_p i början | M²·α·G·b·k₁ / 2 | 3 000 MPa |
| σ_sat | dislokationsbidragets mättnadsvärde | M·α·G·b·k₁ / k₂ | 500 MPa |

Löser man ut k₁ och k₂ blir de 1,3·10⁸ /m respektive 4,4, och då blir
ε_c ≈ 0,17 och ρ_sat ≈ 9·10¹⁴ /m². Det är rimliga storleksordningar.
Koden kommer att innehålla en funktion som räknar ut k₁ och k₂ ur θ₀ och σ_sat,
så att kalibrering mot en uppmätt flytkurva blir enkel.

### Kontroll mot verkligheten

Med parametrarna ovan och kornstorleken 20 µm ger modellen:

| Tillstånd | Sträckgräns σ_y | Hårdhet HV | Typiskt för lågkolhaltigt stål |
|---|---|---|---|
| Glödgat | ≈ 190 MPa | ≈ 115 | σ_y 140–210 MPa, HV 100–120 |
| Kallvalsat 50 % (ε_p = 0,80) | ≈ 680 MPa | ≈ 210 | σ_y 600–750 MPa, HV 190–230 |

Hårdheten räknas ut enligt [avsnitt 6](#6-hårdhet). "Typiskt"-kolumnen är ungefärliga
värden för den här ståltypen, inte en exakt validering.

### Modellens begränsning: mättnad

Modellen mättas helt. I verkligheten fortsätter stål att hårdna långsamt även vid mycket
stora töjningar (*stadium IV*). För reduktioner upp till ungefär 70–80 % är skillnaden
liten, men vid ännu kraftigare valsning underskattar modellen hårdheten. Det finns
utökningar av Kocks–Mecking för detta, som kan läggas till om det behövs.

---

## 6. Hårdhet

Hårdhet (Vickers, HV) är den egenskap som är enklast att mäta och som ni sannolikt
möter på laboration. Den är därför en bra koppling mellan modellen och verkligheten.

### Tabors samband

Vid ett hårdhetsprov trycks en diamantpyramid in i materialet. Materialet under
intryckningen deformeras plastiskt – och **hårdnar under provet**. Tabor visade att
hårdheten motsvarar ungefär tre gånger flytspänningen vid en *representativ töjning*
på cirka 8 %:

```
H ≈ 3 · σ_flyt(ε_p + 0,08)          (H i MPa)
HV = H / 9,807                       (HV anges i kgf/mm²; 1 kgf/mm² = 9,807 MPa)
```

Det är därför hårdheten inte bara är proportionell mot sträckgränsen:

- **Glödgat material** hårdnar mycket under de extra 8 %, så hårdheten blir
  förhållandevis hög jämfört med sträckgränsen.
- **Kallbearbetat material** är redan nära mättnad och hårdnar knappt alls.

Med Kocks–Mecking-lösningen kan vi räkna ut σ_flyt(ε_p + 0,08) exakt, så modellen får
den här effekten automatiskt.

**Reservation:** faktorn 3 och de 8 % är ungefärliga. Tabors samband är en
tumregel som fungerar bra för metaller, inte en exakt lag.

---

## 7. Uppdateringen steg för steg

Så här uppdaterar materialmodellen tillståndet i en punkt när den får en `PointLoad`:

1. **Töjning.** Räkna ut Δε_p ur ΔF (avsnitt 3).
2. **Plastisk töjning.** ε_p ← ε_p + Δε_p.
3. **Dislokationer.** ρ ← exakta Kocks–Mecking-lösningen från ρ med töjningen Δε_p
   (avsnitt 5).
4. **Kornform.** F ← ΔF · F.
5. **Temperatur.** T_max ← max(T_max, T).
6. **Övrigt oförändrat.** Kornstorlekar, rekristalliserad andel och restspänning
   ändras inte vid kall deformation i v1. Restspänningen sätts av bockningsoperationen
   i steg 3.

### Ett specialfall: deformation av delvis rekristalliserat material

Om materialet deformeras när 0 < X < 1 deformeras *båda* kornpopulationerna, och de
nya kornen börjar samla dislokationer. Att följa två populationer genom deformation
gör modellen betydligt krångligare.

**Beslut för v1:** slå ihop populationerna till en deformerad population innan
deformationen:

- ρ och kornstorlek: volymviktade medelvärden, t.ex. ρ = (1 − X)·ρ + X·ρ₀
- F: volymviktat medelvärde av den deformerade delens F och enhetstensorn (de nya
  kornen är odeformerade), skalat så att det F = 1 (volymen bevaras)
- X sätts till 0

Det är en approximation. Målet är att följa populationerna separat; se
[avsnitt 13.1](#131-separata-kornpopulationer).

---

## 8. Typer och moduler

### Materialdata i `Part`

En detalj är gjord av ett material, så materialdata blir ett fält i `Part`:

```fsharp
type Part = {
    Material: Material          // nytt
    Mesh: Mesh
    State: MaterialPointState[]
}
```

### Materialtypen

```fsharp
type Material = {
    Name: string

    // Elastiska egenskaper
    YoungsModulus: float<Pa>             // sv: elasticitetsmodul, E
    PoissonsRatio: float                 // sv: tvärkontraktionstal, ν

    // Kristall och dislokationer
    BurgersVector: float<m>              // sv: Burgersvektor, b
    TaylorFactor: float                  // sv: Taylorfaktor, M
    TaylorConstant: float                // sv: Taylorkonstant, α

    // Hållfasthet
    FrictionStress: float<Pa>                    // sv: friktionsspänning, σ₀
    HallPetchCoefficient: float<Pa * m^(1/2)>    // sv: Hall–Petch-koefficient, k

    // Deformationshårdnande (Kocks–Mecking)
    StorageCoefficient: float<1/m>       // sv: lagringskoefficient, k₁
    RecoveryCoefficient: float           // sv: återhämtningskoefficient, k₂
    AnnealedDislocationDensity: float<1/m^2>   // sv: dislokationstäthet i glödgat tillstånd, ρ₀
}
```

Måttenheten för k, Pa·√m, går att uttrycka i F# som `Pa * m^(1/2)`. Kompilatorn
kontrollerar då att k/√d verkligen blir en spänning.

### Moduler

| Modul | Innehåll |
|---|---|
| `Material` | typen ovan, `shearModulus`, `taylorPrefactor`, en färdig post `lowCarbonSteel`, samt `hardeningCoefficients` och `withHardeningFromFlowCurve` som räknar ut k₁, k₂ ur θ₀, σ_sat |
| `Strain` | `principalStretches` och `equivalentPlasticStrain`: Δε_p ur ΔF |
| `Hardening` | `evolve` (exakta Kocks–Mecking-lösningen), `saturationDensity`, `characteristicStrain`, `rate` |
| `Strength` | `hallPetch`, `taylor`, `yieldStrength`, `flowStressAfter`, `vickersHardness` |
| `MaterialModel` | `applyLoad` (avsnitt 7) och `mergePopulations` |

Filordningen i Core blir: … `State.fs`, **`Material.fs`**, `Part.fs`, `Operation.fs`,
`Load.fs`, **`Strain.fs`**, **`Hardening.fs`**, **`Strength.fs`**,
**`MaterialModel.fs`**, `Process.fs`.

---

## 9. Tester

Testerna delas i två slag, och skillnaden är viktig:

- **Verifiering:** *räknar koden rätt enligt modellen?* Jämförelse mot exakta,
  analytiska resultat. Ska stämma på många decimaler.
- **Rimlighet:** *ger modellen rimliga resultat?* Jämförelse mot typiska värden för
  stålet. Bara grova intervall – det är inte en validering mot mätningar.

### Verifiering

| Test | Förväntat |
|---|---|
| Δε_p för ingen deformation och för ren rotation | 0 |
| Δε_p för valsning med reduktion r | (2/√3)·ln(1/(1−r)) |
| Δε_p är additiv: två valsstick = ett stick med samma totala reduktion | lika |
| Δε_p för liten skjuvning γ | ≈ γ/√3 |
| Kocks–Mecking: exakta lösningen mot numerisk integration i små steg | lika (inom integrationsfelet) |
| Kocks–Mecking: ett stort steg = många små steg | lika (exakt lösning) |
| Kocks–Mecking: ρ går mot ρ_sat = (k₁/k₂)² | lika |
| Kocks–Mecking: ρ = ρ_sat förblir oförändrat | lika |
| Hall–Petch: d → d/4 fördubblar bidraget | lika |
| k₁, k₂ ur θ₀, σ_sat ger tillbaka θ₀ och σ_sat | lika |
| `applyLoad` med ΔF = I ändrar inget utom T_max | lika |
| Blandningsregeln: X = 0 och X = 1 ger de rena fallen | lika |

### Rimlighet

| Test | Intervall |
|---|---|
| Glödgat stål, d = 20 µm: sträckgräns | 140–220 MPa |
| Glödgat stål: hårdhet | 90–130 HV |
| Kallvalsat 50 %: sträckgräns | 550–800 MPa |
| Kallvalsat 50 %: hårdhet | 170–250 HV |
| Hårdheten ökar monotont med valsreduktionen | – |

---

## 10. Begränsningar och kalibrering

### Begränsningar i v1

| Begränsning | Konsekvens | När den kan hävas |
|---|---|---|
| Mättnad (inget stadium IV) | underskattar hårdheten vid mycket stora reduktioner | vid behov, utökad Kocks–Mecking |
| Ingen töjningshastighets- eller temperaturberoende flytspänning | bara kall, långsam deformation | v3 (varmbearbetning) |
| Hall–Petch med referenskornstorlek | något för låg hållfasthet efter kraftig valsning | förfining med kornens minsta dimension |
| Isotropt hårdnande: hållfastheten är lika i alla riktningar | missar t.ex. Bauschinger-effekten vid bockning fram och tillbaka | överkurs; ev. senare |
| Perlit försummas | något för låg hållfasthet för stål med högre kolhalt | v4 (faser) |

### Kalibrering

När du har tillgång till mätdata – t.ex. en dragprovskurva eller hårdhetsmätningar
efter kallvalsning från en laboration – kan parametrarna anpassas:

1. **Dragprovskurva:** σ₀ och k ger sträckgränsen; θ₀ och σ_sat avläses ur
   flytkurvans början och dess utplaning. `hardeningFromFlowCurve` ger k₁, k₂.
2. **Hårdhet efter olika reduktioner:** jämför direkt med modellens kurva.

Det är ett bra sätt att se hur bra (och dålig) en modell faktiskt är.

---

## 11. Reviderad stegplan för v1

Den ursprungliga planen för v1 var stor. Förslaget är att dela den i mindre steg med
avstämning efter varje:

| Steg | Innehåll | Resultat |
|---|---|---|
| 1 ✅ | skelett och kärntyper | typer, nät, tester |
| **2** | **materialmodell för kall deformation** (det här dokumentet) | hållfasthet och hårdhet ur tillståndet |
| 3 | operationerna valsning och bockning, inkl. återfjädring och restspänningar | en hel process kan köras |
| 4 | glödgning: återhämtning, rekristallisation, korntillväxt | "valsa, sedan glödga" |
| 5 | zoner och kornbild | inspektion av mikrostrukturen |
| 6 | gränssnittet: processträd, stegreglage, färgkartor | v1 klar |

Efter steg 3 finns ett första fungerande flöde från operation till egenskaper, även om
det bara går att se i testerna. Gränssnittet kommer sist, när det finns något
meningsfullt att visa.

---

## 12. Beslut

Alla förslag godkändes.

| # | Beslut | Förkastat alternativ | Uppföljning |
|---|---|---|---|
| 1 | Lågkolhaltigt stål (DC04-typ) modellerat som ren ferrit | rent järn; stål med perlit redan nu | faser i v4 |
| 2 | Hållfasthet = σ₀ + Hall–Petch + Taylor, linjärt adderat | kvadratisk addition | – |
| 3 | Hall–Petch med referenskornstorleken | kornens minsta dimension ur F | [13.2](#132-förfiningar-av-hållfasthetsmodellen) |
| 4 | Kocks–Mecking med exakt lösning; mättnad accepteras | modell med stadium IV redan nu | [13.2](#132-förfiningar-av-hållfasthetsmodellen) |
| 5 | Hårdhet med Tabors samband vid representativ töjning 8 % | hårdhet direkt proportionell mot sträckgränsen | – |
| 6 | ΔF i `PointLoad` betyder *plastisk* formändring; operationen skiljer elastiskt från plastiskt | materialmodellen räknar elastiskt-plastiskt | steg 3 |
| 7 | Materialdata som fält i `Part` | materialet som separat argument | – |
| 8 | Delvis rekristalliserat material slås ihop till en population vid deformation (v1) | följa två populationer | [13.1](#131-separata-kornpopulationer) |
| 9 | Stegplanen i avsnitt 11 | annan uppdelning | – |

---

## 13. Planerade utbyggnader

### 13.1 Separata kornpopulationer

**Mål:** att deformerade och rekristalliserade korn följs som separata populationer
även när materialet deformeras igen, i stället för att slås ihop (beslut 8).

**Varför:** sammanslagningen suddar ut skillnaden mellan populationerna. Den gamla,
hårda delen och den nya, mjuka delen hårdnar olika fort, och efter sammanslagningen
går det inte längre att rita två sorters korn i kornbilden. Följande scenario visar
problemet: glödga tills hälften rekristalliserat (X = 0,5), valsa lätt, glödga igen.
I verkligheten rekristalliserar den redan deformerade delen snabbare än de nya
kornen, men efter sammanslagningen finns den skillnaden inte kvar i modellen.

**Trolig utformning:**

```fsharp
/// En kornpopulation: korn med gemensam historik.
type GrainPopulation = {
    VolumeFraction: float                 // andel av volymen
    GrainSize: float<m>                   // kornstorlek före deformation
    DislocationDensity: float<1/m^2>
    DeformationGradient: Tensor2
}

type MaterialPointState = {
    Populations: GrainPopulation list     // ersätter de fyra kornfälten
    ...
}
```

- **Deformation:** varje population hårdnar med sin egen ρ enligt Kocks–Mecking.
  Ett enkelt antagande är att alla populationer får samma töjning (Taylor-antagandet,
  samma som bakom Taylorfaktorn).
- **Rekristallisation:** en ny population bildas och växer på bekostnad av de
  deformerade.
- **Hållfasthet:** blandningsregeln från avsnitt 4 generaliseras till en summa över
  populationerna.
- **Antal populationer:** varje cykel av deformation och glödgning kan skapa en ny,
  så populationer med försumbar andel (t.ex. < 1 %) slås ihop med närmaste
  liknande population för att listan inte ska växa obegränsat.

**När:** naturligast i samband med steg 4 (glödgning), där rekristallisationen ändå
modelleras, eller direkt efter, när kombinationer av valsning och glödgning kan
provas på riktigt.

### 13.2 Förfiningar av hållfasthetsmodellen

| Förfining | Vad den ger | Kräver |
|---|---|---|
| Hall–Petch med kornens minsta dimension (ur F:s huvudsträckningar) | högre hållfasthet efter kraftig valsning, i bättre överensstämmelse med mätningar | ingen ny tillståndsvariabel |
| Stadium IV-hårdnande | fortsatt hårdnande vid mycket stora töjningar | en term till i Kocks–Mecking |
| Kinematiskt hårdnande | Bauschinger-effekten vid bockning fram och tillbaka | en ny tillståndsvariabel (back stress) |
| Hastighets- och temperaturberoende flytspänning | varmbearbetning | v3 |
