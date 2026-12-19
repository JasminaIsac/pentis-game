# Specificații de implementare — PENTIS

| | |
|---|---|
| **Document** | `Pentis_specs.md` |
| **Versiune** | 2.0 |
| **Data** | 20.12.2026 |
| **Bază** | `SRS_Pentis.md` v2.0 (cerințe) și `Taskuri_Pentis.md` (ordine de lucru) |
| **Platformă** | C# 14, .NET 10 (LTS), Windows Forms |
| **Scop** | Descrie concret ce conține proiectul: soluția, clasele, regulile, interfața, datele și criteriile prin care fiecare parte este acceptată |

Versiunea 1.0 a acestui document descria proiectul planificat. Versiunea 2.0 descrie **codul existent**. Unde implementarea diferă de v1.0, textul de aici este cel valabil, iar diferența este semnalată cu **Modificat față de v1.0**. Părțile planificate, dar nerealizate, sunt marcate **Neimplementat**.

Prioritățile rămân cele din SRS: **[M]** obligatoriu, **[S]** recomandat, **[C]** opțional. Un element este acceptat numai când toate criteriile lui de acceptare sunt adevărate.

---

## 1. Stivă și mediu

| Element | Valoare |
|---|---|
| SDK | .NET SDK 10.0.x (`global.json`: `10.0.100`, `rollForward: latestFeature`, fără prerelease) |
| Limbaj | C# 14 (`LangVersion` 14.0) |
| IDE | Visual Studio 2026 sau mai nou, cu workload-ul **.NET desktop development**; alternativ, SDK-ul .NET 10 din linia de comandă |
| Aplicație | Windows Forms, desenare GDI+ (`System.Drawing.Graphics`) |
| Biblioteci de joc | Niciun motor extern (fără Unity, fără MonoGame) |
| Audio | `System.Windows.Media.MediaPlayer` (muzică) și Windows MCI prin `winmm.dll` (efecte) |
| Teste | xUnit 2.9, `Microsoft.NET.Test.Sdk`, `coverlet.collector` |
| Serializare | `System.Text.Json` cu generator de surse, pentru setări |
| Runtime la rulare | .NET Desktop Runtime 10, Windows 10/11 pe 64 de biți |

`PentisGame.Core`, `PentisGame.Data` și `PentisGame.Tests` țintesc `net10.0`. `PentisGame.UI` țintește `net10.0-windows`, are `<UseWindowsForms>true</UseWindowsForms>` și `<OutputType>WinExe</OutputType>`.

**Modificat față de v1.0:** `PentisGame.UI` are și `<UseWPF>true</UseWPF>`, necesar doar pentru `MediaPlayer` (muzica de fundal cu buclă și volum). Nicio fereastră sau control nu este WPF.

Proiectele sunt SDK-style. În `Directory.Build.props`, la nivelul soluției:

- `<Nullable>enable</Nullable>`
- `<ImplicitUsings>enable</ImplicitUsings>`
- `<LangVersion>14.0</LangVersion>`

`Core` nu referențiază `System.Windows.Forms` și nu referențiază `System.Drawing`. Culoarea din logică este un identificator numeric; culoarea GDI+ există doar în `UI`.

**Criterii de acceptare**

- `dotnet build PentisGame.slnx` reușește fără erori.
- Referințele sunt doar: `UI` → `Core`, `Data`; `Data` → `Core`; `Tests` → `Core`, `Data`. `Core` nu depinde de niciun alt proiect.
- Căutarea în `PentisGame.Core` nu găsește `System.Windows.Forms` sau `System.Drawing` (verificat automat de testul `Core_DoesNotReferenceDrawingOrWindowsForms`).

---

## 2. Conținutul repository-ului

```
PentisGame.slnx
global.json
Directory.Build.props
.gitignore
.editorconfig
README.md
SRS_Pentis.md
Pentis_specs.md
Taskuri_Pentis.md
PentisGame.Core/
PentisGame.Data/
PentisGame.UI/
PentisGame.Tests/
```

`.gitignore` provine din `dotnet new gitignore` și exclude `bin/`, `obj/`, `.vs/`. `.editorconfig` provine din `dotnet new editorconfig`.

`README.md` conține: descrierea jocului, cerințele de rulare, pașii de compilare, testare și rulare, tabelul de taste, funcțiile principale, locul fișierelor de date și structura soluției.

### 2.1 Fișierele din `PentisGame.Core`

| Fișier | Tip | Rol |
|---|---|---|
| `GameConstants.cs` | clasă statică | toate valorile numerice ale jocului |
| `PentominoType.cs` | enum | cele 12 tipuri |
| `PentominoCatalog.cs` | clasă statică | formele la rotația 0 și identificatorii de culoare |
| `Pentomino.cs` | clasă | piesa mutabilă |
| `Board.cs` | clasă | puțul |
| `PieceFactory.cs` | clasă | generatorul 12-bag |
| `ScoreManager.cs` | clasă | scor, nivel, viteză |
| `StartingBoardSeeder.cs` | clasă statică | umplerea inițială a puțului |
| `GameSnapshot.cs` | clasă | starea partidei, pentru salvare |
| `GameState.cs` | enum | stările partidei |
| `GameEngine.cs` | clasă | stări, gravitație, comenzi, evenimente |

Spațiul de nume este `PentisGame.Core`, file-scoped.

### 2.2 Fișierele din `PentisGame.Data`

| Fișier | Rol |
|---|---|
| `Models/SavedGame.cs` | o partidă salvată (scor, stare completă, parolă) |
| `Models/GameSettings.cs` | setările persistente |
| `AppJsonContext.cs` | `JsonSerializerContext` parțial pentru `GameSettings` |
| `GameSaveRepository.cs` | citirea și scrierea `clasament.txt` |
| `SettingsRepository.cs` | citirea și scrierea `settings.json` |
| `KeywordProtector.cs` | hash cu salt și verificarea parolelor |
| `NameClaimResult.cs` | rezultatul verificării unui nume la salvare |

**Modificat față de v1.0:** `HighScoreRepository` și `HighScoreEntry` au fost înlocuite de `GameSaveRepository` și `SavedGame`, care păstrează și starea partidei, pentru continuare.

### 2.3 Fișierele din `PentisGame.UI`

