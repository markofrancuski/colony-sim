# Roadmap

Glavni plan projekta. Opšti pregled i pravila rada su u [CLAUDE.md](../CLAUDE.md).

**Status:** ✅ gotovo · 🔄 u toku · ⬜ nije počelo

**Princip:** teren se ne „završava skroz“ pre gameplay-a. Prvo pravimo **temelj** koji trebaju AI, pathfinding i gradnja. Zatim pravimo prvu verziju igre koja „živi“ (kolonista hoda i gradi). Tek onda se vraćamo na vizuelno doterivanje i biome, kad znamo šta nam od terena stvarno treba.

Svaki korak je zamišljen tako da se može započeti kao **posebna konverzacija sa agentom**: pročitaj ovaj fajl i `CLAUDE.md`, pa radi na jednom koraku.

---

## Faza 0: Grid i osnovni teren ✅

- ✅ `Grid` sa ćelijama, `CellSize` i konverzijom ćelija ↔ world (`CellToWorldPosition`, `TryWorldPositionToCell`).
- ✅ Hover raycast na layer **Ground** i gizmosi (centri ćelija, temena).
- ✅ Visine po uglovima: `CornerHeights[Size.x + 1, Size.y + 1]`.
- ✅ Generisanje visina pomoću `Mathf.PerlinNoise` + seed (`System.Random` iz hash-a seed-a daje `offsetX` i `offsetZ`, dodate posle `noiseScale`).
- ✅ Mesh terena: 2 trougla po ćeliji sa deljenim temenima i `MeshCollider` za raycast.
- ✅ Centar ćelije na prosečnoj visini 4 ugla (`GetCellAverageCornerHeight`).

Sitnice koje su ostale: pravopis `currentlyHovored`, nema `IndexFormat.UInt32` ni UV-a na mesh-u, `GridSystem` ima kratka imena `vert`/`tris` u `GenerateMesh`.

---

## Faza 1: Temelj terena za gameplay ✅

### 1.1 Klasifikacija tipa terena ✅
**Cilj:** svaka ćelija dobija `CellType` prema pravilima.

**Urađeno** (commit `1cff7c8`):
- ✅ `CellType` proširen: `NONE = 0` (neklasifikovano, gizmo magenta), `WATER`, `SAND`, `CLIFF`, `MOUNTAIN`, `GRAVEL`, `CLAY`, `GRASS`, `DIRT`, sa eksplicitnim vrednostima.
- ✅ Teren ide ispod 0: `Mathf.Lerp(minTerrainHeight, maxTerrainHeight, noiseValue)`. `Grid.WaterLevel = 0` je `const` (pravilo sveta).
- ✅ `GetCellSlope(x, z)` = najviši − najniži ugao, bez alokacije (ugnežđeni `Mathf.Min`/`Mathf.Max` sa 2 argumenta).
- ✅ `TerrainClassificationSettings` (`[Serializable]` klasa, polja `MountainHeight`, `CliffSlope`) živi u `GridSystem` i prosleđuje se `Initialize(settings)` → `ClassifyCell(x, z, settings)`.
- ✅ `ClassifyCell` koristi **prosečnu** visinu ćelije. Pravila sada: voda → pesak → litica → planina → trava.
- ✅ Gizmo sfere obojene po tipu (`CellTypeColors.GetColor`), hover je žičana sfera u boji tipa + labela sa `Type`.

**Ostalo:**
- ✅ `SAND`: polje `BeachHeight` (podrazumevano `0.3`) u `TerrainClassificationSettings`, uslov `cellAverageHeight < WaterLevel + settings.BeachHeight`, odmah posle vode, a pre litice. Strma obala je pesak.
- ✅ Sitnica: `[Min(0)]` na `BeachHeight` i `CliffSlope` (negativna vrednost tiho gasi pravilo).
- ✅ Patch noise za `GRAVEL`/`CLAY`/`DIRT`: `TerrainPatchSettings` (`NoiseScale`, `Threshold`) po tipu u `TerrainClassificationSettings`. Offseti se u konstruktoru `Grid`-a izvlače iz posebnog `System.Random` (`seed.GetHashCode() ^ PatchSeedSalt`), pa ne zavise od `OctaveCount`. `Grid.IsInPatch` uzorkuje Perlin u centru ćelije.
- ✅ Provera na više seedova, na obojenom terenu. Preset je podešen: `NoiseScale = 0.04`, `MinTerrainHeight = -3` (manje i veće vodene površine), `BeachHeight = 0.66`, ređe fleke šljunka i gline (limitirani resursi). Doteruje se po potrebi posle 2.2.
- ✅ Sitnica: `TryWorldPositionToCell` koristi `IsCellInside` umesto ponovljenog uslova.

