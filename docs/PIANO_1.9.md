# 1.9 · Integrated Production Preview

La 1.9 parte dal commit di chiusura `9876023` della 1.8. La visione propone per *Neon Dreams* prima una frase di 8–16 battute, poi una forma di 32 e infine di 112. Per il primo incremento abbiamo scelto le battute 1–8 in modalità **Assistant**. Il musicista fornisce la partitura e il piano. L’assistente verifica la revisione, prepara gli eventi e indica quali riscontri richiedono Artist. [Caso Synthwave nella visione](VISION_2.0.md#101-produzione-synthwave) · [Chiusura della 1.8](DECISIONS.md#chiusura-della-milestone-18-nel-perimetro-offline)

## Primo incremento · Intro di Neon Dreams

La partitura r1 è in La minore naturale, 4/4 a 110 BPM. Il pad tiene per una battuta ciascuno gli accordi di La minore, Fa maggiore, Do maggiore e Sol maggiore. L’armonia si ripete nelle battute 5–8, dove il basso passa da due a quattro attacchi per battuta ed entra il lead. [Partitura con tempi, altezze e velocity](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-intro.json)

| Parte | Canale MIDI previsto | Finestra in battute | Note |
| --- | ---: | --- | ---: |
| Pad | 1 | 1–8 | 24 |
| Basso synth | 2 | 1–8 | 24 |
| Lead | 3 | 5–8 | 14 |

Il comando locale `--preview-production <documento.json> <blueprint.json>` accetta un Musical Document v1 e il relativo Production Blueprint. Il preflight verifica ID, revisione, SHA-256, parti e dipendenze. Per ogni fase `music_preview_midi` convalidata il rapporto include gli eventi delle sole parti richieste. Ogni evento conserva ID, parte, voce, canale logico, altezza, velocity, attacco e durata in tick. La durata prevista integra la mappa del tempo fra l’inizio della prima parte e la fine esclusa dell’ultima, comprese le pause. [Blueprint dell’intro](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-intro-blueprint.json)

| Risultato del rapporto | Riscontro sull’intro |
| --- | --- |
| `preview` | 62 eventi nella finestra da 0 a 15.360 tick, fine esclusa, a 480 tick per quarto. Durata prevista 17,455 s. La parte del lead inizia al tick 7.680 e la prima nota entra al tick 7.920. |
| `record` | `awaiting_authorization` nel preflight. Una presa in Artist richiede associazione della copia, verifica delle destinazioni e conferma della registrazione. |
| `verify` | `blocked_by_dependency` sulla fase `record`. Il confronto con il ritorno MIDI resta da eseguire in Artist. |
| `hostEvidence` | Routing e playback MIDI risultano `not_observed`, l’audio `not_measured`. |

## Ripetere la prova

Dalla radice del repository in PowerShell, questi comandi compilano e collaudano l’eseguibile Windows x64. Il comando di anteprima restituisce 0 quando produce il rapporto, anche se il piano contiene fasi in attesa. Se la partitura diverge dall’impronta del Blueprint restituisce 1 con `musical_document_mismatch`.

```powershell
$lab = 'artifacts/1.9/anteprima'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
& "$lab/native/CubaseMCP.exe" --preview-production "$corpus/neon-dreams-intro.json" "$corpus/neon-dreams-intro-blueprint.json" 2> "$lab/anteprima.json"
$report = Get-Content -Raw "$lab/anteprima.json" | ConvertFrom-Json
$report.previews[0].events | Group-Object voiceId, channel | Select-Object Name, Count
$report.preflight.stages | Select-Object id, preflightStatus, blockedBy
```

## Esiti del 3 dicembre 2026

La build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati **355 test xUnit**, compresi cinque casi per l’anteprima. Verificano le otto battute, gli accordi e i canali, la finestra del solo lead, il blocco di una seconda anteprima che dipende da una presa e il rifiuto di una nota modificata a parità di ID e revisione. [Test dell’anteprima](../tests/CubaseMCP.UnitTests/ProductionPreviewTests.cs)

Due processi Native AOT Windows x64 hanno prodotto rapporti identici byte per byte con STDOUT vuoto. L’EXE ha SHA-256 `570DD8A41C9BE0C621846665EBF9D74D04C7E2C3C84A5F35E0F8C32CD9CF4977`. Passando la partitura `phrase-r1.json` con il Blueprint di *Neon Dreams*, il comando è uscito con codice 1 e `musical_document_mismatch`. I rapporti, il rifiuto e il risultato xUnit sono in `artifacts/1.9/anteprima`.

Sul nuovo eseguibile sono passati i 24 controlli STDIO del workflow creativo della 1.8. Sui protocolli `2025-11-25` e `2026-07-28` il confronto con l’EXE estratto della release 1.0.0 ha verificato le 66 definizioni originarie complete e nello stesso ordine, su 82 strumenti totali.

## Secondo incremento · Neon Dreams a 32 battute

Il musicista ha chiesto di conservare le prime otto battute. La proposta Co-Composer mantiene l’ID della partitura e passa a r2. La forma segue il caso Synthwave della visione fino alla battuta 32. La scelta di arrangiamento riguarda il basso sincopato del tema A, l’ingresso dell’arpeggiatore nella sua seconda metà e il passaggio a un lead con note più lunghe nel tema B. [Partitura r2](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-32-r2.json) · [Blueprint r2](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-32-r2-blueprint.json)

| Battute | Sezione | Trattamento musicale | Note |
| --- | --- | --- | ---: |
| 1–8 | Intro | Pad, basso e lead della r1, con gli stessi eventi, parti e canali | 62 |
| 9–24 | Tema A | Il lead riprende il La–Do–Mi della battuta 5. Alla 17 entra l’arpeggiatore sul canale 4 e il giro diventa La minore, Fa, Re minore, Sol | 232 |
| 25–32 | Apertura del tema B | L’arpeggiatore tace. Sul Fa maggiore il lead apre con un La acuto di due quarti. La battuta 32 torna a La minore | 72 |

La revisione aggiunge 304 note e ne contiene 366. La finestra arriva al tick 61.440 escluso. A 110 BPM in 4/4 la durata prevista è 69,818 s. Il Blueprint identifica la proposta r2 per ID, revisione e impronta. Registrazione, ritorno MIDI e ascolto in Artist richiedono un collaudo dedicato.

### Ripetere l’anteprima Co-Composer

Dalla radice del repository, con PowerShell, il comando verifica la proposta rispetto alla partitura originale. La proprietà `protectedIntro` indica la revisione di partenza, il tick finale escluso e il numero di eventi coincidenti.

```powershell
$lab = 'artifacts/1.9/co-composer'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
& "$lab/native/CubaseMCP.exe" --preview-production "$corpus/neon-dreams-32-r2.json" "$corpus/neon-dreams-32-r2-blueprint.json" --co-compose "$corpus/neon-dreams-intro.json" 2> "$lab/anteprima.json"
$report = Get-Content -Raw "$lab/anteprima.json" | ConvertFrom-Json
$report.protectedIntro
$report.previews[0].events | Group-Object partId | Select-Object Name, Count
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.ProductionPreviewTests
```

Il comando accetta una revisione successiva della stessa partitura e confronta tutti gli eventi fino alla fine esclusa dell’ultima parte originale. Controlla ID di nota, parte e voce, canale, attacco, durata, altezza e velocity. Verifica anche i bordi delle parti, le voci dell’intro e le mappe di tempo, metrica e tonalità nella finestra protetta. Se la proposta altera l’intro, termina con codice 1 e `protected_intro_changed`. La prima nota nuova può iniziare esattamente sul confine, al tick 15.360 per *Neon Dreams*. [Test xUnit](../tests/CubaseMCP.UnitTests/ProductionPreviewTests.cs)

### Esiti del secondo incremento

Il 3 dicembre 2026 la build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati **371 test xUnit**, inclusi 16 nuovi casi. Il confronto con la r1 verifica tutte le 62 note dell’intro e le tre parti originali. I casi negativi coprono anche l’aggiunta o la rimozione di una nota e i cambi di tempo, metrica e tonalità al tick 15.359.

Sull’EXE Native AOT Windows x64, due avvii hanno prodotto lo stesso rapporto Co-Composer byte per byte con STDOUT vuoto. Una copia della r2 con la prima velocity del pad portata da 58 a 59 è stata rifiutata con `protected_intro_changed`. Il rapporto Assistant della r1 coincide byte per byte con quello archiviato nel primo incremento. Le evidenze locali sono in `artifacts/1.9/co-composer` e l’impronta SHA-256 dell’eseguibile è `F17867D00DBE588605994A0966585CF6E527C65FCB320232E46D6C773D7899AF`.

Per la 1.9 restano aperti l’estensione a 112 battute, la modalità Autonomous Composer, la realizzazione in Artist e il collaudo di sessione lunga. [Obiettivi della milestone](VISION_2.0.md#11-roadmap-incrementale-1120)