| Fișier | Rol |
|---|---|
| `Program.cs` | punct de intrare: `ApplicationConfiguration.Initialize()`, apoi `Application.Run(new MainForm())` |
| `Forms/MainForm.cs` | fereastra unică; implementează `IAppHost` |
| `Forms/IAppHost.cs` | navigarea între ecrane și ecranul complet |
| `Forms/MenuView.cs` | meniul principal |
| `Forms/GameView.cs` | ecranul de joc: buclă, taste, panou lateral, straturi suprapuse |
| `Forms/ContinueView.cs` | lista partidelor care pot fi continuate |
| `Forms/HighScoresView.cs` | clasamentul |
| `Forms/SettingsView.cs` | setările |
| `Forms/AboutView.cs` | regulile și tastele |
| `Forms/NameEntryView.cs` | numele și parola la salvare |
| `Forms/KeywordPrompt.cs` | dialogul de parolă la continuare și ștergere |
| `Forms/PauseMenuOverlay.cs` | meniul de pauză |
| `Forms/DarkVolumeSlider.cs` | controlul de volum |
| `Rendering/BoardRenderer.cs` | desenarea puțului, a pieselor și a previzualizărilor |
| `Rendering/Theme.cs` | culorile și nuanța fundalului pe nivel |
| `Audio/GameAudio.cs` | muzica și efectele sonore |
| `Audio/MciPlayer.cs` | redarea fișierelor audio prin MCI |
| `Audio/WavTone.cs` | generarea efectului sonor pentru eliminarea liniilor |
| `Audio/Effects/` | `unity-bgm.m4a`, `block-fall.mp3`, `new-level.mp3`, `game-over.mp3`, copiate la output |
| `Demo/DemoDirector.cs` | scenariul tutorialului Demo |

**Modificat față de v1.0:** în locul formularelor separate (`MainMenuForm`, `GameForm`, `HighScoresForm`, `SettingsForm`, `AboutForm`, `NameEntryForm`), aplicația are o singură fereastră (`MainForm`) în care ecranele sunt controale `UserControl` care se înlocuiesc unul pe altul.

### 2.4 Fișierele din `PentisGame.Tests`

| Fișier | Acoperă |
|---|---|
| `GameConstantsTests.cs` | valorile de bază |
| `PentominoCatalogTests.cs` | tipuri, culori, forme, independența Core față de UI |
| `PentominoTests.cs` | rotație, celule, clonă |
| `BoardTests.cs` | limite, coliziuni, lock |
| `BoardSizeTests.cs` | puțuri de alte dimensiuni |
| `LineClearTests.cs` | 1–5 linii, linii neadiacente, gravitația pe piese |
| `ScoreManagerTests.cs` | puncte, praguri de nivel, interval |
| `PieceFactoryTests.cs` | 12-bag cu seed fix |
| `StartingBoardSeederTests.cs` | umplerea inițială |
| `GameEngineTests.cs` | gravitație, game over, hold, drop, animația liniilor |
| `GameSaveRepositoryTests.cs` | salvare, continuare, restaurare, protejarea numelor |
| `SettingsRepositoryTests.cs` | JSON lipsă, valid și corupt |
| `KeywordProtectorTests.cs` | hash și verificare |

**Criterii de acceptare**

- Arborele de mai sus există.
- `dotnet run --project PentisGame.UI` deschide meniul principal.
- O persoană din afara echipei poate compila și porni jocul urmând doar `README.md`.

---

## 3. Constante

`GameConstants` este locul în care apar valorile numerice de joc.

| Constantă | Valoare | Rol |
|---|---|---|
| `BoardWidth` / `BoardHeight` | 10 / 20 | dimensiunea minimă și implicită a puțului |
| `MaxBoardWidth` / `MaxBoardHeight` | 16 / 32 | dimensiunea maximă |
| `HiddenRows` | 5 | rânduri deasupra zonei vizibile |
| `CellSize` | 30 | rămasă din v1.0; desenarea calculează latura celulei după fereastră (secțiunea 9.2) |
| `GameFormWidth` / `GameFormHeight` | 600 / 720 | rămase din v1.0; nefolosite |
| `InitialDropIntervalMs` | 800 | intervalul de cădere la nivelul 1 |
| `MinDropIntervalMs` | 100 | intervalul de cădere la nivelul 10 |
| `DropIntervalGrowth` | (800/100)^(1/9) ≈ 1,26 | factorul de accelerare pe nivel |
| `LevelScoreBase` | 600 | puncte pentru trecerea de la nivelul 1 la 2 |
| `LevelScoreGrowth` | 1,4 | creșterea pragului de la un nivel la următorul |
| `PiecePlacementPoints` | 10 | puncte la fiecare piesă fixată |
| `ArrowBonusPoints` | 1 | bonus dacă piesa a fost mutată cu săgețile |
| `HardDropPoints` | 2 | bonus la hard drop, în locul bonusului de săgeți |
| `LineClearScores` | `{ 0, 100, 300, 500, 800, 1200 }` | indexul este numărul de linii eliminate |
| `MaxBoardFillPercent` | 75 | umplerea inițială maximă |
| `BoardFillPercentOptions` | `[0, 25, 50, 75]` | valorile din setări |
| `MaxNameLength` | 12 | |
| `MaxHighScores` | 10 | clasamentul afișează de 3 ori această valoare (30 de înregistrări) |
| `StartLevelMin` / `StartLevelMax` | 1 / 10 | |
| `DasDelayMs` / `DasRepeatMs` | 170 / 50 | repetarea săgeților |
| `LineClearFlashMs` | 380 | animația liniilor eliminate |
| `LevelTransitionMs` | 700 | animația de nivel nou |

**Modificat față de v1.0:** au dispărut `SoftDropPointsPerCell` și `HardDropPointsPerCell` și `LinesPerLevel`; au apărut constantele pentru dimensiunea maximă, punctajul de plasare, pragurile de nivel, umplerea inițială și animații.

**Criterii de acceptare**

- Toate constantele de mai sus există, sunt `const` sau `static`, și au documentație XML.
- Nu există praguri de joc scrise direct în afara `GameConstants` și a testelor.

---

## 4. Piesele

### 4.1 Tipuri și culori

```csharp
enum PentominoType { F, I, L, N, P, T, U, V, W, X, Y, Z }
```

În matricea puțului, `0` (`PentominoCatalog.EmptyCell`) înseamnă celulă liberă. O celulă ocupată păstrează `(int)tip + 1`:

| Tip | Id în grid | Culoare în UI |
|---|---|---|
| F | 1 | DeepPink |
| I | 2 | Cyan |
| L | 3 | Orange |
| N | 4 | LimeGreen |
| P | 5 | HotPink |
| T | 6 | MediumOrchid |
| U | 7 | DodgerBlue |
| V | 8 | Gold |
| W | 9 | Coral |
| X | 10 | WhiteSmoke |
| Y | 11 | YellowGreen |
| Z | 12 | Tomato |

`PentominoCatalog` expune `GetShape(type)` (o copie a matricei de rotație 0), `GetSize(type)` și `GetColorId(type)`. UI-ul traduce id-ul în `Color` prin `Theme`. Catalogul nu depinde de `System.Drawing`.

### 4.2 Formele la rotația 0

`#` este celulă ocupată. Originea matricei este colțul din stânga-sus. Fiecare formă are exact 5 celule ocupate.

```
F (3×3)      I (5×5)              L (4×4)       N (4×4)
. # #        . . . . .            # . . .       . # . .
# # .        # # # # #            # . . .       . # . .
. # .        . . . . .            # . . .       # # . .
             . . . . .            # # . .       # . . .
             . . . . .

P (3×3)      T (3×3)      U (3×3)      V (3×3)
# # .        # # #        # . #        # . .
# # .        . # .        # # #        # . .
# . .        . # .        . . .        # # #

W (3×3)      X (3×3)      Y (4×4)       Z (3×3)
# . .        . # .        . # . .       # # .
# # .        # # #        # # . .       . # .
. # #        . # .        . # . .       . # #
                          . # . .
```

### 4.3 `Pentomino`

| Membru | Contract |
|---|---|
| `Type` | tipul piesei, neschimbat de rotație |
| `Shape` | matricea curentă; o rotație înlocuiește matricea, nu o modifică pe cea a catalogului |
| `X`, `Y` | colțul stânga-sus al matricei, în coordonate de puț |
| `Rotation` | 0, 1, 2 sau 3 |
| `RotateClockwise()` | transpunere, apoi inversarea fiecărui rând; `Rotation` crește cu 1 modulo 4 |
| `RotateCounterClockwise()` | inversul operației de mai sus; `Rotation` scade cu 1 modulo 4 |
| `Move(dx, dy)` | adună deplasarea la `X` și `Y` |
| `Clone()` | copie cu matrice proprie |
| `GetCells()` | exact cele 5 celule ocupate, ca perechi `(X + coloană, Y + rând)` |

Piesa nu cunoaște puțul, scorul sau tastatura.

Poziția de apariție, calculată de `PieceFactory.Create(type, boardWidth)`: `Y = 0` (în rândurile ascunse), `X = (lățimeaPuțului − latura matricei) / 2` (împărțire întreagă), rotația 0. Pe puțul de 10 coloane rezultă `X = 3` pentru piesele 3×3, `X = 3` pentru cele 4×4 și `X = 2` pentru I.

**Criterii de acceptare**

- Pentru fiecare dintre cele 12 tipuri, patru rotații orare readuc matricea la forma din secțiunea 4.2. Același lucru pentru patru rotații antiorare.
- `GetCells()` are lungimea 5 pentru orice tip și orice rotație.
- După `Clone()`, o mutare sau o rotație pe copie lasă originalul neschimbat.
- Piesa apare centrată și pe puțurile mai late (testul `Engine_SpawnsCenteredOnWideBoard`).

---

## 5. Puțul (`Board`)

Grila are `VisibleHeight + HiddenRows` rânduri și `Width` coloane: implicit 25 × 10, maxim 37 × 16. Dimensiunile primite în constructor sunt aduse în intervalul permis. Rândul `0` este marginea de sus; primele 5 rânduri sunt ascunse. Coloana `0` este marginea din stânga.

Pe lângă culoarea fiecărei celule, puțul ține minte **id-ul piesei** căreia îi aparține celula (fiecare fixare primește un id nou). Id-ul este folosit de gravitația pe piese.

| Metodă | Comportament |
|---|---|
| `IsInside(x, y)` | adevărat doar pentru `x` în `[0, Width)` și `y` în `[0, TotalRows)` |
| `IsCellFree(x, y)` | celula este în interior și are valoarea 0 |
| `IsValidPosition(piece)` | toate cele 5 celule din `GetCells()` sunt în interior și libere |
| `LockPiece(piece)` | scrie id-ul de culoare și un id nou de piesă în cele 5 celule |
| `GetCell(x, y)` | valoarea din grilă, pentru desenare |
| `Clear()` | toate celulele devin 0 |
| `FindFullRows()` | indicii rândurilor în care toate celulele sunt nenule |
| `ClearRows(rows)` | șterge rândurile primite, coboară restul păstrând ordinea, apoi aplică gravitația pe piese |
| `ClearFullLines()` | `FindFullRows` urmat de `ClearRows`; întoarce numărul de linii |
| `ExportCells()` / `ImportCells(cells)` | toate celulele pe rânduri, pentru salvare; la import, id-urile de piesă se reconstruiesc din zonele vecine de aceeași culoare |

**Gravitația pe piese** (**Modificat față de v1.0**): după coborârea rândurilor, piesele sunt parcurse de jos în sus. Fiecare piesă (celulele vecine cu același id) coboară ca un întreg cât timp toate celulele ei au loc liber dedesubt. Trecerea se face o singură dată; dacă din această cădere rezultă o linie completă nouă, ea este găsită la următoarea fixare.

O celulă din rândurile ascunse participă la coliziune și la lock. Nu este desenată.

**Criterii de acceptare**

- O piesă cu o celulă în afara coloanelor sau sub ultimul rând este invalidă.
- După `LockPiece`, `GetCell` pe acele coordonate întoarce id-ul de culoare, iar restul grilei rămâne neschimbat.
- Eliminarea a 1–5 linii, adiacente sau nu, lasă grila fără rânduri pline.
- După eliminare, o piesă rămasă suspendată deasupra unui gol cade până pe primul sprijin, fără să se rupă.
- `Clear()` după piese blocate produce numai zerouri.
- `ExportCells` urmat de `ImportCells` reproduce grila.

---

## 6. Generatorul 12-bag (`PieceFactory`)

