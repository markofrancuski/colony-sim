# Podešavanja terena

Šta radi koja vrednost i koju pomeriti kad teren ne izgleda kako treba. Mapa i seed su na `GridSystem` komponenti, a oblik i klasifikacija na `WorldGenerationPreset` assetu (`Assets/Settings/World Presets/`).

**Parametri** određuju karakter sveta (koliko vode, koliko strmo), a **seed** raspored (gde je šta). Dobri parametri daju dobar svet na većini seedova.

## Kako nastaje teren

Za svaki ugao: zbir oktava Perlina → deljenje zbirom amplituda (0..1) → `HeightCurve` → `Lerp(MinTerrainHeight, MaxTerrainHeight)` = visina. Zatim se svaka ćelija klasifikuje po prosečnoj visini i nagibu.

## Mapa (`GridSystem`)

| Polje | Podrazumevano | Šta radi |
|---|---|---|
| `GridSize` | 10×10 (scena: 100×100) | Broj ćelija. Veća mapa pokazuje veći deo istog šuma. |
| `CellSize` | 1 | Širina ćelije u jedinicama sveta. Visine se ne menjaju, pa veća ćelija daje blaže padine na ekranu. |
| `TerrainSeedName` | `seed` | Tekst iz kog nastaju offseti šuma. Menja raspored, ne karakter. |
| `_worldPreset` | `DefaultWorldPreset` u sceni | Koji preset se koristi. Može se zameniti i u Play modu. |
| `RegenerateOnInspectorChange` | uključeno | U Play modu ponovo gradi teren posle izmene na komponenti ili na presetu. |

## Oblik terena (`TerrainGenerationSettings`)

| Polje | Podrazumevano | Šta radi | Manje | Više |
|---|---|---|---|---|
| `NoiseScale` | 0.084 | Gustina najkrupnijih oblika. | Veća brda i jezera, ređa. | Mnogo sitnih brda i jezera. |
| `MinTerrainHeight` | -2 | Visina kad kriva vrati 0. Voda je ispod 0. | Dublja voda, strmije padine. | Pliće; na 0 ili iznad nema vode. |
| `MaxTerrainHeight` | 5 | Visina kad kriva vrati 1. | Niža i blaža brda. | Viša brda, više litica i planina. |
| `HeightCurve` | plato 0.3–0.7 na 0.4 | Preslikava šum (vodoravna osa) u visinu (uspravna osa, 0..1). | | |
| `OctaveCount` | 1 | Broj slojeva šuma. | Gladak teren. | Više sitnih detalja; preko 5–6 se jedva vidi. |
| `Lacunarity` | 2 | Koliko puta je svaki sledeći sloj gušći. | Slojevi slične veličine. | Sitni detalji; preko 3 lako postaju šum od ugla do ugla. |
| `Persistence` | 0.5 | Koliko puta je svaki sledeći sloj slabiji (0..1). | Glatko. | Hrapavo, više litica. |

### `HeightCurve`

- **Ravan deo** krive = ravnica. Širi plato = više ravnog.
- **Visina platoa** određuje visinu ravnice: `Lerp(Min, Max, vrednost)`. Za -2 i 5, vrednost 0.4 daje 0.8.
- **Deo ispod nivoa vode:** voda je gde je vrednost krive manja od `-Min / (Max - Min)`, za -2 i 5 oko 0.29.
- **Strm deo** krive = strme padine.

## Klasifikacija (`TerrainClassificationSettings`)

Menja samo tipove i boje, ne oblik. Prvo ispunjeno pravilo odlučuje: voda → pesak → litica → planina → šljunak → glina → zemlja → trava. Nivo vode je `Grid.WaterLevel = 0` (konstanta, nije podešavanje).

| Polje | Podrazumevano | Uslov | Više znači |
|---|---|---|---|
| `BeachHeight` | 0.3 | `SAND`: visina < `BeachHeight` | Šira plaža. |
| `CliffSlope` | 1 | `CLIFF`: razlika najvišeg i najnižeg ugla >= `CliffSlope` | Manje litica. |
| `MountainHeight` | 2 | `MOUNTAIN`: visina >= `MountainHeight` | Manje planina. |