**Konačni redosled pravila** (prvo ispunjeno odlučuje): voda → pesak → litica → planina → šljunak/glina (noise) → trava/zemlja.

**Gotovo kad:** gizmo sfere su obojene po tipu, `Type` se vidi na hover labeli, a pravila izgledaju prirodno na više seedova.

### 1.2 Upitni API za gameplay ✅
**Cilj:** ostali sistemi nikad ne čitaju nizove direktno.
- ✅ `IsWalkable(x, z)`: neprohodni su van mape, `WATER`, `CLIFF`, `NONE` i zauzeta ćelija. Planina je prohodna, samo skuplja.
- ✅ `GetMovementCost(x, z, settings)`: osnovna cena tipa + nagib × `SlopeCostMultiplier`, a `Infinity` za neprohodno.
- ✅ `CanBuild(x, z, settings)`: prohodna ćelija i nagib manji od `MaxBuildSlope`.

**Urađeno:** `TerrainRulesSettings` (`MaxBuildSlope`, `SlopeCostMultiplier`) je polje na `GridSystem`, a ne deo preseta, jer to nisu pravila generisanja. Osnovne cene po tipu su u privatnom `Grid.GetBaseMovementCost`. Hover labela ispisuje `Walkable`, `Cost` i `CanBuild`.

**Gotovo kad:** hover labela prikazuje sva tri odgovora za ćeliju pod mišem. ✅

### 1.3 Boja terena po tipu (vertex color) ✅
**Cilj:** teren se vizuelno razlikuje po tipu, bez gizmosa. Radi se **pre** završetka 1.1, jer se granice klasifikacije lakše podešavaju na obojenom terenu.

**Izabrana opcija A: meki prelazi na deljenim temenima.** Opcija B (svaka ćelija ima svoja 4 temena, oštre ivice) je odložena: traži 4× više temena, `IndexFormat.UInt32` od 128×128 i ručne normale zbog šavova u osvetljenju.

Koraci:
1. Boje se računaju u `GridSystem` (prikaz), ne u `Grid`. Izvor je `CellTypeColors.GetColor(type)`.
2. `private Color[] _vertexColors`: iste dužine i istog redosleda kao `_vertices` (indeks `z * (Size.x + 1) + x`).
3. Boja ugla `(x, z)` je prosek ćelija `(x-1, z-1)`, `(x, z-1)`, `(x-1, z)` i `(x, z)` koje su **unutar mape**. Deli se sa stvarnim brojem suseda, ne sa 4. Predlog: metoda `GetCornerColor(cornerX, cornerZ)`.
4. `UpdateMesh`: `_mesh.colors = _vertexColors` posle `_mesh.vertices`. Boje se računaju posle `Grid.Initialize(...)`.
5. **Shader Graph** (URP Lit ne čita vertex color): Lit Shader Graph, čvor `Vertex Color` → `Base Color`, Save Asset, materijal na `MeshRenderer`.
6. **Zamka:** projekat je u Linear color space-u, a vertex boje se ne konvertuju, pa teren izgleda isprano. Rešenje: čvor `Colorspace Conversion` (RGB → Linear) između.

- ✅ Plane vode na `y = 0` (`Assets/Materials/WaterMaterial.mat`).

**Urađeno:** `GridSystem.GetVertexColor(cornerX, cornerZ)` uzima prosek ćelija koje dele ugao, a granice proverava preko `Grid.IsCellInside`. `_vertexColors` se puni u istoj petlji kao `_vertices`. Shader `Assets/Shaders/TerrainVertexColor.shadergraph` (Vertex Color → Base Color) koristi `TerrainMaterial`. Čvor `Colorspace Conversion` nije dodat; dodaje se ako boje izgledaju isprano u odnosu na gizmose.

**Usput naučeno:** granica u uslovu je uvek broj **ćelija** (`< Size`), a ne broj temena. Sva 4 suseda proveravaju se istom metodom, da greška ne može biti u samo jednoj grani. `try/catch` se ne koristi umesto provere granica.

**Gotovo kad:** voda, pesak, trava i stena se jasno vide na terenu.

