# Specificația Cerințelor Software (SRS)
## Joc PENTIS — C# / .NET 10 / Windows Forms

| | |
|---|---|
| **Versiune document** | 2.0 |
| **Data** | 20.12.2026 |
| **Versiunea anterioară** | 1.0 din 11.11.2026 (vezi secțiunea 11.2) |
| **Echipa** | 3 membri (vezi secțiunea 9) |
| **Tehnologii** | C# 14, .NET 10, Windows Forms (GDI+) |
| **Stare** | Actualizat după implementare |

---

## 0. Despre această versiune

Versiunea 1.0 a fost scrisă la începutul proiectului și descria jocul planificat. În timpul implementării, echipa a schimbat unele reguli (scorul, nivelurile, salvarea) și a adăugat funcții care nu erau în plan (dimensiunea puțului, umplerea inițială, salvarea partidelor cu parolă, tutorialul Demo, ecranul complet).

Versiunea 2.0 descrie aplicația **așa cum este implementată**. Fiecare cerință are o coloană **Stare**:

| Stare | Semnificație |
|---|---|
| **Implementat** | cerința din v1.0 funcționează ca în descriere |
| **Modificat** | cerința există, dar funcționează altfel decât în v1.0; descrierea de aici este cea valabilă |
| **Nou** | cerință adăugată în v2.0, nu exista în v1.0 |
| **Neimplementat** | cerința din v1.0 nu a fost realizată; rămâne ca extensie posibilă |

Prioritățile rămân cele din v1.0: **M** = obligatoriu (Must), **S** = recomandat (Should), **C** = opțional (Could). Cerințele noi au primit o prioritate după importanța lor în aplicația finală.

---

## 1. Introducere

### 1.1 Scopul documentului
Acest document descrie cerințele funcționale și nefuncționale ale aplicației **PENTIS**, un joc desktop pentru Windows. Servește drept referință comună pentru echipă la implementare, testare și predare și drept bază pentru documentația proiectului.

### 1.2 Domeniul de aplicare
Aplicația este un joc single-player de tip PENTIS: piese geometrice formate din cinci pătrate (pentomino) cad într-un puț de joc, iar jucătorul le deplasează și le rotește pentru a completa linii orizontale, care dispar și aduc puncte. Jocul se termină când o piesă nouă nu mai are loc în puț.

Aplicația **nu** include: multiplayer în rețea, conturi online, server sau portare pe alte platforme.

### 1.3 Definiții, acronime și abrevieri

| Termen | Semnificație |
|---|---|
| SRS | Software Requirements Specification (Specificația Cerințelor Software) |
| Pentomino | Piesă formată din **5** pătrate unite; există 12 tipuri: F, I, L, N, P, T, U, V, W, X, Y, Z |
| Puț (board) | Grila de joc; implicit 10 coloane × 20 rânduri vizibile, configurabilă până la 16 × 32 |
| Rânduri ascunse | 5 rânduri deasupra zonei vizibile, în care apar piesele noi |
| Linie completă | Rând în care toate celulele sunt ocupate |
| Pentis | Eliminarea simultană a 5 linii |
| Hard drop | Căderea instantanee a piesei până la bază, urmată de fixare |
| Soft drop | Coborârea piesei cu câte o celulă la apăsarea tastei ↓ |
| Hold | Păstrarea piesei curente pentru mai târziu |
| Ghost piece | Umbra piesei curente, arătând unde va ateriza |
| Wall kick | Deplasarea laterală automată a piesei când rotirea pe loc este blocată |
| Tick | Un pas al buclei de joc (aproximativ 16 ms) |
| Gravitație pe piese | După eliminarea liniilor, fiecare piesă rămasă cade ca un întreg în golurile de sub ea |
| GDI+ | Biblioteca grafică 2D folosită de Windows Forms |

### 1.4 Referințe
- Documentația Microsoft pentru .NET 10 și Windows Forms
- IEEE Std 830-1998 (structura documentului SRS)
- `Pentis_specs.md` — specificațiile de implementare ale proiectului
- `Taskuri_Pentis.md` — backlog-ul de taskuri al echipei

### 1.5 Structura documentului
Secțiunea 2 oferă o privire de ansamblu; secțiunea 3 listează cerințele funcționale; secțiunea 4 interfețele; secțiunea 5 cerințele nefuncționale; secțiunile 6–8 arhitectura, datele și testarea; secțiunea 9 organizarea echipei; secțiunea 10 extensiile posibile; secțiunea 11 anexele și istoricul versiunilor.

---

## 2. Descriere generală