Ako je ravnica niža od `BeachHeight`, cela postaje pesak. Ako je viša od `MountainHeight`, cela postaje planina.

### Fleke (`TerrainPatchSettings`)

Šljunak, glina i zemlja su fleke u onome što bi inače bila trava. Svaki tip ima svoje polje u `TerrainClassificationSettings` (`GravelPatch`, `ClayPatch`, `DirtPatch`) i **svoju noise mapu**, sa offsetom iz seed-a. Ćelija je u fleci kad je šum u njenom centru veći od `Threshold`. Fleke ne zavise od visine terena, pa se vide samo tamo gde pravila iznad nisu već odlučila (ne na vodi, pesku, litici i planini). Gde se preklapaju, pobeđuje prvi po redu: šljunak, pa glina, pa zemlja.

| Polje | Podrazumevano | Šta radi | Manje | Više |
|---|---|---|---|---|
| `NoiseScale` | 0.1 | Veličina fleka. | Krupnije fleke. | Sitne, rasute fleke. |
| `Threshold` (0..1) | 0.7 | Koliko mora da bude šum da bi ćelija bila fleka. | Više fleka. | Manje fleka; na 1 ih praktično nema. |

Perlin se najčešće drži oko 0.5, pa mala promena `Threshold`-a oko 0.7–0.85 mnogo menja količinu fleka. Preset scene koristi oko 0.75–0.83.

## Pravila kretanja i gradnje (`TerrainRulesSettings`)

Ovo nisu podešavanja generisanja sveta, pa nisu u presetu. Polje `_terrainRulesSettings` je na `GridSystem` komponenti i prosleđuje se metodama `Grid.GetMovementCost` i `Grid.CanBuild`. Zato se izmene na komponenti gube na Stop (vidi „Postupak“).

| Polje | Podrazumevano | Šta radi | Manje | Više |
|---|---|---|---|---|
| `MaxBuildSlope` (0..1) | 0.4 | `CanBuild` traži nagib ćelije **manji** od ove vrednosti. Treba da bude manja od `CliffSlope`. | Gradi se samo na skoro ravnom. | Gradi se i na padinama. |
| `SlopeCostMultiplier` | 1 | Cena kretanja = osnovna cena tipa + nagib × ova vrednost. | Nagib skoro ne utiče na put. | Kolonisti zaobilaze padine. |

Osnovna cena po tipu je u `Grid.GetBaseMovementCost`: trava i zemlja 1, šljunak, pesak i glina 2, planina 5. Neprohodne ćelije (`WATER`, `CLIFF`, `NONE` i zauzete) imaju cenu `Infinity`.

Hover labela u Play modu (gizmosi uključeni) ispisuje `Walkable`, `Cost` i `CanBuild` za ćeliju pod mišem.

## Šta da pomerim

| Problem | Probaj |
|---|---|
| Previše vode | Podigni `MinTerrainHeight` ili donji deo krive. |
| Premalo vode | Spusti `MinTerrainHeight` ili donji deo krive. |
| Nema mesta za gradnju | Širi plato, manji `NoiseScale`, manji `Persistence`. |
| Sve je litica | Manji `Persistence` ili `Lacunarity`, ili veći `CliffSlope`. |
| Sitna, nasumična brda | Manji `NoiseScale`. |
| Previše glatko | Više oktava ili veći `Persistence`. |
| Cela mapa je planina | Veći `MountainHeight`, proveri visinu platoa. |
| Previše šljunka, gline ili zemlje | Veći `Threshold` tog tipa. |
| Fleke su sitne i rasute | Manji `NoiseScale` fleke. |
| Nigde se ne može graditi (`CanBuild` je `False`) | Veći `MaxBuildSlope` ili širi plato krive. |
| Kolonisti bi trebalo da zaobilaze padine | Veći `SlopeCostMultiplier`. |

## Postupak

1. Redosled: oblik (oktave, `NoiseScale`) → `HeightCurve` → granice.
2. Menjaj jednu vrednost odjednom.
3. Proveri na 5–6 seedova.
4. Izmene na preset assetu ostaju posle Stop-a. Izmene na `GridSystem` komponenti se gube: ⋮ → Copy Component, Stop, ⋮ → Paste Component Values.