- Un sac conține cele 12 tipuri, amestecate Fisher–Yates cu `Random` primit în constructor (implicit `Random.Shared`).
- Tipurile stau într-o coadă. `GetNext()` scoate primul tip; dacă nu ajung tipuri, se adaugă un sac nou la sfârșitul cozii.
- `Peek(count)` arată următoarele `count` tipuri fără să le scoată, completând coada cu sacuri noi dacă e nevoie; un `GetNext()` ulterior întoarce aceleași tipuri.
- `Reset()` golește coada. `SnapshotQueue()` și `RestoreQueue(types)` salvează și refac coada, pentru continuarea partidelor.
- `Create(type, boardWidth)` construiește un `Pentomino` la poziția de apariție (secțiunea 4.3).

**Criterii de acceptare**

- Cu orice seed, fiecare grup de 12 piese luate de la începutul unui sac conține fiecare tip exact o dată.
- Două fabrici cu același seed produc aceeași secvență.
- `Peek(3)` urmat de trei `GetNext()` întoarce aceleași trei tipuri, în aceeași ordine.

---

## 7. Scorul (`ScoreManager`)

**Modificat față de v1.0:** nivelul nu mai depinde de numărul de linii, ci de scor, iar punctele de drop nu se mai acordă pe celulă.

| Proprietate | Semnificație |
|---|---|
| `Score` | scorul curent |
| `Level` | nivelul curent, 1–10, calculat din scor |
| `StartLevel` | nivelul de la care a început partida |
| `TotalLines` | liniile eliminate în partidă |
| `DropIntervalMs` | intervalul de cădere pentru nivelul curent |
| `PointsToNextLevel` | punctele rămase până la nivelul următor; 0 la nivelul 10 |

Metode:

| Metodă | Efect |
|---|---|
| `Reset(startLevel)` | scorul și liniile devin 0; nivelul devine `startLevel` (adus în 1–10) |
| `Restore(score, level, totalLines, startLevel)` | reface valorile dintr-o salvare; nivelul se recalculează din scor |
| `AddPiecePlaced()` | +10 (`PiecePlacementPoints`) |
| `AddArrowBonus()` | +1 (`ArrowBonusPoints`) |
| `AddHardDrop()` | +2 (`HardDropPoints`) |
| `AddLineClear(lines)` | pentru 1–5 linii: adaugă liniile la `TotalLines` și `LineClearScores[lines] × Level` la scor, cu nivelul de dinaintea punctelor; alt număr de linii aruncă `ArgumentOutOfRangeException` |

**Nivelul.** Pragul pentru trecerea de la nivelul L la L+1 este:

```text
PointsToAdvanceFrom(L) = round(LevelScoreBase × LevelScoreGrowth ^ (L − 1))
```

Pornind de la `StartLevel`, nivelul crește cât timp scorul acoperă pragurile cumulate. De la nivelul 1: 600 de puncte pentru nivelul 2, 1 440 pentru nivelul 3, 2 616 pentru nivelul 4 (tabelul complet în SRS, 11.1).

**Intervalul de cădere:**

```text
DropIntervalMs = 800                                   la nivelul 1
               = 100                                   la nivelul 10
               = max(100, round(800 / DropIntervalGrowth ^ (Level − 1)))   în rest
```

Valori de control: nivel 1 → 800 ms, nivel 2 → 635 ms, nivel 3 → 504 ms, nivel 4 → 400 ms, nivel 10 → 100 ms.

`ScoreChanged` se ridică la fiecare adăugare de puncte nenulă. `LevelChanged` se ridică doar dacă nivelul s-a schimbat.

**Criterii de acceptare**

- La nivelul 1, eliminările a 1–4 linii dau 100, 300, 500 și 800 de puncte (fără punctele de plasare).
- La nivelul 3, o eliminare de 4 linii dă 2 400 de puncte.
- La 600 de puncte de la nivelul 1, nivelul devine 2; `startLevel = 5` pornește la nivelul 5.
- Intervalul este 800 ms la nivelul 1 și 100 ms la nivelul 10 și scade strict între ele.
- Evenimentele nu se ridică la o apelare care nu schimbă valoarea.

---

## 8. Motorul (`GameEngine`)

### 8.1 Stări

```csharp
enum GameState { Menu, Playing, Paused, GameOver }
```

Tranziții:

```text
Menu --StartNewGame--> Playing
Playing --Pause--> Paused --Resume--> Playing
Playing --piesa nouă invalidă--> GameOver
GameOver --StartNewGame--> Playing
Paused --StartNewGame--> Playing
orice stare --RestoreSnapshot--> Playing sau GameOver (după salvare)
```

`Update` nu modifică nimic când starea nu este `Playing`. Comenzile de mutare, rotație, drop și hold nu au efect în `Paused` sau `GameOver`.

### 8.2 Conținut

`GameEngine` deține `Board`, piesa curentă, `PieceFactory`, `ScoreManager`, starea, acumulatorul de gravitație, `HeldPiece` (`PentominoType?`), `CanHold` și starea animației de eliminare (`IsClearingLines`, `ClearingRows`, `LineClearProgress`). Constructorul primește opțional un `Random` și dimensiunile puțului. `PeekNext(count)` arată tipurile următoare fără să le scoată din fabrică.

### 8.3 Pornirea partidei

`StartNewGame(startLevel, boardFillPercent)`: golește puțul, resetează scorul la nivelul dat, golește sacul, `HeldPiece = null`, `CanHold = true`, umple puțul cu `StartingBoardSeeder` (secțiunea 8.9), trece în `Playing` și aduce prima piesă.

### 8.4 Gravitație, fixare și eliminarea liniilor

`Update(elapsedMs)`:

1. Dacă rulează animația de eliminare, scade timpul rămas; la final, finalizează eliminarea. Gravitația nu rulează în acest timp.
2. Altfel adună timpul la acumulator. Cât acumulatorul este cel puțin `DropIntervalMs`, scade un interval și încearcă o mutare cu `(0, +1)`. Dacă mutarea eșuează, piesa se fixează.

`LockCurrentPiece` (**Modificat față de v1.0**):

1. ridică `PieceLocking` (folosit pentru sunet);
2. `Board.LockPiece`;
3. adaugă punctele de plasare (+10) și **un singur** bonus: +2 dacă fixarea vine din hard drop, altfel +1 dacă jucătorul a mutat piesa cu ←, → sau ↓;
4. ridică `PieceLocked`;
5. dacă există rânduri pline, pornește animația de eliminare (`LineClearFlashMs` = 380 ms) și se oprește aici;
6. altfel `CanHold = true` și aduce piesa următoare.

