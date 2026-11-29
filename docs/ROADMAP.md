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

Sitnice koje su ostale: pravopis `currentlyHovored` i `Verticies`, nema `IndexFormat.UInt32` ni UV-a na mesh-u.

---

## Faza 1: Temelj terena za gameplay 🔄

### 1.1 Klasifikacija tipa terena 🔄
**Cilj:** svaka ćelija dobija `CellType` prema pravilima.
- Teren mora ići ispod 0: `MinTerrainHeight` / `MaxTerrainHeight` + `Mathf.Lerp`. **0 = nivo vode.**
- Za svaku ćeliju meri se: prosečna visina, **nagib** (`GetCellSlope` = najviši − najniži ugao) i dodatni noise za „mrlje“ (šljunak, glina), sa sopstvenim offsetom iz `seededRandom`. Novi offseti se izvlače **posle** postojećih, da isti seed ostane isti svet.
- Pravila po prioritetu (prvo pravilo koje se ispuni odlučuje): voda → pesak (obala) → stena (strmina) → kamen (planina) → šljunak/glina (noise) → trava/zemlja.
- Granice su polja u Inspectoru (kasnije `ScriptableObject`). Razmotriti zadavanje u procentima visinskog opsega.
- Metoda `ClassifyCell(cellX, cellZ)` u `Grid` mora se moći ponovo pozvati posle izmene terena.

**Gotovo kad:** gizmo sfere su obojene po tipu, `Type` se vidi na hover labeli, a pravila izgledaju prirodno na više seedova.

### 1.2 Upitni API za gameplay ⬜
**Cilj:** ostali sistemi nikad ne čitaju nizove direktno.
- `IsWalkable(x, z)`: voda i stena se ne mogu preći, isto važi za zauzetu ćeliju.
- `GetMovementCost(x, z)`: zavisi od tipa i nagiba.
- `CanBuild(x, z)`: nije voda, nije zauzeta, nagib ispod granice.

**Gotovo kad:** hover labela prikazuje sva tri odgovora za ćeliju pod mišem.

### 1.3 Boja terena po tipu (vertex color) ⬜
**Cilj:** teren se vizuelno razlikuje po tipu, bez gizmosa.
- `Color[]` na mesh-u, po jedna boja za svako teme. Ugao deli do 4 ćelije, pa se njihove boje mešaju (mekani prelazi).
- URP Lit ne čita vertex color, pa treba jednostavan **Shader Graph** (Vertex Color → Base Color).
- Opciono: providan plane vode na `y = 0`.

**Gotovo kad:** voda, pesak, trava i stena se jasno vide na terenu.

---

## Faza 2: Prvi gameplay (vertical slice) ⬜

### 2.1 Postavljanje objekata ⬜
- Klik na ćeliju postavlja placeholder zgradu (kocku) na `CellToWorldPosition` i označava `IsOccupied`.
- Gradnja je dozvoljena samo ako je `CanBuild` tačno.
- Kasnije: zgrade preko više ćelija i ravnanje terena ispod zgrade.

### 2.2 Pathfinding (A*) ⬜
- A* po gridu ćelija. Koristi **samo** `IsWalkable` i `GetMovementCost`.
- Odluka koja tek predstoji: 4 ili 8 suseda, i pravilo za dijagonale pored prepreka.
- Debug: crtanje putanje gizmosima.

### 2.3 Kolonista ⬜
- Jedan agent koji na klik ide do ćelije po A* putanji i prati visinu terena.
- Ovo je prva verzija igre koja „živi“.

### 2.4 Menjanje terena + događaj promene ⬜
- Četka: `RaiseCornersInRadius(center, radius, amount)` sa opadanjem prema ivici (`1 - distance / radius`). Levi klik podiže, desni spušta.
- Ravnanje: sva 4 ugla ćelije postavljaju se na prosek.
- Posle izmene: ponovo se klasifikuju pogođene ćelije, ponovo se gradi mesh i ide događaj `OnCellsChanged`.
- Pathfinding sluša `OnCellsChanged` (npr. iskopan kanal postaje voda, pa se putanja menja).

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
- Generisanje i podešavanja u `ScriptableObject` presetima.
- Stabilan seed za save/load: `int Seed` umesto `string.GetHashCode()`.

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