### 1.4 Oblik terena za gameplay ✅
**Cilj:** mapa ima velike celine (ravnice za gradnju, jezera, brda), a ne sitne nasumične talase. Radi se **pre** 1.2 i pre provere na više seedova, jer granice klasifikacije (`BeachHeight`, `CliffSlope`, `MountainHeight`) zavise od oblika terena.

**Zašto sada izgleda nasumično:** jedan sloj Perlina (jedna oktava), linearni `Lerp` (svaka visina je podjednako česta) i, ranije, velika frekvencija (`NoiseScale = 0.3`, brdo na ~3 ćelije).

Koraci (od najjednostavnijeg):
1. ✅ Manji `NoiseScale` (scena sada koristi `0.084` na gridu 100×100). Samo podešavanje.
2. ✅ **Kriva visine:** `AnimationCurve HeightCurve`, `heightCurve.Evaluate(noiseValue)` pre `Lerp`-a. Spljošten srednji deo krive pravi ravnice, a donji deo određuje količinu vode. Scena: plato `(0.3 → 0.7)` na `0.4`, uz `Min = -2` i `Max = 5` (ravnica na visini `0.8`).
   - ✅ `TerrainGenerationSettings` (`[Serializable]`: `NoiseScale`, `MinTerrainHeight`, `MaxTerrainHeight`, `HeightCurve`). `GenerateHeights(settings)` ima jedan argument. Obe settings klase su u `Assets/Scripts/Grid System/Settings/`.
   - ✅ `[Min(0)]` na `BeachHeight` i `CliffSlope`.
3. ✅ **Oktave (fBm):** petlja sabira više Perlina, svaki sa većom frekvencijom (`lacunarity`) i manjom jačinom (`persistence`), pa normalizuje rezultat nazad na 0..1. Daje krupan oblik i sitne detalje u isto vreme.
   - ✅ `TerrainGenerationSettings`: `OctaveCount` (`[Min(1)]`, podrazumevano `1`), `Lacunarity` (`[Min(1)]`, `2`), `Persistence` (`[Range(0, 1)]`, `0.5`).
   - ✅ `GenerateHeights`: niz `octaveOffsets` (`Vector2[]`) se puni iz `seededRandom` pre petlji. Sloj 0 dobija prva dva broja, pa `OctaveCount = 1` daje isti svet kao pre oktava. `maxPossibleNoiseSum` (zbir amplituda) se računa jednom, pre petlji. Za svaki ugao: reset `frequency`/`amplitude`/`noiseSum`, petlja po slojevima, pa `Clamp01(noiseSum / maxPossibleNoiseSum)` → kriva → `Lerp`.
   - ✅ Sitnica: `octaveOffsets` se puni jednom petljom od `0` (commit `941e67d`).
   - **Usput naučeno:** reset po uglu ide unutar petlje po `x`. Test „1 sloj = stari teren“ ne hvata bag kad svi slojevi koriste isti offset, pa se mora proveriti čitanjem koda. Ne prepisuj promenljivu jasnog značenja (`offsetX`) drugom vrednošću.
4. ✅ Ponovo podesiti granice klasifikacije na novom terenu. Radi se **posle** koraka 5. Parametri su prihvaćeni kao dovoljno dobri za sada i doteruju se po potrebi (posebno posle 1.2 i 2.2, kad se vidi šta gameplay traži).
   - ✅ Alat: `GridSystem.RegenerateOnInspectorChange`. U Play modu `OnValidate` samo postavlja `_isRegenerationRequested`, a `Update` zove `RegenerateTerrain()` (novi `Grid` → visine → klasifikacija → mesh). Izmene u Play modu se gube na Stop: kopiraj ih preko ⋮ → Copy Component, pa posle Stop → Paste Component Values.