La finalul animației: `Board.ClearRows`, `ScoreManager.AddLineClear(min(linii, 5))`, evenimentul `LinesCleared`, `CanHold = true`, piesa următoare.

Dacă piesa nouă nu are o poziție validă, starea devine `GameOver` și se ridică `GameOver`.

### 8.5 Comenzi

| Metodă | Efect în `Playing` |
|---|---|
| `Pause()` / `Resume()` / `TogglePause()` | `Playing` ↔ `Paused` |
| `MoveLeft()` / `MoveRight()` | mută cu o coloană dacă poziția nouă e validă; întoarce `true` la succes și marchează folosirea săgeților |
| `RotateClockwise()` / `RotateCounterClockwise()` | rotește pe o clonă, cu wall kick |
| `SoftDrop()` | o celulă în jos; la succes marchează săgețile și pune acumulatorul pe 0; la eșec fixează piesa |
| `HardDrop()` | coboară piesa la `GetDropPosition`, marchează hard drop-ul și o fixează imediat |
| `Hold()` | vezi 8.7 |
| `DemoSpawnPiece(type, x, rotations)` | înlocuiește piesa curentă cu una dată; folosit doar de tutorialul Demo |

Toate mutările și rotațiile se încearcă pe `Clone()`; poziția reală se schimbă doar dacă `Board.IsValidPosition` este adevărat pentru clonă.

### 8.6 Wall kick [S]

Dacă rotația pe loc este invalidă, se încearcă, în ordine, deplasările `(−1, 0)`, `(+1, 0)`, `(−2, 0)`, `(+2, 0)`, `(0, −1)`, aplicate piesei deja rotite. Prima poziție validă este păstrată. Dacă niciuna nu este validă, piesa rămâne nerotită. Aceeași listă se folosește pentru toate tipurile.

### 8.7 Hold [S]

`Hold()` iese imediat dacă starea nu este `Playing`, dacă nu există piesă curentă sau dacă `CanHold` este fals.

- Nu există piesă reținută: se reține tipul piesei curente și se aduce următoarea piesă din fabrică.
- Există piesă reținută: piesa adusă în joc este cea reținută, creată din nou la rotația 0 și la poziția de apariție.

Dacă piesa adusă nu are poziție validă, `Hold()` nu schimbă nimic. La succes, `CanHold` devine fals până la următoarea fixare.

### 8.8 Poziția de aterizare

`GetDropPosition(piece)` întoarce o clonă mutată în jos până la ultima poziție validă. Este folosită de hard drop. Nu modifică piesa primită și nu scrie în puț.

**Neimplementat:** v1.0 prevedea folosirea ei și pentru umbra piesei (ghost piece), care nu este desenată în UI.

### 8.9 Umplerea inițială (`StartingBoardSeeder`) — nou în v2.0

`Seed(board, fillPercent, random)` umple puțul de jos în sus cu piese până când înălțimea grămezii ajunge la `fillPercent` din înălțimea vizibilă (± aproximativ 5%). Procentul este adus la una dintre valorile 0, 25, 50, 75. La final, eventualele linii complete sunt eliminate. Pentru 0% puțul rămâne gol.

### 8.10 Salvarea stării

`CreateSnapshot()` întoarce un `GameSnapshot` cu scorul, nivelul, liniile, nivelul de start, dimensiunile și celulele puțului, piesa curentă (tip, poziție, rotație), `HeldPiece`, `CanHold`, coada fabricii și dacă partida s-a terminat. Dacă rulează animația de eliminare, aceasta este finalizată înainte.

`RestoreSnapshot(snapshot)` reface toate aceste valori. Dacă dimensiunea puțului din salvare nu corespunde motorului, aruncă `ArgumentException`.

### 8.11 Evenimente

`PieceLocking`, `PieceLocked`, `LinesCleared(int)`, `ScoreChanged`, `LevelChanged`, `GameOver`, `StateChanged`. UI-ul se abonează la ele. Motorul nu apelează metode din interfață.

**Criterii de acceptare**

- Un test fără UI poate rula `Update` până când o piesă atinge baza, se blochează, iar o linie plină dispare după animație.
- Gravitația nu mută piesa în `Paused` și nu o mută după `GameOver`.
- Nicio secvență de mutări și rotații nu lasă o celulă de piesă în afara grilei sau peste o celulă blocată.
- Dacă piesa nouă nu are loc, starea devine `GameOver` și piesa nu este scrisă peste celule ocupate.
- `HardDrop` lasă piesa blocată pe poziția raportată de `GetDropPosition` și adaugă 10 + 2 puncte.
- Hold aplicat de două ori fără o fixare între ele lasă a doua comandă fără efect. După o fixare, Hold funcționează din nou.
- `RestoreSnapshot(CreateSnapshot())` pe un motor nou reproduce scorul, nivelul și puțul.

---

## 9. Interfața

Textele vizibile sunt în limba română, cu excepția meniului de pauză (*PAUSE*, *Resume*, *Settings*, *Exit*) și a etichetelor *NEXT*, *HOLD*, *GAME OVER*. Fontul este de cel puțin 12 pt (Segoe UI). Fundalul este închis.

### 9.1 Fereastra și meniul principal [M]

`MainForm` este fereastra unică a aplicației:

- `FormBorderStyle = Sizable`, cu butoane de maximizare și minimizare, `StartPosition = CenterScreen`, `KeyPreview = true`;
- dimensiunea inițială: 3/4 din lățimea și 4/5 din înălțimea zonei de lucru a ecranului; minimum 560 × 520 px;
- F11 comută ecranul complet (fără margini, pe tot ecranul) și înapoi.

Ecranele sunt afișate prin `IAppHost`: `ShowMenu`, `ShowNewGame`, `ShowContinue`, `ShowGame(savedGame)`, `ShowHighScores`, `ShowSettings`, `ShowAbout`.

`MenuView` are butoanele, în ordine: **Joc nou**, **Continuă** (doar dacă există partide salvate neterminate), **Clasament**, **Setări**, **Despre**, **Ieșire**.

**Neimplementat:** navigarea cu săgeți în meniu [S]; meniul se poate folosi cu mouse-ul și cu Tab + Enter.