### 2.1 Perspectiva produsului
Aplicație desktop autonomă, rulată local, fără server. Starea persistentă (partidele salvate, clasamentul și setările) se păstrează în fișiere locale, în `%AppData%\PentisGame\`.

### 2.2 Funcțiile principale ale produsului
1. Joc PENTIS cu cele 12 tipuri de pentomino.
2. Sistem de scor, 10 niveluri de dificultate și viteză progresivă.
3. Previzualizarea piesei următoare și funcția Hold.
4. Pauză, repornire și ieșire, cu meniu de pauză.
5. Salvarea partidei sub un nume protejat cu parolă și continuarea ei mai târziu.
6. Clasament local cu partidele terminate și cele salvate.
7. Setări: audio, ecran complet, tutorial, dimensiunea puțului, umplerea inițială, nivelul de start.
8. Tutorial Demo la începutul partidei.

### 2.3 Clase de utilizatori

| Utilizator | Descriere | Cerințe speciale |
|---|---|---|
| Jucător ocazional | Persoană care joacă pentru distracție | Reguli simple, comenzi intuitive, tutorial |
| Jucător avansat | Urmărește scoruri mari | Control precis, răspuns rapid la taste, dificultate reglabilă |
| Evaluator / profesor | Verifică proiectul | Cod clar, documentație, funcționalitate completă |

### 2.4 Mediul de operare
- Windows 10 / 11 (64-bit)
- .NET Desktop Runtime 10
- Rezoluție minimă: 1024×768

### 2.5 Constrângeri de proiectare și implementare
- Limbaj: C# 14; framework: .NET 10; interfață: Windows Forms; fără motoare de joc externe.
- Randarea se face prin GDI+ (`Graphics`, `Paint`) cu **double buffering** activat.
- Logica jocului este separată de interfață: proiectul `PentisGame.Core` nu depinde de Windows Forms.
- Controlul versiunilor: Git, cu repository pe GitHub.
- **Abatere de la v1.0:** v1.0 interzicea WPF. Proiectul UI activează `UseWPF` doar pentru clasa `System.Windows.Media.MediaPlayer`, folosită la redarea muzicii de fundal în buclă și cu volum reglabil. Interfața rămâne integral Windows Forms.

### 2.6 Presupuneri și dependențe
- Utilizatorul are tastatură funcțională.
- Nu se folosesc biblioteci externe în afara celor incluse în .NET; testele folosesc xUnit.
- Efectele sonore se redau prin API-ul Windows MCI (`winmm.dll`), disponibil pe Windows 10/11.

---

## 3. Cerințe funcționale

### 3.1 Meniul principal

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-01 | La pornire aplicația afișează un meniu cu: *Joc nou*, *Continuă* (doar dacă există partide salvate neterminate), *Clasament*, *Setări*, *Despre*, *Ieșire*. | M | Modificat |
| FR-02 | Meniul poate fi navigat cu mouse-ul și cu tastatura (săgeți + Enter). | S | Neimplementat (navigarea cu tastatura se face doar prin Tab + Enter) |
| FR-03 | Opțiunea *Ieșire* cere confirmare dacă există un joc în desfășurare. | S | Modificat: meniul nu poate fi deschis în timpul unei partide; la părăsirea partidei jocul oferă salvarea (FR-64) |
| FR-04 | Ecranul *Despre* afișează numele jocului, regulile de joc și tastele. | C | Implementat |

### 3.2 Puțul de joc și piesele

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-10 | Puțul are implicit 10 coloane și 20 de rânduri vizibile, plus 5 rânduri ascunse deasupra pentru apariția pieselor. Dimensiunea poate fi schimbată din setări (FR-90). | M | Implementat |
| FR-11 | Există 12 tipuri de piese: F, I, L, N, P, T, U, V, W, X, Y, Z, fiecare cu o culoare distinctă. | M | Implementat |
| FR-12 | Piesele noi apar centrat pe orizontală, în rândurile ascunse. | M | Implementat |
| FR-13 | Piesele sunt generate prin sistemul **12-bag**: se amestecă cele 12 piese (Fisher–Yates), se extrag pe rând, apoi se generează un sac nou. | S | Implementat |
| FR-14 | Piesa curentă cade automat cu un pas după intervalul nivelului curent (FR-34). | M | Implementat |
| FR-15 | Când piesa nu mai poate coborî, se fixează în puț, iar o nouă piesă apare. | M | Implementat |
| FR-16 | Dacă piesa nouă nu poate fi plasată, jocul se încheie (Game Over). | M | Implementat |

### 3.3 Controlul piesei

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-20 | Mutare stânga/dreapta cu săgețile ← → (prima repetare după 170 ms, apoi la fiecare 50 ms, cât timp tasta e apăsată). | M | Implementat |
| FR-21 | Rotire în sens orar cu ↑ sau X; rotire antiorară cu Z. O tastă ținută apăsată produce o singură rotire. | M | Implementat |
| FR-22 | Soft drop cu ↓: coborâre cu o celulă, repetată cât timp tasta e apăsată. Punctajul este descris la FR-37. | M | Modificat (punctaj) |
| FR-23 | Hard drop cu Spațiu: căderea instantanee și fixarea piesei. Punctajul este descris la FR-37. | S | Modificat (punctaj) |
| FR-24 | Mutările și rotațiile care ar produce coliziune cu pereții sau cu piesele fixate sunt refuzate. | M | Implementat |
| FR-25 | Rotirea are *wall kick*: dacă rotirea pe loc e blocată, se încearcă deplasările (−1,0), (+1,0), (−2,0), (+2,0), (0,−1), în această ordine. | S | Implementat |
| FR-26 | Funcția **Hold** (tasta C sau Shift): piesa curentă se păstrează și se înlocuiește cu piesa reținută sau cu următoarea din sac; permisă o singură dată până la următoarea fixare. | S | Implementat |
| FR-27 | Tastele pot fi reconfigurate din Setări. | C | Neimplementat |

### 3.4 Eliminarea liniilor, scor și niveluri

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-30 | Liniile complete sunt eliminate, iar conținutul de deasupra coboară. După coborâre, fiecare piesă fixată cade ca un întreg cât îi permite spațiul de dedesubt (gravitație pe piese). | M | Modificat |
| FR-31 | Se pot elimina simultan 1, 2, 3, 4 sau 5 linii (5 linii = Pentis). | M | Implementat |
| FR-32 | Eliminarea liniilor aduce: 1 linie = 100 × nivel, 2 = 300 × nivel, 3 = 500 × nivel, 4 = 800 × nivel, 5 = 1200 × nivel, unde nivelul este cel de dinaintea eliminării. | M | Implementat |
| FR-33 | Nivelul crește în funcție de **scor**, nu de numărul de linii. Pragul pentru trecerea de la nivelul L la L+1 este `round(600 × 1,4^(L−1))` puncte, socotit de la nivelul de start. Nivelul maxim este 10. | M | Modificat |
| FR-34 | Viteza de cădere crește exponențial cu nivelul: intervalul este `round(800 / g^(L−1))` ms, cu g = 8^(1/9) ≈ 1,26, de la 800 ms la nivelul 1 până la 100 ms la nivelul 10 (tabelul din 11.1). | M | Modificat |
| FR-35 | Pe ecran se afișează permanent: scorul (6 cifre), nivelul, punctele rămase până la nivelul următor („MAX” la nivelul 10), numărul de linii și dimensiunea puțului. | M | Modificat (informații suplimentare) |
| FR-36 | Eliminarea liniilor este însoțită de o animație de aproximativ 380 ms, timp în care piesa nu poate fi mișcată. | C | Modificat (durata: 380 ms în loc de 200 ms) |
| FR-37 | Fiecare piesă fixată aduce 10 puncte. În plus, o singură dată la fixare: +2 puncte dacă piesa a fost fixată prin hard drop sau +1 punct dacă jucătorul a mutat-o cu săgețile (←, →, ↓). | M | Nou |
| FR-38 | La trecerea la un nivel nou se afișează o animație de tranziție (aproximativ 700 ms), iar culorile fundalului se schimbă după nivel (10 nuanțe, câte una pe nivel). | C | Nou |

### 3.5 Previzualizare, ghost piece

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-40 | Un panou lateral arată următoarea piesă. | M | Implementat (o singură piesă) |
| FR-41 | Un panou lateral arată piesa din Hold, estompată cât timp Hold nu este permis. | S | Implementat |
| FR-42 | **Ghost piece**: umbra piesei curente în poziția de aterizare; activabilă din Setări. | S | Neimplementat: motorul calculează poziția de aterizare (`GetDropPosition`), iar setarea `GhostEnabled` există în model, dar umbra nu este desenată și setarea nu apare în ecranul de setări |

### 3.6 Stările jocului

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-50 | Tasta P / Esc pune jocul pe pauză și deschide meniul de pauză (*Continuă*, *Setări*, *Ieșire*); P / Esc reia jocul. | M | Modificat (meniu de pauză în loc de mesaj simplu) |
| FR-51 | La Game Over se afișează textul „JOC TERMINAT”, scorul final și nivelul; Esc duce la meniu (cu oferta de salvare), R repornește partida. | M | Modificat (taste în loc de butoane) |
| FR-52 | Tasta R repornește jocul în orice moment, cu confirmare. | S | Implementat |
| FR-53 | Jocul se pune automat pe pauză când fereastra pierde focusul. | C | Neimplementat |
| FR-54 | F11 comută ecranul complet în orice moment; setarea „Ecran complet la start” pornește aplicația direct pe tot ecranul. | C | Nou |

### 3.7 Salvare, continuare și clasament

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-60 | Clasamentul afișează cel mult 30 de înregistrări (partide terminate și partide salvate neterminate), cu nume, scor, nivel și stare. Fiecare nume are o singură înregistrare. | M | Modificat (v1.0: top 10 scoruri) |
| FR-61 | Numele jucătorului are cel mult 12 caractere; spațiile de la capete se elimină, iar caracterele `|` și de linie nouă sunt eliminate. Numele gol nu poate fi salvat. | M | Implementat |
| FR-62 | Partidele se salvează în fișierul text `%AppData%\PentisGame\clasament.txt`, câte o linie pe partidă, cu câmpuri separate prin `|` (formatul din 7.2), și se încarcă la deschiderea ecranelor. | M | Modificat (v1.0: `highscores.json`) |
| FR-63 | Ecranul *Clasament* afișează lista sortată descrescător după scor, apoi după nivel, apoi alfabetic; partidele terminate apar cu verde, cele neterminate cu gri. Lista goală afișează „Niciun scor încă”. | M | Modificat |
| FR-64 | La părăsirea partidei (Esc după Game Over sau *Ieșire* din meniul de pauză) jocul întreabă dacă jucătorul vrea să salveze: *Da* / *Nu* / *Anulează*. Pentru o partidă terminată, *Nu* șterge înregistrarea existentă a jucătorului. | M | Nou |
| FR-65 | La prima salvare a unei partide, jucătorul introduce un nume și o parolă (cu confirmare). Parola nu este stocată în clar: se păstrează un salt aleator de 16 octeți și hash-ul SHA-256(salt + parolă). | M | Nou |
| FR-66 | Un nume deja existent poate fi folosit doar cu parola salvării respective. Cu parola corectă, jocul cere confirmarea înlocuirii salvării vechi; cu parolă greșită, salvarea este refuzată cu mesajul că numele este deja folosit. | M | Nou |
| FR-67 | Opțiunea *Continuă* listează partidele neterminate, de la cea mai recentă. Continuarea cere parola salvării (dacă salvarea are parolă), iar partida se reia exact din starea salvată (puț, piesa curentă, Hold, sacul de piese, scor). | M | Nou |
| FR-68 | O înregistrare poate fi ștearsă din *Clasament* doar după introducerea parolei ei și confirmare. | S | Nou |

### 3.8 Setări

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-70 | Setări disponibile: ecran complet la start, tutorial Demo, muzică pornit/oprit și volum (0–100), efecte sonore pornit/oprit și volum (0–100), dimensiunea puțului, umplerea inițială, nivelul de start (1–10). | S | Modificat (fără ghost și temă; cu opțiuni noi) |
| FR-71 | Setările se salvează în `%AppData%\PentisGame\settings.json` la apăsarea butonului *Salvează* și se aplică la următoarea pornire; *Înapoi* închide ecranul fără salvare. | S | Implementat |
| FR-72 | Este disponibilă opțiunea *Resetare la valorile implicite*. | C | Neimplementat |
| FR-73 | Setările se pot deschide și din meniul de pauză. În timpul partidei se pot schimba doar audio și ecranul complet; dimensiunea puțului, umplerea și nivelul de start se aplică la următorul *Joc nou*. | S | Nou |

### 3.9 Sunet

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-80 | Efecte sonore pentru: fixarea piesei, eliminarea liniilor, nivel nou și Game Over. | C | Modificat (fără sunet la mutare și rotire) |
| FR-81 | Muzică de fundal în buclă, cu volum reglabil și posibilitate de dezactivare; se oprește la Game Over. | C | Implementat |

### 3.10 Funcții adăugate în v2.0

| ID | Cerință | Prior. | Stare |
|---|---|---|---|
| FR-90 | Dimensiunea puțului se alege din setări dintre: 10 × 20 (minim), 12 × 24, 14 × 28, 16 × 32 (maxim). | C | Nou |
| FR-91 | Umplerea inițială a puțului: la *Joc nou*, partea de jos a puțului poate fi umplută cu piese până la 0%, 25%, 50% sau 75% din înălțimea vizibilă (cu o toleranță de aproximativ 5%). | C | Nou |
| FR-92 | Tutorial Demo: dacă este activat, la începutul partidei rulează o demonstrație automată a comenzilor și a completării unei linii. Enter sau Spațiu o închide și pornește partida; Esc revine la meniu. | C | Nou |
| FR-93 | Nivelul de start (1–10) stabilește viteza inițială; progresul pe scor pornește de la acest nivel. | S | Nou (în v1.0 era doar o setare) |

---

## 4. Cerințe de interfață externă

### 4.1 Interfața cu utilizatorul

Aplicația folosește **o singură fereastră** (`MainForm`), în care ecranele (meniu, joc, continuare, clasament, setări, despre) se înlocuiesc unul pe altul. Peste ecranul de joc apar straturi suprapuse pentru pauză, setări și introducerea numelui. Ferestrele modale de tip `MessageBox` se folosesc doar pentru confirmări și erori.

**Abatere de la v1.0:** v1.0 prevedea formulare secundare modale (`ShowDialog`) și o fereastră de joc de dimensiune fixă. Varianta cu o singură fereastră permite ecranul complet și redimensionarea, cu recalcularea dispunerii puțului și a panoului.

Ecranul de joc:

```
+-------------------------------------------------+
|  +-----------------+   +---------------------+  |
|  |                 |   | PENTIS              |  |
|  |                 |   | PIESA URMĂTOARE     |  |
|  |     PUȚUL       |   | REZERVĂ (hold)      |  |
|  |  10x20 ... 16x32|   | SCOR      000000    |  |
|  |                 |   | NIVEL     1         |  |
|  |                 |   | PUNCTE RĂMASE 600   |  |
|  |                 |   | LINII     0         |  |
|  +-----------------+   | 10×20               |  |
|                        +---------------------+  |
+-------------------------------------------------+
```

- Fereastra pornește la aproximativ 3/4 din lățimea și 4/5 din înălțimea ecranului (minimum 560 × 520 px) și poate fi redimensionată.
- Latura celulei se calculează din spațiul disponibil, astfel încât puțul să încapă întreg și celulele să rămână pătrate (v1.0 prevedea celule fixe de 30 px).
- Fiecare dintre cele 12 piese are o culoare distinctă (tabelul din 7.1).
- Tema este întunecată, cu grilă discretă; nuanța fundalului se schimbă cu nivelul.
- Toate textele interfeței sunt în limba română (inclusiv meniul de pauză: *PAUZĂ*, *Continuă*, *Setări*, *Ieșire*, și etichetele *PIESA URMĂTOARE*, *REZERVĂ*, *JOC TERMINAT*).

### 4.2 Interfețe hardware
Tastatură (obligatoriu). Mouse pentru meniuri. Ieșire audio (opțional).

### 4.3 Interfețe software
- .NET Desktop Runtime 10.
- Sistemul de fișiere local: `clasament.txt` și `settings.json` în `%AppData%\PentisGame\`.
- `System.Text.Json` cu generator de surse (`AppJsonContext`) pentru setări.
- `System.Security.Cryptography` (SHA-256, `RandomNumberGenerator`) pentru parole.
- `System.Windows.Media.MediaPlayer` pentru muzică și Windows MCI (`winmm.dll`) pentru efectele sonore.

### 4.4 Interfețe de comunicații
Nu există comunicare în rețea.

### 4.5 Comenzi de la tastatură

| Acțiune | Tastă |
|---|---|
| Stânga / Dreapta | ← / → |
| Rotire orară | ↑ sau X |
| Rotire antiorară | Z |
| Soft drop | ↓ |
| Hard drop | Spațiu |
| Hold | C sau Shift |
| Pauză / reluare | P sau Esc |
| Repornire | R (cu confirmare) |
| Ecran complet | F11 |
| Închiderea tutorialului Demo | Enter sau Spațiu |
| Ieșire din Game Over la meniu | Esc |

---

## 5. Cerințe nefuncționale

| ID | Cerință | Stare |
|---|---|---|
| **5.1 Performanță** | | |
| NFR-01 | Jocul rulează fluent, cu redesenare la aproximativ 60 de cadre pe secundă (timer de 16 ms), pe un calculator cu 4 GB RAM și procesor dual-core. | De verificat la testarea manuală |
| NFR-02 | Latența între apăsarea unei taste și reacția vizibilă a piesei este sub 50 ms. | Implementat (mutarea se aplică imediat la apăsare) |
| NFR-03 | Aplicația pornește în mai puțin de 3 secunde. | De verificat |
| NFR-04 | Consumul de memorie rămâne sub 150 MB. | De verificat |
| **5.2 Fiabilitate** | | |
| NFR-05 | Aplicația nu se închide neașteptat; erorile de citire și scriere a fișierelor sunt tratate cu valori implicite sau cu un mesaj. | Parțial: sunt tratate erorile `IOException`; o eroare de acces la fișier (`UnauthorizedAccessException`) nu este tratată |
| NFR-06 | La un fișier de setări corupt, aplicația păstrează o copie `.bak` și continuă cu valorile implicite. Liniile invalide din `clasament.txt` sunt ignorate. | Implementat |
| **5.3 Utilizabilitate** | | |
| NFR-07 | Un utilizator nou înțelege comenzile în cel mult 1 minut, din tutorialul Demo sau din ecranul *Despre*. | Implementat |
| NFR-08 | Interfața este lizibilă: contrast suficient, font de cel puțin 12 pt. | Implementat |
| NFR-09 | Textele interfeței sunt în limba română. | Implementat |
| **5.4 Mentenabilitate** | | |
| NFR-10 | Codul respectă convențiile C# (PascalCase pentru tipuri și membri publici, camelCase pentru variabile locale), impuse prin `.editorconfig`. | Implementat |
| NFR-11 | Logica jocului nu depinde de clase Windows Forms și este testabilă izolat. | Implementat |
| NFR-12 | Tipurile și metodele publice sunt comentate cu documentație XML. | Parțial (unele proprietăți din `GameSnapshot` și `SavedGame` nu au comentarii) |
| NFR-13 | Valorile constante (dimensiuni, viteze, scoruri) sunt definite într-un singur loc, `GameConstants`. | Implementat |
| **5.5 Portabilitate** | | |
| NFR-14 | Rulează pe Windows 10/11. Nu se garantează funcționarea pe Linux/macOS. | Implementat |
| **5.6 Securitate** | | |
| NFR-15 | Aplicația nu cere privilegii de administrator și își păstrează datele în `%AppData%\PentisGame\`. | Implementat (efectul sonor de eliminare a liniilor este generat la pornire într-un fișier temporar din `%TEMP%`) |
| NFR-16 | Parolele nu sunt stocate în clar; verificarea se face în timp constant (`CryptographicOperations.FixedTimeEquals`). | Nou, implementat |

---

## 6. Arhitectura sistemului

### 6.1 Structura pe straturi

```
+-----------------------------------------------------------+
| Prezentare (PentisGame.UI — Windows Forms)                |
|  MainForm, MenuView, GameView, ContinueView,              |
|  HighScoresView, SettingsView, AboutView, NameEntryView,  |
|  PauseMenuOverlay, BoardRenderer, Theme, GameAudio,       |
|  DemoDirector                                             |
+-----------------------------------------------------------+
| Date / Persistență (PentisGame.Data)                      |
|  GameSaveRepository, SettingsRepository,                  |
|  KeywordProtector, Models (SavedGame, GameSettings)       |
+-----------------------------------------------------------+
| Logica jocului (PentisGame.Core)                          |
|  GameEngine, Board, Pentomino, PentominoCatalog,          |
|  PieceFactory, ScoreManager, StartingBoardSeeder,         |
|  GameSnapshot, GameConstants                              |
+-----------------------------------------------------------+
```

Dependențele dintre proiecte: `UI` → `Core`, `Data`; `Data` → `Core`; `Tests` → `Core`, `Data`. `Core` nu depinde de niciun alt proiect.

### 6.2 Structura soluției

```
PentisGame.slnx
├── PentisGame.Core/        (bibliotecă: logica jocului)
│   ├── GameConstants.cs, GameState.cs, GameSnapshot.cs
│   ├── PentominoType.cs, PentominoCatalog.cs, Pentomino.cs
│   ├── Board.cs, PieceFactory.cs, ScoreManager.cs
│   ├── StartingBoardSeeder.cs
│   └── GameEngine.cs
├── PentisGame.Data/        (persistență)
│   ├── GameSaveRepository.cs, SettingsRepository.cs
│   ├── KeywordProtector.cs, NameClaimResult.cs, AppJsonContext.cs
│   └── Models/ (SavedGame.cs, GameSettings.cs)
├── PentisGame.UI/          (Windows Forms, proiectul de pornire)
│   ├── Program.cs
│   ├── Forms/ (MainForm, IAppHost, MenuView, GameView, ContinueView,
│   │           HighScoresView, SettingsView, AboutView, NameEntryView,
│   │           KeywordPrompt, PauseMenuOverlay, DarkVolumeSlider)
│   ├── Rendering/ (BoardRenderer.cs, Theme.cs)
│   ├── Audio/ (GameAudio.cs, MciPlayer.cs, WavTone.cs, Effects/)
│   └── Demo/DemoDirector.cs
└── PentisGame.Tests/       (teste unitare xUnit)
```

### 6.3 Clasele principale

| Clasă | Responsabilitate |
|---|---|
| `GameConstants` | Toate valorile numerice ale jocului |
| `Pentomino` | Tipul, forma (matrice), rotația și poziția piesei; `Move`, `RotateClockwise`, `RotateCounterClockwise`, `Clone`, `GetCells` |
| `PentominoCatalog` | Formele la rotația 0 și identificatorii de culoare |
| `Board` | Grila puțului; coliziuni, fixare, detectarea și eliminarea liniilor, gravitația pe piese, export/import pentru salvare |
| `PieceFactory` | Generatorul 12-bag; previzualizarea pieselor următoare; salvarea și restaurarea sacului |
| `ScoreManager` | Scor, nivel calculat din scor, linii, intervalul de cădere |
| `StartingBoardSeeder` | Umplerea inițială a puțului |
| `GameEngine` | Stările partidei, gravitația, comenzile, Hold, animația liniilor, evenimentele, salvarea/restaurarea stării (`GameSnapshot`) |
| `GameSaveRepository` | Citirea și scrierea `clasament.txt`; verificarea dreptului asupra unui nume |
| `SettingsRepository` | Citirea și scrierea `settings.json` |
| `KeywordProtector` | Hash cu salt și verificarea parolelor |
| `MainForm` | Fereastra unică; navigarea între ecrane și ecranul complet (`IAppHost`) |
| `GameView` | Bucla de joc (timer), tastatura, panoul lateral, straturile de pauză, salvare și nume |
| `BoardRenderer` | Desenarea puțului, a pieselor și a animației de eliminare |
| `GameAudio` | Muzica de fundal și efectele sonore |
| `DemoDirector` | Scenariul tutorialului Demo |

### 6.4 Evenimente (decuplare Core ↔ UI)
`GameEngine` expune evenimentele: `PieceLocking`, `PieceLocked`, `LinesCleared(int)`, `ScoreChanged`, `LevelChanged`, `GameOver`, `StateChanged`. UI-ul se abonează la ele și reacționează prin redesenare, sunete și animații. Motorul nu apelează metode din interfață.

### 6.5 Bucla jocului
- Un `System.Windows.Forms.Timer` cu intervalul de 16 ms.
- La fiecare tick se măsoară timpul real (`Stopwatch.GetTimestamp`, `Stopwatch.GetElapsedTime`), se tratează tastele ținute apăsate și se apelează `GameEngine.Update(elapsedMs)`.
- Motorul acumulează timpul și coboară piesa când acumulatorul depășește intervalul nivelului curent.
- Desenarea se face în `OnPaint`, cu double buffering.

### 6.6 Diagrama de stări a jocului

```
[Meniu] --Joc nou--> [Demo]* --Enter/Spațiu--> [Joc activ]
[Meniu] --Continuă + parolă--> [Joc activ]
[Joc activ] --P/Esc--> [Pauză] --P/Esc/Continuă--> [Joc activ]
[Pauză] --Ieșire--> [Oferta de salvare] --> [Meniu]
[Joc activ] --piesă imposibil de plasat--> [Game Over]
[Game Over] --R--> [Joc activ]
[Game Over] --Esc--> [Oferta de salvare] --> [Meniu]

