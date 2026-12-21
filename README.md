# Pentis

Joc Pentis pentru Windows, scris în C# cu .NET 10 și Windows Forms. Piesele sunt formate din 5 pătrate (cele 12 pentomino: F, I, L, N, P, T, U, V, W, X, Y, Z) și cad într-un puț de 10 × 20 celule (configurabil până la 16 × 32). Liniile complete dispar și aduc puncte; 5 linii odată înseamnă un Pentis.

## Cerințe

- Windows 10 sau Windows 11, pe 64 de biți
- [.NET Desktop Runtime 10](https://dotnet.microsoft.com/download/dotnet/10.0) pentru a rula aplicația
- .NET SDK 10 pentru a compila soluția (Visual Studio 2026 sau linia de comandă)

## Rulare

```bash
dotnet run --project PentisGame.UI
```

Aplicația pornește în meniul principal.

## Compilare și teste

```bash
dotnet build PentisGame.slnx
dotnet test PentisGame.slnx
```

## Publicare

```bash
dotnet publish PentisGame.UI -c Release -f net10.0-windows -o publish
```

Varianta publicată cere .NET Desktop Runtime 10 pe calculatorul pe care rulează.

## Taste

| Acțiune | Tastă |
|---|---|
| Stânga / dreapta | ← / → |
| Rotire în sens orar | ↑ sau X |
| Rotire în sens antiorar | Z |
| Coborâre rapidă (soft drop) | ↓ |
| Fixare imediată (hard drop) | Spațiu |
| Hold (păstrează piesa) | C sau Shift |
| Pauză / reluare | P sau Esc (inclusiv în timpul Ajutor) |
| Repornire | R |
| Ajutor (Auto, max 2 / partidă) | H sau butonul *Ajutor* |
| Mute audio (tot) | M |
| Ecran complet | F11 |
| Închide tutorialul Demo | Enter sau Spațiu |

## Funcții

- Generator 12-bag: fiecare grup de 12 piese conține toate tipurile o dată.
- Rotire cu wall kick, Hold, previzualizarea piesei următoare.
- Scor: 10 puncte la fiecare piesă fixată, +1 dacă ai mutat-o cu săgețile, +2 la hard drop; liniile aduc 100 / 300 / 500 / 800 / 1200 × nivel.
- 10 niveluri, câștigate prin scor; viteza de cădere crește de la 800 ms la 100 ms.
- După eliminarea liniilor, piesele rămase cad întregi în golurile de sub ele.
- Salvarea partidei sub un nume protejat cu parolă și continuarea ei din meniul *Continuă*.
- Clasament local cu partidele terminate și cele salvate.
- Setări: muzică și efecte cu volum, ecran complet, tutorial Demo, dimensiunea puțului, umplerea inițială (0–75%), nivelul de start.
- **Ajutor (Auto):** de cel mult 2 ori pe partidă (se păstrează la salvare/continuare), timp de 6 s sistemul umple goluri cu forme temporare; pe liniile eliminate scorul scade cu același tabel ca la clear normal; în timpul Ajutorului nu poți controla jocul.

## Fișiere de date

Aplicația își păstrează datele în `%AppData%\PentisGame\`:

- `clasament.txt` — partidele salvate și clasamentul (parolele sunt păstrate doar ca hash cu salt);
- `settings.json` — setările.

Ștergerea acestor fișiere readuce jocul la starea inițială.

## Structura soluției

- `PentisGame.Core` — logica jocului, fără Windows Forms
- `PentisGame.Data` — salvarea partidelor, a clasamentului și a setărilor
- `PentisGame.UI` — fereastra, ecranele, desenarea și sunetul; proiectul de pornire
- `PentisGame.Tests` — teste xUnit

Valorile fixe ale jocului (dimensiunea puțului, viteza, punctajul) stau în `GameConstants`, în proiectul `Core`.

## Documentație

- `SRS_Pentis.md` — specificația cerințelor (v2.0)
- `Pentis_specs.md` — specificațiile de implementare (v2.0)
- `Taskuri_Pentis.md` — backlog-ul de taskuri