### 9.2 Ecranul de joc [M]

`GameView` ocupă toată fereastra. Dispunerea se recalculează la fiecare redimensionare și la schimbarea ecranului complet (`Relayout`):

- margini proporționale cu fereastra (minimum 16 px);
- panoul lateral are o cincime din lățime, între 220 și 420 px;
- latura celulei este cea mai mare valoare întreagă pentru care puțul încape în spațiul rămas; celulele sunt pătrate;
- puțul și panoul sunt centrate;
- în tutorialul Demo se rezervă o bandă deasupra puțului pentru explicații.

**Modificat față de v1.0:** v1.0 prevedea o fereastră fixă de 600 × 720 px, cu celule de 30 px.

### 9.3 Desenarea [M]

`BoardRenderer.Draw(Graphics g, GameEngine engine, Rectangle area)` desenează doar în `area`:

1. fundalul puțului;
2. grila;
3. celulele blocate, doar pentru rândurile vizibile; rândurile în curs de eliminare se desenează cu animația lor;
4. piesa curentă, cât timp nu rulează animația de eliminare.

Fiecare celulă este un pătrat colorat după id, prin `Theme`, cu un contur mai închis. Pensulele și creioanele sunt create o dată și eliberate în `Dispose`. Desenarea are loc doar în `OnPaint`, cu double buffering (`SetStyle` în constructorul `GameView`).

`DrawPreview` desenează piesele din casetele NEXT și HOLD, centrate; piesa din HOLD este estompată cât timp `CanHold` este fals.

Nuanța fundalului se schimbă după nivel (10 nuanțe din `Theme.GetAtmosphere`), iar la nivel nou rulează o tranziție de 700 ms cu un banner.

**Neimplementat:** umbra piesei (ghost piece) [S].

### 9.4 Panoul lateral [M]

De sus în jos: titlul **PENTIS**; caseta **NEXT** cu următoarea piesă; caseta **HOLD**; **SCOR** pe 6 cifre (`000000`); **NIVEL**; **URMĂTOR** (punctele rămase până la nivelul următor, sau „MAX”); **LINII**; dimensiunea puțului (de exemplu `10×20`).

Valorile se actualizează la evenimentele `ScoreChanged`, `LevelChanged` și `LinesCleared` și după comenzile de drop.

**Neimplementat:** afișarea a încă două piese următoare [S].

### 9.5 Bucla și tastatura [M]

Un `System.Windows.Forms.Timer` cu `Interval = 16`. La fiecare tick se măsoară timpul real cu `Stopwatch.GetTimestamp()` și `Stopwatch.GetElapsedTime`, se tratează tastele ținute apăsate (dacă nu rulează animația de eliminare), se apelează `engine.Update(elapsedMs)`, apoi `Invalidate()`.

Tastele ajung la `GameView` prin `MainForm.ProcessCmdKey` și `MainForm.OnKeyUp`.

| Acțiune | Tastă | Repetare |
|---|---|---|
| Stânga / dreapta | ← / → | prima repetare după 170 ms, apoi la fiecare 50 ms |
| Rotire orară | ↑ sau X | o singură dată pe apăsare |
| Rotire antiorară | Z | o singură dată pe apăsare |
| Soft drop | ↓ | repetă cât tasta este apăsată |
| Hard drop | Spațiu | o singură dată pe apăsare |
| Hold | C sau Shift | o singură dată pe apăsare |
| Pauză | P sau Esc | deschide / închide meniul de pauză |
| Repornire | R | cere confirmare, apoi pornește o partidă nouă |
| Ecran complet | F11 | comutare |

`KeyUp` oprește repetarea tastei eliberate. O tastă ținută nu generează rotații sau hard drop-uri repetate.

**Neimplementat:** reconfigurarea tastelor [C].

### 9.6 Pauză, repornire, Game Over [M]

- Pauză: `PauseMenuOverlay` acoperă ecranul cu butoanele *Resume*, *Settings*, *Exit*. P sau Esc reia jocul.
- *Settings* din pauză deschide setările peste joc; la închidere se reaplică setările audio.
- *Exit* din pauză întreabă dacă jucătorul vrea să salveze progresul (secțiunea 10.3).
- Repornire: `MessageBox` „Repornești partida curentă?”, apoi partidă nouă cu setările curente (și tutorialul Demo, dacă e activat).
- Game Over: strat semitransparent peste puț, textul **GAME OVER**, scorul și nivelul și indicația „Esc — meniu · R — repornire”. Esc oferă salvarea rezultatului, apoi revine la meniu.
- În pauză și după Game Over, comenzile de joc nu mișcă piesa.

**Neimplementat:** pauza automată la pierderea focusului [C].

### 9.7 Tutorialul Demo [C] — nou în v2.0

Dacă `DemoEnabled` este adevărat, la *Joc nou* rulează `DemoDirector`: o succesiune de pași care arată comenzile, apoi construirea unei linii din piese diferite, cu o explicație deasupra puțului. Enter sau Spațiu încheie demonstrația și pornesc partida reală; Esc revine la meniu.

### 9.8 Despre [C]

`AboutView` arată regulile de joc, punctajul și tastele. Butonul *Înapoi* revine la meniu.

### 9.9 Temă [C]

`Theme.Dark` conține culorile de fundal, grilă, text, contur și cele 12 culori de piesă, plus nuanțele pe nivel. **Neimplementat:** tema luminoasă și alegerea temei din setări.

**Criterii de acceptare**

- Meniul oferă căile **Joc nou**, **Clasament**, **Setări**, **Despre** și **Ieșire**; **Continuă** apare doar când există partide neterminate.
- Puțul desenat are dimensiunea din setări; rândurile ascunse nu apar; celulele sunt pătrate la orice dimensiune a ferestrei.
- Nu se vede clipire la căderea piesei.
- O săgeată ținută mută piesa repetat; Spațiul ținut face un singur hard drop.
- În pauză, piesa stă pe loc un interval mai lung decât `DropIntervalMs`.
- La Game Over se văd scorul, nivelul și indicațiile pentru meniu și repornire.

---

## 10. Salvare, clasament și setări

### 10.1 Modele