5. ✅ **Preset sveta (`ScriptableObject`):** `WorldGenerationPreset : ScriptableObject` sa dva polja, `TerrainGenerationSettings` i `TerrainClassificationSettings`. `GridSystem` dobija jedno polje `[SerializeField] WorldGenerationPreset _preset` umesto dva i prosleđuje njegove delove `Grid`-u. `Grid` i dalje prima obične `[Serializable]` klase i ne zna za SO. Seed **nije** deo preseta. Negativne vrednosti se ovde zaustavljaju u `OnValidate` (`Mathf.Max(0f, ...)`). Kasnije igrač bira preset („Jezera“, „Planinski“, „Ravnica“) kao scenario.
   - **Urađeno:** `Settings/WorldGenerationPreset.cs` (polja `Terrain` i `TerrainClassification`, `event Changed` koji se poziva iz `OnValidate`), asset `Assets/Settings/World Presets/DefaultWorldPreset.asset`, polje `GridSystem._worldPreset`. `GridSystem` se pretplaćuje preko `SubscribeToPreset()` i pamti `_subscribedPreset`, pa radi i zamena preseta u Play modu. Prazan preset daje `Debug.LogError`.
   - **Potvrđeno** u Play modu (izmena asseta regeneriše teren, zamena preseta, polje na None).

Pazi:
- Podešavanja (`AnimationCurve`, broj oktava, `lacunarity`, `persistence`) ne žive u `Grid` (pravilo 5). Nova polja za oktave idu u `TerrainGenerationSettings`.
- `Grid` (i bilo koji runtime kod) **nikad ne piše** u settings objekte. Kad postanu deo SO asseta, izmena bi promenila asset na disku za sve.
- `AnimationCurve.Evaluate` nije thread-safe. To nije problem dok se generiše na glavnoj niti.
- Svaka oktava treba sopstveni offset iz `seededRandom`, izvučen **posle** postojećih `offsetX`/`offsetZ`, da isti seed i dalje daje isti svet.

FastNoiseLite, više noise mapa (kontinentalnost, vlažnost) i biomi ostaju u Fazi 4.

**Gotovo kad:** na više seedova postoje ravna područja dovoljno velika za gradnju, jezera različitih veličina i brda, a `CanBuild` (1.2) ima gde da vrati tačno.

---

## Faza 2: Prvi gameplay (vertical slice) 🔄

### 2.1 Postavljanje objekata ✅
- Klik na ćeliju postavlja placeholder zgradu (kocku) na `CellToWorldPosition` i označava `IsOccupied`.
- Gradnja je dozvoljena samo ako je `CanBuild` tačno.
- Kasnije: zgrade preko više ćelija i ravnanje terena ispod zgrade.

**Urađeno:** `BuildingPlacer` (uključuje se poljem `IsBuildingActive`) čita `GridGenerator.IsCellHit` i `HitCellPosition` i zove `Grid.TryOccupyCell`, koji proverava `CanBuild` i postavlja `IsOccupied`. `GridSystem` komponenta je preimenovana u `GridGenerator` i registruje se u `ServiceLocator` preko `Bootstrapper`-a. Potvrđeno u Play modu.

**Sitnice koje su ostale:** polje `BuildingPrefab` se još ne koristi (`Place` pravi `CreatePrimitive` kocku), kocka je do pola u terenu, regeneracija terena ne briše postavljene kocke, a `Plane` vode u sceni ima skalu `1` (za mrežu 128×128 treba `12.8`).

### 2.2 Pathfinding (A*) 🔄
- A* po gridu ćelija. Koristi **samo** `IsWalkable` i `GetMovementCost`.
- **8 suseda.** Dijagonalni korak košta × 1.414, heuristika je octile, a dijagonala je dozvoljena samo ako su obe bočne ćelije prohodne.
- Redosled: BFS sa 4 suseda + gizmo putanja → cene (`g`) → heuristika (`h`) → 8 suseda i uglovi → binarni heap po potrebi.
- Debug: crtanje putanje gizmosima.
- Pre A* rešiti: zauzetost nije isto što i neprohodnost. Zidovi blokiraju, a vrata i unutrašnjost zgrade su prohodni (vidi 2.5).


**Urađeno:**
- BFS sa 4 suseda u `PathFinder` (`GridSystem.Pathfinding`), koji drži `GridGenerator.PathFinding` i pravi ga ponovo posle regeneracije. `CameFrom` rečnik, rani izlaz na cilju, rekonstrukcija putanje (`ReversePath`), pomeraji suseda u `NeighbourOffsets`. `PathPlacerDebug` na klik postavlja cilj i crta posećene ćelije i putanju.
- **Cene (Dijkstra):** `GetPath(start, goal, terrainRules)` vodi `costSoFar` (ukupna cena do ćelije) i `frontier` (`List`), a `FindCheapest` uvek vadi ćeliju sa najmanjim `costSoFar`. Cena suseda = `costSoFar[current] + GetMovementCost(susedi)`. Ćelija se prepisuje i ponovo dodaje u `frontier` ako je novi put jeftiniji. Prekid je kad cilj izađe iz `frontier`-a. `GetNeighbours` više ne filtrira posećene ćelije.
- `IPathFinder` je obrisan (vidi odluke): `PathFinder` je obična klasa.