* doar dacă tutorialul Demo este activat
```

---

## 7. Modelul datelor

### 7.1 Piesele (forme de bază, rotația 0)

`#` este celulă ocupată. Fiecare formă are exact 5 celule ocupate. Rotația orară se obține prin transpunere urmată de inversarea fiecărui rând.

```
F (3×3)  I (5×5)      L (4×4)  N (4×4)  P (3×3)  T (3×3)
.##      .....        #...     .#..     ##.      ###
##.      #####        #...     .#..     ##.      .#.
.#.      .....        #...     ##..     #..      .#.
         .....        ##..     #...
         .....

U (3×3)  V (3×3)  W (3×3)  X (3×3)  Y (4×4)  Z (3×3)
#.#      #..      #..      .#.      .#..     ##.
###      #..      ##.      ###      ##..     .#.
...      ###      .##      .#.      .#..     .##
                                    .#..
```

| Tip | Id în grilă | Culoare |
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

În grilă, `0` înseamnă celulă liberă.

### 7.2 Fișierul `clasament.txt`

Fișier text UTF-8. Liniile care încep cu `#` sunt comentarii. Fiecare partidă ocupă o linie, cu 16 câmpuri separate prin `|`:

```
Name|Score|Level|Lines|StartLevel|Finished|W|H|Cells|Current|Hold|CanHold|Bag|SavedAt|KeywordSalt|KeywordHash
```