`SavedGame`: `Name`, `Score`, `Level`, `TotalLines`, `StartLevel`, `IsFinished`, `BoardWidth`, `BoardHeight`, `Cells`, `CurrentType`, `CurrentX`, `CurrentY`, `CurrentRotation`, `HeldPiece`, `CanHold`, `Bag`, `SavedAt` (`DateTimeOffset`), `KeywordSaltHex`, `KeywordHashHex`. `HasKeyword` este adevărat când saltul și hash-ul există. `ToSnapshot()` și `FromSnapshot(name, snapshot, isFinished)` fac conversia cu `GameSnapshot`. `SanitizeName(name)` elimină spațiile de la capete și caracterele `|`, `\r`, `\n` și taie numele la 12 caractere.

`GameSettings`:

| Proprietate | Implicit | Domeniu |
|---|---|---|
| `MusicEnabled` | `true` | |
| `MusicVolume` | 45 | 0–100 |
| `SfxEnabled` | `true` | |
| `SfxVolume` | 100 | 0–100 |
| `GhostEnabled` | `true` | păstrată, dar nefolosită |
| `StartLevel` | 1 | 1–10 |
| `BoardFillPercent` | 0 | 0, 25, 50, 75 |
| `Theme` | `"dark"` | păstrată, dar nefolosită |
| `BoardWidth` / `BoardHeight` | 10 / 20 | 10–16 / 20–32 |
| `Fullscreen` | `false` | |
| `DemoEnabled` | `true` | |

`Clamp()` aduce valorile în domeniu. `Clone()` face o copie.

`AppJsonContext` este un `JsonSerializerContext` parțial, cu `PropertyNamingPolicy = CamelCase` și `WriteIndented = true`, pentru `GameSettings`.

**Modificat față de v1.0:** `HighScoreEntry` a fost înlocuit de `SavedGame`; `SoundEnabled` a devenit `MusicEnabled` / `SfxEnabled` cu volume; dicționarul `Keys` a dispărut; au apărut dimensiunea puțului, umplerea, ecranul complet și Demo.

### 10.2 `GameSaveRepository` [M]

Director: `%AppData%\PentisGame\`, creat dacă lipsește (testele pot da alt director). Fișier: `clasament.txt`, text UTF-8. Primele două linii sunt comentarii (`#`); fiecare partidă ocupă o linie cu 16 câmpuri separate prin `|` (formatul complet în SRS, 7.2).

| Metodă | Contract |
|---|---|
| `LoadAll()` | toate partidele valide; liniile goale, comentariile și liniile care nu pot fi citite sunt ignorate; fișierul lipsă sau o `IOException` dau o listă goală |
| `LoadContinuable()` | partidele neterminate, de la cea mai recentă |
| `LoadLeaderboard()` | cel mult 30 de partide, sortate după scor, apoi nivel (descrescător), apoi nume |
| `FindByName(name)` | partida cu acest nume, fără a ține cont de majuscule, sau `null` |
| `CheckNameClaim(name, keyword)` | `Available` dacă numele nu există; `Owned` dacă există și parola corespunde; `Taken` altfel (inclusiv pentru o salvare fără parolă) |
| `Upsert(game)` | înlocuiește partida cu același nume sau o adaugă; rescrie fișierul |
| `DeleteByName(name)` | șterge partida cu acest nume |

Fiecare nume are cel mult o înregistrare.

**Limitare cunoscută:** la scriere, doar `IOException` este tratată în interfață; o eroare de acces (`UnauthorizedAccessException`) nu este prinsă.

### 10.3 Salvarea, numele și parola [M]

La părăsirea partidei (Esc după Game Over sau *Exit* din pauză), `GameView` întreabă:

- pentru o partidă terminată: „Salvezi rezultatul în clasament?”;
- pentru o partidă în curs: „Salvezi progresul? Vei putea continua mai târziu.”

Răspunsuri: *Da* salvează; *Nu* revine la meniu fără salvare (pentru o partidă terminată a unui jucător deja identificat, *Nu* șterge înregistrarea lui); *Anulează* rămâne în joc.

Dacă jucătorul nu este încă identificat (partidă nouă), `NameEntryView` cere **numele**, **parola** și **confirmarea parolei**:

- numele, după eliminarea spațiilor de la capete, nu poate fi gol; lungimea maximă este 12;
- parola nu poate fi goală, iar confirmarea trebuie să coincidă;
- `CheckNameClaim` decide (**nou în v2.0**):
  - `Available` → se salvează;
  - `Owned` → „Există deja o salvare pentru „nume”. Ea va fi înlocuită cu partida curentă. Continui?”; *Da* salvează;
  - `Taken` → „Numele „nume” este deja folosit. Dacă salvarea este a ta, introdu parola ei. Altfel, alege alt nume.”; nu se salvează nimic.

Parola se transformă cu `KeywordProtector.HashKeyword`: salt aleator de 16 octeți (`RandomNumberGenerator`) și SHA-256(salt + parola în UTF-8), ambele în hexazecimal. Parola în clar nu se scrie nicăieri. `KeywordProtector.Verify` compară hash-urile cu `CryptographicOperations.FixedTimeEquals`.

Un jucător care a continuat o partidă este deja identificat și nu mai introduce numele la salvare.

### 10.4 Continuarea [M] — nou în v2.0

`ContinueView` listează `LoadContinuable()`. Butonul de continuare cere parola salvării prin `KeywordPrompt` (dacă salvarea are parolă) și o verifică. La parolă corectă, `GameView` pornește cu motorul restaurat din `SavedGame.ToSnapshot()`.

### 10.5 Clasamentul [M]

`HighScoresView` încarcă `LoadLeaderboard()` la deschidere. Fiecare rând: loc, nume, scor, nivel, stare („terminat” cu verde, „salvat” cu gri). Lista goală afișează **Niciun scor încă**. Butonul **Șterge** cere parola înregistrării selectate și confirmarea; înregistrările fără parolă nu pot fi șterse. Butonul **Înapoi** revine la meniu.

### 10.6 Setări [S]

`SettingsRepository` folosește `%AppData%\PentisGame\settings.json`.

- `Load()` întoarce valorile implicite dacă fișierul lipsește sau la o `IOException`; la JSON invalid copiază fișierul în `settings.json.bak` și întoarce valorile implicite; altfel aplică `Clamp()`.
- `Save(settings)` aplică `Clamp()` și scrie fișierul.

`SettingsView` are secțiunile:

- **General:** ecran complet la start, tutorial Demo;
- **Audio:** muzică de fundal și volumul ei, efecte sonore și volumul lor;
- **Partidă nouă:** dimensiunea tablei (10 × 20, 12 × 24, 14 × 28, 16 × 32), umplerea tablei (0%, 25%, 50%, 75%), nivelul de greutate (1–10).

**Salvează** scrie fișierul; **Înapoi** închide fără să scrie. Din meniul de pauză, opțiunile pentru partidă nouă nu pot fi schimbate.

**Neimplementat:** bifa pentru ghost piece, alegerea temei, resetarea la valorile implicite [C], reconfigurarea tastelor [C].

**Criterii de acceptare**

- O partidă salvată, apoi reîncărcată într-o instanță nouă a depozitului, păstrează numele, scorul, nivelul, puțul și parola (ca hash).
- Același nume salvat de două ori lasă o singură înregistrare, cu valorile ultimei salvări.
- Un nume existent nu poate fi salvat cu altă parolă; cu parola lui, salvarea este înlocuită doar după confirmare.
- Ștergerea `clasament.txt` lasă aplicația pornită, cu clasament gol.
- O partidă continuată pornește din aceeași stare în care a fost salvată.
- După repornire, setările sunt cele salvate; valorile din afara domeniului din `settings.json` sunt corectate, iar un fișier corupt nu oprește aplicația.

---

## 11. Sunet [C]

`GameAudio`:

- muzica de fundal `Audio/Effects/unity-bgm.m4a` se redă prin `MediaPlayer`, în buclă, cu volumul din setări; pornește odată cu partida și se oprește la Game Over și la părăsirea partidei;
- efectele `block-fall.mp3` (fixarea piesei), `new-level.mp3` (nivel nou) și `game-over.mp3` se redau prin MCI (`MciPlayer`);
- efectul pentru eliminarea liniilor este generat la pornire (`WavTone`) într-un fișier `.wav` temporar din `%TEMP%`, șters la închidere;
- `ApplySettings` aplică pornirea/oprirea și volumul pentru muzică și efecte.

Fișierele din `Audio/Effects/` sunt copiate la output (`CopyToOutputDirectory = PreserveNewest`).

**Modificat față de v1.0:** v1.0 prevedea fișiere `.wav` redate cu `SoundPlayer`, inclusiv pentru mutare și rotire.

**Criterii de acceptare**

- Cu efectele pornite, fixarea, eliminarea liniilor, nivelul nou și Game Over produc sunetul corespunzător.
- Cu efectele oprite, aceleași acțiuni nu produc sunet; cu muzica oprită, muzica nu pornește.
- Setările audio schimbate din meniul de pauză se aplică la închiderea ecranului de setări, fără repornirea partidei.

---

## 12. Teste și calitate

### 12.1 Teste automate [M]

`dotnet test PentisGame.slnx` rulează 151 de cazuri de test din fișierele din secțiunea 2.4, toate trecute (20.12.2026). Testele de persistență folosesc un director temporar, nu `%AppData%`.

### 12.2 Scenarii manuale [M]

Scenariile T-01…T-16 sunt descrise în SRS, secțiunea 8.2. Separat: o partidă de 15–20 de minute, pauză și reluare repetată, repornire în timpul jocului, comutarea ecranului complet și redimensionarea ferestrei în timpul jocului, salvare și continuare.

### 12.3 Performanță și predare [M]

- Redesenare fluentă la aproximativ 60 de cadre pe secundă pe un calculator cu 4 GB RAM și procesor dual-core.
- Pornirea aplicației, până la meniul desenat, sub 3 secunde.
- Memoria procesului sub 150 MB în timpul unei partide.

Publicarea:

```text
dotnet publish PentisGame.UI -c Release -f net10.0-windows -o publish
```

Varianta implicită este framework-dependent și cere .NET Desktop Runtime 10 pe calculatorul țintă.

**Criterii de acceptare**

- `dotnet test` se termină fără teste eșuate.
- Scenariile manuale sunt bifate, cu rezultatul observat notat.
- `publish` pornește pe un calculator care are Desktop Runtime 10 și nu are SDK-ul instalat.
- Revizuirea confirmă separarea straturilor și lipsa literalilor numerici de joc în afara `GameConstants`.

---

## 13. În afara proiectului

Următoarele nu se implementează și nu blochează acceptarea:

- multiplayer în rețea, conturi online, server;
- mod Sprint, Ultra sau Versus;
- linii de gunoi, replay, două persoane pe aceeași tastatură;
- portare pe Linux sau macOS.

---

## 14. Urmărirea cerințelor

| SRS v2.0 | Implementare |
|---|---|
| FR-01 … FR-04 | `MenuView`, `AboutView` |
| FR-10 … FR-16 | `Board`, `Pentomino`, `PentominoCatalog`, `PieceFactory`, `GameEngine` |
| FR-20 … FR-27 | `GameView.HandleCommandKey`, comenzile din `GameEngine` |
| FR-30 … FR-38 | `Board.ClearRows`, `ScoreManager`, `GameEngine.LockCurrentPiece`, panoul lateral, `BoardRenderer`, `Theme` |
| FR-40 … FR-42 | panoul NEXT și HOLD, `BoardRenderer.DrawPreview`; ghost neimplementat |
| FR-50 … FR-54 | `PauseMenuOverlay`, `GameView`, `MainForm.SetFullscreen` |
| FR-60 … FR-68 | `GameSaveRepository`, `SavedGame`, `KeywordProtector`, `NameEntryView`, `ContinueView`, `HighScoresView` |
| FR-70 … FR-73 | `GameSettings`, `SettingsRepository`, `SettingsView` |
| FR-80, FR-81 | `GameAudio`, `MciPlayer`, `WavTone` |
| FR-90 … FR-93 | `Board` (dimensiuni), `StartingBoardSeeder`, `DemoDirector`, `ScoreManager.Reset` |
| NFR-01 … NFR-04 | secțiunea 12.3 |
| NFR-05, NFR-06 | tratarea erorilor în `GameSaveRepository` și `SettingsRepository` |
| NFR-10 … NFR-13 | `.editorconfig`, `Directory.Build.props`, documentația XML, `GameConstants`, `Core` fără Windows Forms |
| NFR-14 … NFR-16 | Windows 10/11, `%AppData%\PentisGame`, `KeywordProtector` |
