# Clockwork Empires Manual: pregled projekta

Kolonijski simulator / city-builder u Unity-ju, inspirisan igrama **Clockwork Empires** i **Going Medieval**. Igrač upravlja kolonistima na proceduralno generisanom terenu: gradi, kopa i ravna teren, a kolonisti (AI) sami hodaju, rade i žive.

Ovo je **originalna igra** inspirisana žanrom, a ne rekreacija neke postojeće igre.

Detaljan plan i status svih koraka: **[docs/ROADMAP.md](docs/ROADMAP.md)**. Pročitaj ga pre početka rada i ažuriraj status kad se korak završi.

Šta radi koje podešavanje terena: **[docs/TERRAIN_SETTINGS.md](docs/TERRAIN_SETTINGS.md)**. Ažuriraj ga kad se doda ili promeni polje u settings klasama.

## Kako radimo (važno za svakog agenta)

- **Autor sam piše kod i uči.** Agent podrazumevano **objašnjava, vodi i pregleda**, a ne piše gotova rešenja. Kod piše samo kad ga autor izričito traži.
- Pre bilo kakvog code snippeta prvo objasni **šta radi svaka promenljiva, metoda i klasa i koja je ideja iza nje**.
- Kad autor kaže „proveri“, pročitaj trenutne fajlove, navedi bagove (fajl:linija) i objasni zašto su greška. Bez izmena, osim ako se izričito traži.
- Komunikacija je na **srpskom (latinica)**, a kod (imena, komentari) na **engleskom**.
- **Smislena imena**: `bottomLeftVertexIndex`, ne `vert`; `seededRandom`, ne `rand`.
- Agent sme sam da ažurira `CLAUDE.md` i `docs/ROADMAP.md` (status, odluke). Kod u `Assets/` ne dira bez izričitog zahteva.
- Kad agent preporuči tutorijal, članak ili video, odmah ga upiše u sekciju **„Resursi za učenje“** u `docs/ROADMAP.md` (sa kratkim opisom šta se tu uči i za koji korak).

### Tok rada na jednom koraku

1. **Objašnjenje:** agent objasni korak iz ROADMAP-a: ideju, nove promenljive i metode, gde žive (koje arhitekturno pravilo važi) i na šta treba paziti. Kad postoje dva pristupa, ukratko ih uporedi i preporuči jedan, a autor bira.
2. **Mali delovi:** autor piše deo po deo, tako da posle svakog dela nešto može da se vidi u sceni (npr. enum → Lerp → slope → jedno pravilo → gizmo boje → ostala pravila).
3. **„Proveri“:** agent čita `git status`/`git diff` i trenutne fajlove. Ako nema promena na disku, kaže to (verovatno fajl nije sačuvan). Navodi bagove sa `fajl:linija` i razlogom, odvojeno od sitnica, i predlaže sledeći korak.
4. **Ponavljanje** dok pregled nema bagova.
5. **Commit po zaokruženoj celini.** Pre commita treba proveriti Unity Console (crvene greške) i dodati `.meta` fajlove uz nove skripte i assete. Čisto formatiranje (npr. promena namespace stila) ide u poseban commit.
6. **Ažuriranje dokumentacije:** status i „Urađeno / Ostalo“ u ROADMAP-u, nove odluke u tabeli „Odluke koje su donete“, nove klase u tabeli ispod.

### Konvencije koda koje smo usvojili

- Blok namespace `namespace GridSystem { }` (bez file-scoped, bez `csc.rsp`). Jedna klasa po fajlu.
- Enumi: `ALL_CAPS`, eksplicitne vrednosti, `NONE = 0` kao „neinicijalizovano“, a novi članovi idu **na kraj**.
- Bez alokacija (`new[]`, `params`, LINQ) u metodama koje se zovu često (pathfinding, `Update`).
- Pravilo sveta može biti `const` u `Grid` (npr. `WaterLevel`). Granice i podešavanja idu u settings klasu koja se prosleđuje kao argument.
- Debug: gizmo boje dolaze iz `CellTypeColors`. `NONE` je magenta, da se odmah vidi greška.

## Tehnički okvir

- Unity **6000.3.10f1**, **URP** 17.3, Input System 1.18 (testni kod još koristi stari `Input.mousePosition`).
- Skripte: `Assets/Scripts/`. Grid i teren: `Assets/Scripts/Grid System/` (namespace `GridSystem`), settings klase u `Grid System/Settings/`.
- Git, grana `main`.

## Arhitektura (pravila koja čuvamo)