| Câmp | Conținut |
|---|---|
| `Name` | numele jucătorului (cel mult 12 caractere) |
| `Score`, `Level`, `Lines`, `StartLevel` | scorul, nivelul, liniile eliminate, nivelul de start |
| `Finished` | `1` = partidă terminată, `0` = poate fi continuată |
| `W`, `H` | dimensiunea puțului |
| `Cells` | toate celulele puțului, pe rânduri, separate prin virgulă |
| `Current` | piesa curentă, ca `Tip:X:Y:Rotație`, sau `-` |
| `Hold`, `CanHold` | piesa reținută (sau `-`) și dacă Hold este permis |
| `Bag` | tipurile rămase în sac, separate prin virgulă |
| `SavedAt` | data salvării, ISO 8601 |
| `KeywordSalt`, `KeywordHash` | saltul și hash-ul parolei, în hexazecimal (sau `-`) |

### 7.3 Fișierul `settings.json`

```json
{
  "musicEnabled": true,
  "musicVolume": 45,
  "sfxEnabled": true,
  "sfxVolume": 100,
  "ghostEnabled": true,
  "startLevel": 1,
  "boardFillPercent": 0,
  "theme": "dark",
  "boardWidth": 10,
  "boardHeight": 20,
  "fullscreen": false,
  "demoEnabled": true
}
```