- **Heuristika (A\*):** `FindCheapest` bira ćeliju sa najmanjim `g + h`, gde je `h` Manhattan razdaljina (`GetManhattanDistance`, za 4 suseda), a `costSoFar` ostaje čist `g`. Potvrđeno u Play modu: obrađuje se znatno manje ćelija nego sa Dijkstrom.

- **8 suseda:** dijagonale u `NeighbourOffsets`, dijagonalni korak × 1.414 (`DiagonalCostMultiplier`), `GetOctileDistance` kao heuristika. `GetNeighbours` pušta dijagonalu samo ako su obe bočne ćelije prohodne.

**Ostalo (po potrebi):** binarni heap umesto `List` + linearne potrage. Sitnice: `GetNeighbours` i `costSoFar`/`frontier` se alociraju po pretrazi.

### 2.3 Kolonista ⬜
- Jedan agent koji na klik ide do ćelije po A* putanji i prati visinu terena.
- Ovo je prva verzija igre koja „živi“.

### 2.4 Menjanje terena + događaj promene ⬜
- Četka: `RaiseCornersInRadius(center, radius, amount)` sa opadanjem prema ivici (`1 - distance / radius`). Levi klik podiže, desni spušta.
- Ravnanje: sva 4 ugla ćelije postavljaju se na prosek.
- Posle izmene: ponovo se klasifikuju pogođene ćelije, ponovo se gradi mesh i ide događaj `OnCellsChanged`.
- Pathfinding sluša `OnCellsChanged` (npr. iskopan kanal postaje voda, pa se putanja menja).

### 2.5 Zgrade proizvoljne veličine ⬜
Inspirisano igrom Clockwork Empires (temelj, pa moduli, pa gradnja).
- Igrač bira **tip zgrade** (npr. baraka) i prevlači **pravougaonik** (npr. 5×9). Tip propisuje minimalnu veličinu i obavezne module (vrata, kreveti).
- **Zidovi i vrata zauzimaju cele ćelije po obodu**, pa 5×9 ima unutrašnjost 3×7.
- `CanBuild` se proverava za ceo pravougaonik, a zauzima se sve ili ništa.
- Gotovi prefabi su samo za male objekte (mašine, bunar, nameštaj).
- L-oblici (spoj više pravougaonika) su za kasnije.
- Teren pod celom zgradom treba poravnati (2.4).

---

## Faza 3: AI i ekonomija ⬜ (okvirno, razrađuje se posle Faze 2)

- Poslovi (job sistem): seča, kopanje, gradnja, nošenje.
- Resursi na mapi (drveće, kamen, ruda), koji blokiraju kretanje i mogu se sakupiti.
- Potrebe kolonista (glad, san) i jednostavno donošenje odluka (utility AI).
- Skladišta i inventar.

---

## Faza 4: Svet i vizuelno doterivanje ⬜ (kasnije)

- **Biomi:** dodatne noise mape za temperaturu i vlažnost, sa sopstvenim offsetima i manjim `noiseScale`. Whittaker tabela (temperatura × vlažnost), a visina ima prednost (voda, obala, planine). Visina hladi, a blizina vode vlaži.
- Prelazak na **FastNoiseLite** (pravi seed, oktave/fBm, ridged noise).
- **Chunkovi** (npr. 32×32) za velike mape. Ponovo se grade samo pogođeni chunkovi.
- Teksture i texture splatting umesto čistih boja. Okretanje dijagonale ćelije gde pravi ružan greben.
- Biranje preseta sveta (`WorldGenerationPreset`, napravljen u 1.4.5) u meniju pre igre, i dodatni preseti po biomima.
- Stabilan seed za save/load: `int Seed` umesto `string.GetHashCode()`.

---

## Pravac teme (nije finalno) 💡

Radni pravac, **nije doneta odluka**: slobodno se menja ili odbacuje. Ne menja redosled faza i ne programira se pre nego što kolonista hoda (2.3) i teren može da se menja (2.4).

