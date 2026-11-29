# Clockwork Empires Manual: pregled projekta

Kolonijski simulator / city-builder u Unity-ju, inspirisan igrama **Clockwork Empires** i **Going Medieval**. Igrač upravlja kolonistima na proceduralno generisanom terenu: gradi, kopa i ravna teren, a kolonisti (AI) sami hodaju, rade i žive.

Ovo je **originalna igra** inspirisana žanrom, a ne rekreacija neke postojeće igre.

Detaljan plan i status svih koraka: **[docs/ROADMAP.md](docs/ROADMAP.md)**. Pročitaj ga pre početka rada i ažuriraj status kad se korak završi.

## Kako radimo (važno za svakog agenta)

- **Autor sam piše kod i uči.** Agent podrazumevano **objašnjava, vodi i pregleda**, a ne piše gotova rešenja. Kod piše samo kad ga autor izričito traži.
- Pre bilo kakvog code snippeta prvo objasni **šta radi svaka promenljiva, metoda i klasa i koja je ideja iza nje**.
- Kad autor kaže „proveri“, pročitaj trenutne fajlove, navedi bagove (fajl:linija) i objasni zašto su greška. Bez izmena, osim ako se izričito traži.
- Komunikacija je na **srpskom (latinica)**, a kod (imena, komentari) na **engleskom**.
- **Smislena imena**: `bottomLeftVertexIndex`, ne `vert`; `seededRandom`, ne `rand`.

## Tehnički okvir

- Unity **6000.3.10f1**, **URP** 17.3, Input System 1.18 (testni kod još koristi stari `Input.mousePosition`).
- Skripte: `Assets/Scripts/`. Grid i teren: `Assets/Scripts/Grid System/` (namespace `GridSystem`).
- Git, grana `main`.

## Arhitektura (pravila koja čuvamo)

1. **Logika je odvojena od Unity-ja.** `Grid` je običan C# objekat i **jedini izvor istine** o svetu (visine, ćelije, tipovi). MonoBehaviour klase samo prikazuju podatke i primaju unos.
2. **Mesh je samo slika podataka.** Nikad se ne čita kao izvor istine. Posle izmene podataka mesh se ponovo gradi.
3. **Visina je po uglu, ne po ćeliji.** `CornerHeights[Size.x + 1, Size.y + 1]`. Susedne ćelije dele uglove, pa nema rupa, a izmena terena pravi rampe.
4. **Ostali sistemi pitaju `Grid` preko API-ja** (`IsWalkable`, `GetMovementCost`, `CanBuild`...), a ne direktno nizove.
5. **Podešavanja generisanja ne žive u `Grid`.** `NoiseScale` i `MaxTerrainHeight` se prosleđuju kao argumenti, a kasnije idu u `ScriptableObject`. `Grid` čuva samo stanje sveta i `Seed`.
6. `ServiceLocator` + `Bootstrapper` služe za globalne servise.

## Ključne klase

| Klasa | Uloga |
|---|---|
| `Grid` | Podaci sveta: `Size`, `CellSize`, `Seed`, `CornerHeights`, `Cells`. Generisanje visina (Perlin + seed offset), konverzija ćelija ↔ world. |
| `GridCell` (struct) | Jedna ćelija: indeksi, `Position` (centar na terenu), `IsOccupied`, `Type`. |
| `CellType` (enum) | Tip terena (`GRASS`, `WATER`, `STONE`; proširuje se). |
| `GridSystem` (MonoBehaviour) | Pravi `Grid`, gradi mesh terena (`MeshFilter`/`MeshRenderer`/`MeshCollider`), hover raycast na layer **Ground**, gizmosi za debug. |