1. **Logika je odvojena od Unity-ja.** `Grid` je običan C# objekat i **jedini izvor istine** o svetu (visine, ćelije, tipovi). MonoBehaviour klase samo prikazuju podatke i primaju unos.
2. **Mesh je samo slika podataka.** Nikad se ne čita kao izvor istine. Posle izmene podataka mesh se ponovo gradi.
3. **Visina je po uglu, ne po ćeliji.** `CornerHeights[Size.x + 1, Size.y + 1]`. Susedne ćelije dele uglove, pa nema rupa, a izmena terena pravi rampe.
4. **Ostali sistemi pitaju `Grid` preko API-ja** (`IsWalkable`, `GetMovementCost`, `CanBuild`...), a ne direktno nizove.
5. **Podešavanja generisanja ne žive u `Grid`.** `TerrainGenerationSettings` i `TerrainClassificationSettings` se prosleđuju kao argumenti, a čuvaju se zajedno u `WorldGenerationPreset` (`ScriptableObject`). `Grid` nikad ne piše u settings. `Grid` čuva samo stanje sveta i `Seed`.
6. `ServiceLocator` + `Bootstrapper` služe za globalne servise.

## Ključne klase

| Klasa | Uloga |
|---|---|
| `Grid` | Podaci sveta: `Size`, `CellSize`, `Seed`, `CornerHeights`, `Cells`, `const WaterLevel = 0`. Generisanje visina (fBm: oktave Perlina sa offsetom po sloju iz seed-a, normalizovane zbirom amplituda → `HeightCurve` → `Mathf.Lerp(min, max, ...)`), `GetCellAverageCornerHeight`, `GetCellSlope`, `IsCellInside`, upitni API (`IsWalkable`, `GetMovementCost`, `CanBuild`), privatni `ClassifyCell(x, z, settings)`, konverzija ćelija ↔ world. |
| `GridCell` (struct) | Jedna ćelija: indeksi, `Position` (centar na terenu), `IsOccupied`, `Type` (sačuvan rezultat klasifikacije). Pazi: menjaj preko `Cells[x, z].Type = ...`, a ne preko lokalne kopije. |
| `CellType` (enum) | `NONE = 0`, `WATER`, `SAND`, `CLIFF` (strmo), `MOUNTAIN` (visoko), `GRAVEL`, `CLAY`, `GRASS`, `DIRT`. |
| `TerrainClassificationSettings` | `[Serializable]` granice klasifikacije (`MountainHeight`, `CliffSlope`, kasnije `BeachHeight`...). Deo `WorldGenerationPreset`-a, prosleđuje se `Grid.Initialize(settings)`. |
| `TerrainPatchSettings` | `[Serializable]` `NoiseScale` i `Threshold` za fleke jednog tipa (`GravelPatch`, `ClayPatch`, `DirtPatch` u `TerrainClassificationSettings`). |
| `TerrainRulesSettings` | `[Serializable]` pravila kretanja i gradnje (`MaxBuildSlope`, `SlopeCostMultiplier`). Živi na `GridGenerator` komponenti, ne u presetu, i prosleđuje se `Grid.GetMovementCost` i `Grid.CanBuild`. |
| `TerrainGenerationSettings` | `[Serializable]` podešavanja oblika terena: `NoiseScale`, `MinTerrainHeight`, `MaxTerrainHeight`, `HeightCurve` (`AnimationCurve` pre `Lerp`-a), oktave (`OctaveCount`, `Lacunarity`, `Persistence`). Prosleđuje se `Grid.GenerateHeights(settings)`. |
| `WorldGenerationPreset` (`ScriptableObject`) | Drži `Terrain` i `TerrainClassification`. `OnValidate` seče neispravne vrednosti i poziva `event Changed`. Asseti u `Assets/Settings/World Presets/`. |
| `CellTypeColors` (static) | `GetColor(CellType)`: boja po tipu za gizmose i vertex color. Prikaz, ne logika. |
| `GridGenerator` (MonoBehaviour, namespace `GridSystem`) | Pravi `Grid`, gradi mesh terena (`MeshFilter`/`MeshRenderer`/`MeshCollider`) sa vertex bojama (`GetVertexColor` = prosek ćelija oko ugla), hover raycast na layer **Ground** (`IsCellHit`, `HitCellPosition`), gizmosi za debug (sfere u boji tipa, hover = žičana sfera + labela). |
| `BuildingPlacer` (MonoBehaviour) | Na klik zove `Grid.TryOccupyCell` za ćeliju pod mišem i pravi placeholder kocku. |
| `InspectorReadOnlyAttribute` | Polje vidljivo, ali ne i izmenljivo u Inspectoru. Drawer je u `Assets/Scripts/Attributes/Editor/`. |

Asseti: `Assets/Materials/` (`TerrainMaterial` koristi `Assets/Shaders/TerrainVertexColor.shadergraph`, `WaterMaterial` za plane vode na `y = 0`).