**Ideja:** kolonijski survival u post-apokaliptičnom svetu. Glavna pretnja su **hipnotisani ljudi** (ne klasični zombiji), po uzoru na ulogu koju su u Clockwork Empires imali fish people, ali sa originalnim sadržajem.

- **Izvor:** npr. čudan radio signal koji ljude postepeno preuzima.
- **Kolonisti mogu da se preokrenu:** duga izloženost, umor ili usamljenost vode u čudno ponašanje (mentalno stanje, sanity).
- **Izbor igrača:** bivše ljude ubiti, zarobiti ili izlečiti.
- **Veza sa terenom:** brda zaklanjaju signal, pa su kotline bezbednije, a visoravni rizičnije.

**Šta bi to tražilo od koda:**
- Zidovi i vrata kao odbrana (2.5, već planirano).
- Mentalno stanje uz ostale potrebe (Faza 3, utility AI).
- Ruševine i otpad za sakupljanje (scavenging, Faza 3, resursi na mapi).
- Borba i zdravlje (novo).
- Napadi i događaji (event director, novo).
- Kretanje mnogo neprijatelja odjednom, verovatno polje toka (flow field, novo).

**Pazi već u 2.3:** kretanje po putanji ne vezivati samo za kolonistu, da ga kasnije koristi i neprijatelj.

---

## Resursi za učenje

Tutorijali i članci koje vredi pročitati pre ili tokom koraka. Agent dodaje nove kad ih preporuči.

### Noise i generisanje terena (Faza 0, 1.1, Faza 4)
- **Red Blob Games: Making maps with noise functions** (redblobgames.com/maps/terrain-from-noise/). Oktave, redistribucija visine, ostrva i **biomi iz visine × vlažnosti** sa interaktivnim primerima. Najbolji početak za biome.
- **Sebastian Lague: Procedural Landmass Generation** (YouTube serija, Unity). Oktave/lacunarity/persistence, tipovi terena po visini, falloff mapa, chunkovi i LOD. Blizu onoga što radimo, samo u Unity-ju.
- **FastNoiseLite** (github.com/Auburn/FastNoiseLite). Biblioteka za prelazak sa `Mathf.PerlinNoise`: pravi seed, fBm, ridged, domain warp. README pokazuje sve tipove šuma.

### Oblik terena (1.4)
- **Sebastian Lague: Procedural Landmass Generation**, epizode o oktavama (`lacunarity`, `persistence`) i o `AnimationCurve` za visinu (ravnice i voda). Direktno za korake 2 i 3 iz 1.4.
- **Red Blob Games: Making maps with noise functions**, delovi „Octaves“ i „Redistribution“. Interaktivno pokazuje kako kriva menja raspodelu visina.
- **The Book of Shaders, poglavlje 13: Fractal Brownian Motion** (thebookofshaders.com/13/). Kratko objašnjenje oktava, `lacunarity` i `gain` (= `persistence`) sa primerom koji se menja uživo. Kod je GLSL, ali je petlja ista kao naša. Za korak 3 iz 1.4.
- **Catlike Coding: Noise** (catlikecoding.com/unity/tutorials/noise/), deo o fraktalnom šumu. Unity/C# tutorijal koji gradi fBm korak po korak i objašnjava normalizaciju zbira amplituda. Za korak 3 iz 1.4.
- **Inigo Quilez: fBm** (iquilezles.org/articles/fbm/). Napredno: zašto `persistence = 0.5` daje prirodan teren i šta menja drugačija vrednost. Za posle osnovne implementacije.

### Pathfinding (2.2)
- **Red Blob Games: Introduction to A\*** (redblobgames.com/pathfinding/a-star/introduction.html). BFS → Dijkstra → A* sa interaktivnim primerima. Pročitati pre pisanja koda.
- **Red Blob Games: Implementation of A\*** (redblobgames.com/pathfinding/a-star/implementation.html). Strukture podataka i rekonstrukcija putanje, sa C# primerom.
- **Amit's A\* Pages: Heuristics** (theory.stanford.edu/~amitp/GameProgramming/Heuristics.html). Manhattan i octile heuristika, za 4 i 8 suseda.