La încărcare, valorile din afara domeniului sunt corectate: nivelul de start în 1–10, volumele în 0–100, umplerea la una dintre valorile 0, 25, 50, 75, dimensiunea puțului între 10 × 20 și 16 × 32. Câmpurile `ghostEnabled` și `theme` sunt păstrate în fișier, dar nu sunt folosite de interfață.

---

## 8. Verificare și validare

### 8.1 Teste unitare
Proiectul `PentisGame.Tests` (xUnit) conține 151 de cazuri de test, toate trecute, pentru:
- piesele: forme, rotații (patru rotații readuc forma inițială), celule, clonare;
- puțul: limite, coliziuni, fixare, dimensiuni configurabile;
- eliminarea a 1–5 linii, linii neadiacente și gravitația pe piese;
- scorul: punctele pentru linii și plasare, pragurile de nivel, intervalul de cădere;
- generatorul 12-bag: fiecare sac conține toate cele 12 tipuri, secvență reproductibilă cu seed fix;
- motorul: gravitație, fixare, Game Over, Hold, hard drop, salvarea și restaurarea stării;
- umplerea inițială a puțului;
- persistența: salvarea și reîncărcarea partidelor și a setărilor, fișiere corupte, protejarea numelor cu parolă;
- hash-ul și verificarea parolelor.