### Biomi (Faza 4)
- **Pretraga: „Whittaker diagram procedural generation“.** Članci i videi o tome kako se tabela temperatura × padavine koristi u proceduralnom generisanju: dve noise mape daju koordinate, a tabela vraća biom. To je osnova našeg plana za Fazu 4. Pozadina: Wikipedia, „Biome“ (Whittaker dijagram).
- **Pretraga: „Minecraft biome generation explained“.** Kako Minecraft bira biom iz više noise mapa (temperatura, vlažnost, „continentalness“, erozija) i spline krivih. Dobar primer za više nezavisnih noise slojeva sa sopstvenim offsetima. Preporuka: Henrik Kniberg, *Minecraft terrain generation in a nutshell* (YouTube).
- **Red Blob Games: Polygonal Map Generation for Games** (www-cs-students.stanford.edu/~amitp/game-programming/polygon-map-generation/). Kako se vlažnost širi od reka i jezera, a temperatura pada sa visinom. Koristi poligone, ali su pravila za biome ista i za grid.
- **Catlike Coding: Hex Map** (catlikecoding.com/unity/tutorials/hex-map/). Unity serija: klimatska simulacija, reke i biomi na gridu. Delovi o klimi i biomima su na kraju serije.

### Prikaz terena (1.3)
- **Unity docs: Shader Graph, čvor Vertex Color i Colorspace Conversion.** Za korak 5 i 6 iz 1.3.

---

## Odluke koje su donete