Testele de persistență folosesc un director temporar, nu `%AppData%`.

### 8.2 Teste manuale

| ID | Scenariu | Rezultat așteptat |
|---|---|---|
| T-01 | Pornire aplicație | Se afișează meniul principal |
| T-02 | Joc nou, apăsare ← la marginea puțului | Piesa nu iese din puț |
| T-03 | Completarea unei linii la nivelul 1 | Linia dispare; scorul crește cu 100, plus punctele de plasare (FR-37) |
| T-04 | Completarea a 4 linii odată | Scorul crește cu 800 × nivel, plus punctele de plasare |
| T-05 | P în timpul jocului, apoi P din nou | Apare meniul de pauză; jocul se reia din aceeași poziție |
| T-06 | Umplerea puțului | Apare „JOC TERMINAT” cu scorul final și nivelul |
| T-07 | Esc după Game Over, *Da* la salvare, nume și parolă | Partida apare în clasament ca terminată |
| T-08 | Ștergerea `clasament.txt`, pornire din nou | Aplicația pornește fără eroare, clasamentul este gol |
| T-09 | Hard drop | Piesa aterizează și se fixează instant; +10 +2 puncte |
| T-10 | Hold de două ori consecutiv | A doua comandă este ignorată |
| T-11 | Salvare cu un nume existent și parolă greșită | Salvarea este refuzată: „Numele este deja folosit” |
| T-12 | Salvare cu un nume existent și parola corectă | Se cere confirmarea înlocuirii; după *Da*, salvarea veche este înlocuită |
| T-13 | Ieșire din pauză, salvare, apoi *Continuă* cu parola | Partida se reia exact din starea salvată |
| T-14 | *Continuă* cu parolă greșită | Mesajul „Parolă greșită”; partida nu se deschide |
| T-15 | Umplere 50% în setări, apoi Joc nou | Jumătatea de jos a puțului este ocupată, fără linii complete |
| T-16 | F11 în timpul jocului | Fereastra trece pe ecran complet și înapoi; jocul continuă corect |

### 8.3 Criterii de acceptare
Aplicația este acceptată dacă toate cerințele de prioritate **M** sunt implementate și testate, testele automate trec, iar scenariile T-01…T-16 dau rezultatul așteptat.

---

## 9. Organizarea echipei și planificare

### 9.1 Roluri

| Membru | Rol | Responsabilități principale |
|---|---|---|
| **Membru 1** | Logica jocului (Core) | `Board`, `Pentomino`, `PieceFactory`, `GameEngine`, `ScoreManager`, teste unitare |
| **Membru 2** | Interfața grafică (UI) | ecranele aplicației, `GameView`, `BoardRenderer`, desenare, animații, tastatură |
| **Membru 3** | Date, setări, integrare | `GameSaveRepository`, `SettingsRepository`, ecranele de setări și clasament, sunet, documentație, testare |

Toți membrii participă la revizuirea codului prin pull request-uri și la testarea finală.

### 9.2 Desfășurarea efectivă

| Perioada | Rezultat |
|---|---|
| 11.11.2026 | Soluția .NET 10, structura proiectelor, piesele și culorile |
| 18.11.2026 | Motorul jocului, puțul jucabil, primele elemente vizuale și pornirea partidei |
| 02.12.2026 | Standardizarea regulilor de joc |
| 06.12.2026 | Elemente vizuale, tutorialul Demo, muzică, efecte sonore și setări de volum |
| 07.12.2026 | Numele și parola cerute doar la salvare |
| 10.12.2026 | Gravitația pe piese după eliminarea liniilor |
| 20.12.2026 | Protejarea numelor existente cu parola lor; actualizarea documentației (v2.0) |