| Odluka | Razlog |
|---|---|
| Heightmap po uglovima, ne voxeli | Clockwork Empires stil ne zahteva tunele i pećine, a heightmap je mnogo jednostavniji. |
| 2 trougla po ćeliji, deljena temena | Nema rupa između ćelija, a izmena visine pravi rampe. |
| `CellSize` (ne `CellWidth`) | Ćelija je kvadrat, a „height“ je rezervisano za visinu terena. |
| `System.Random`, ne `UnityEngine.Random` | Generator mora zavisiti samo od seed-a, a ne od globalnog stanja. |
| Offset posle `noiseScale` | Promena `NoiseScale` zumira isti svet umesto da prikaže drugi. |
| Temelj pre lepote | Pathfinding, AI i gradnja diktiraju šta teren mora da zna. |
| `CellType` se **čuva** u `GridCell.Type`, ne računa on-demand | A* ga čita hiljadama puta, a kasnije će tip menjati igrač (njive, putevi) bez promene visine. `ClassifyCell` se poziva samo pri generisanju i posle izmene terena (samo ga `Grid` zove). |
| `NONE = 0` u enum-u | Podrazumevana vrednost enum-a je uvek broj 0. Neklasifikovana ćelija ne sme tiho postati voda. |
| Eksplicitne vrednosti u enum-u, novi tipovi **na kraj** | Brojevi su „ugovor“ za save/serijalizaciju. Ubacivanje u sredinu kvari stare podatke. |
| `CLIFF` = strmo (nagib), `MOUNTAIN` = visoko (prosek) | Nezavisne osobine i različit gameplay: litica blokira kretanje, a planina ga samo usporava. Litica ima prednost. |
| Pesak pre litice (voda → pesak → litica) | Svaka obala dobija prohodnu traku peska, pa litica nikad ne dodiruje vodu. Probano na obojenom terenu. Alternativa (litica pre peska, neprohodne strme obale) je samo zamena dva `if` bloka ako zatreba. |
| Oblik terena (1.4) pre 1.2 i Faze 2 | Gradnja traži ravna područja, a granice klasifikacije zavise od oblika terena. FastNoiseLite i biomi ostaju u Fazi 4. |
| `WaterLevel` je `const` u `Grid`, a granice su u `TerrainClassificationSettings` | Nivo vode je pravilo sveta. Granice su podešavanja (pravilo 5) i moraju se videti u Inspectoru. |
| Boje tipova u `CellTypeColors`, van `Grid` | Boja je prikaz (pravilo 1). Dele je gizmosi i vertex color. |
| Bez alokacija u metodama koje zove pathfinding | `GetCellSlope` i slične metode idu u `GetMovementCost`, pa svaki `new[]` ili `params` pravi GC zastoje. |
| `CellType` ≠ biom | Istraživanje Clockwork Empires: biomi (visina × vlažnost × temperatura) određuju izgled i objekte. Naš `CellType` je gameplay podatak, a biomi su sloj iznad njega (Faza 4). |
| `Grid.IsCellInside(x, z)` je jedino mesto za granice mape | Koriste ga vertex color, kasnije pathfinding i `TryWorldPositionToCell`. Granica definisana na jednom mestu se ne može pogrešiti u jednoj kopiji. |
| Vertex color: meki prelazi (opcija A) | Najmanje posla i nema promene strukture mesha. Oštre ivice po ćeliji (B) su odložene. |
| `TerrainGenerationSettings` odvojen od `TerrainClassificationSettings` | Generisanje se dešava jednom, a klasifikacija i posle svake izmene terena (2.4). Kriva ne sme da pregazi ono što je igrač iskopao. |
| Jedan `WorldGenerationPreset` SO sa obe settings klase (1.4.5, posle oktava) | Granice klasifikacije zavise od oblika terena, pa scenario mora nositi oba zajedno, da se ne upare pogrešno. Seed je odvojen: preset je „kakav svet“, a seed „koji primerak“. `Grid` ne zna za SO (pravilo 1). Radi se posle oktava, da se struktura polja prvo smiri. |
| Preset (1.4.5) pre podešavanja granica (1.4.4) | Izmene na SO assetu ostaju posle Stop-a, pa se podešava u Play modu bez kopiranja komponente. |
| Negativne vrednosti se seku u `OnValidate`, ne u `Grid` | `[Min]` važi samo u Inspectoru. `Grid` ne sme da piše u settings, a provera u `ClassifyCell` bi se ponavljala za svaku ćeliju. |
| fBm se normalizuje zbirom amplituda (`maxPossibleNoiseSum`), ne min/max cele mape | Visina ugla zavisi samo od ugla, seed-a i podešavanja, a ne od veličine mape. Isti seed daje isti svet i za chunkove (Faza 4) i posle izmene dela terena. |
| Offset po oktavi iz `seededRandom`, sloj 0 prvi | Slojevi su nezavisni (grebeni se ne poklapaju), a `OctaveCount = 1` daje isti svet kao pre oktava. |
| Regeneracija iz Inspectora: `OnValidate` postavlja flag, `Update` regeneriše | Unity ne dozvoljava izmenu mesha i `MeshCollider`-a unutar `OnValidate` (zove se i pri serijalizaciji). Regeneriše se ceo `Grid`, ne samo visine, jer klasifikacija i boje zavise od visina. |
| Blok namespace, bez `csc.rsp` | File-scoped namespace traži C# 10, a Unity podrazumevano koristi C# 9. |
| Planina je prohodna (samo skuplja), litica nije | Litica je prepreka, a planina samo usporava, kako piše u odluci o `CLIFF` i `MOUNTAIN`. Zato `IsWalkable` ne blokira `MOUNTAIN`. |
| `TerrainRulesSettings` na `GridSystem`, ne u `WorldGenerationPreset` | Pravila kretanja i gradnje nisu pravila generisanja sveta. Prosleđuju se metodama `Grid` kao argument (pravilo 5). |
| Manje vode: manji `NoiseScale` i viši `MinTerrainHeight` | Nivo vode na krivi je `-Min / (Max - Min)`. Manja frekvencija pravi veća jezera, a viši `Min` pomera nivo vode u rep raspodele, pa je vode manje. |
| Fleke šljunka i gline su retke | Šljunak i glina su materijal za gradnju i zanat, pa su nalazišta, a ne pozadina. Resursi iz Faze 3 (drvo, kamen, ruda) su objekti i ne zavise od pragova fleka. |
| Zgrade: pravougaonik koji crta igrač + tip zgrade, ne gotovi modeli | Omogućava zgrade po meri (npr. baraka 5×9), kao u Clockwork Empires. Zidovi zauzimaju cele ćelije, pa pathfinding radi nad istim gridom bez zidova po ivicama. |
| Bez `IPathFinder` interfejsa | Postoji jedna implementacija, a A* je isti algoritam sa heuristikom u istoj klasi. Interfejs je samo duplirao potpis metode. Ako se pojavi druga implementacija (npr. flow field), interfejs se izvuče tada. |
| Dijkstra: `List` + linearna potraga umesto priority queue | Najmanje koda za učenje algoritma. `FindCheapest` je izolovan, pa se kasnije zameni binarnim heap-om bez izmene petlje. |
| Pathfinding sa 8 suseda, bez sečenja uglova | Kretanje izgleda prirodnije nego sa 4, a kolonista ne prolazi dijagonalno kroz ugao zida ili litice. |
| Offseti za fleke iz posebnog `System.Random` (seed hash XOR `PatchSeedSalt`) | Da su izvučeni posle oktava iz istog generatora, promena `OctaveCount` bi premestila sve fleke. |