### 9.3 Fluxul de lucru Git
- Ramura `main` conține versiunea stabilă.
- Funcționalitățile au fost dezvoltate pe ramuri separate (de exemplu `task-1`) și integrate în `main` prin pull request-uri (#11, #12, #13). Remedierile se fac pe ramuri dedicate (de exemplu `fix/nume-unic`).
- Commit-uri mici, cu mesaje clare (`feat:`, `fix:`).

### 9.4 Riscuri

| Risc | Impact | Măsură |
|---|---|---|
| Palpâire la desenare | Mediu | Double buffering, desen într-un singur `OnPaint` |
| Bucla jocului neregulată | Mediu | Timp real măsurat cu `Stopwatch` și acumulator de gravitație |
| Conflicte la merge | Mic | Împărțirea pe proiecte și clase, pull request-uri |
| Rotații incorecte lângă pereți | Mediu | Wall kick și teste unitare |
| Suprascrierea salvării altui jucător | Mare | Numele existente pot fi folosite doar cu parola lor (FR-66) |
| Depășirea termenului | Mare | Prioritizare MoSCoW: întâi cerințele M |

### 9.5 Limitări cunoscute
- Umbra piesei (FR-42) nu este desenată.
- Erorile de acces la fișiere (`UnauthorizedAccessException`) nu sunt tratate (NFR-05).
- Dacă gravitația pe piese formează o linie completă nouă, aceasta este eliminată abia la următoarea fixare.
- Salvările vechi fără parolă (create înainte de introducerea parolei) pot fi continuate de oricine, dar nu pot fi suprascrise și nu pot fi șterse din clasament.
- Parola este protejată cu o singură trecere SHA-256 cu salt; pentru o aplicație reală ar fi potrivit un algoritm lent (de exemplu PBKDF2).
- `GameView` concentrează multă logică de interfață și ar putea fi împărțit în componente mai mici.

---

## 10. Extensii posibile
- Desenarea umbrei piesei (FR-42) și afișarea mai multor piese următoare.
- Reconfigurarea tastelor (FR-27) și resetarea setărilor (FR-72).
- Pauză automată la pierderea focusului (FR-53).
- Teme de culori suplimentare.
- Mod două persoane pe același calculator.
- Mod Sprint (40 de linii) și Ultra (2 minute).
- Linii de gunoi și mod Versus contra calculatorului.

---

## 11. Anexe

### 11.1 Valori implicite

| Parametru | Valoare |
|---|---|
| Puț implicit | 10 × 20, plus 5 rânduri ascunse |
| Puț maxim | 16 × 32 |
| Dimensiune celulă | calculată după fereastră (constanta `CellSize` = 30 px a rămas din v1.0 și nu mai este folosită la desenare) |
| Puncte la plasarea unei piese | 10 |
| Bonus săgeți / bonus hard drop | +1 / +2 (o singură dată la fixare) |
| Puncte pentru 1–5 linii | 100, 300, 500, 800, 1200 (× nivel) |
| Prag primul nivel | 600 de puncte, apoi × 1,4 pe nivel |
| Repetarea săgeților | după 170 ms, apoi la 50 ms |
| Animația liniilor | 380 ms |
| Animația de nivel nou | 700 ms |
| Lungime nume | max. 12 caractere |

Intervalul de cădere și pragul de puncte pe nivel (pornind de la nivelul 1):

| Nivel | Interval de cădere (ms) | Puncte pentru nivelul următor | Scor total pentru a atinge nivelul |
|---|---|---|---|
| 1 | 800 | 600 | 0 |
| 2 | 635 | 840 | 600 |
| 3 | 504 | 1 176 | 1 440 |
| 4 | 400 | 1 646 | 2 616 |
| 5 | 317 | 2 305 | 4 262 |
| 6 | 252 | 3 227 | 6 567 |
| 7 | 200 | 4 518 | 9 794 |
| 8 | 159 | 6 325 | 14 312 |
| 9 | 126 | 8 855 | 20 637 |
| 10 | 100 | — | 29 492 |

### 11.2 Istoricul versiunilor

| Versiune | Data | Autor | Modificări |
|---|---|---|---|
| 1.0 | 11.11.2026 | Echipa | Prima versiune completă |
| 2.0 | 20.12.2026 | Echipa | Actualizare după implementare: stare pentru fiecare cerință; scor cu puncte de plasare și niveluri pe scor (FR-33, FR-34, FR-37); gravitație pe piese (FR-30); salvare și continuare cu parolă, protejarea numelor (FR-62…FR-68); o singură fereastră și ecran complet (4.1, FR-54); funcții noi (FR-90…FR-93); modelul de date actualizat (7); teste și scenarii noi (8); limitări cunoscute (9.5); corectarea definiției pentomino (5 pătrate) și a formelor pieselor (7.1) |
