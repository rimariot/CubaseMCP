# Milestone 1.5 · Arrangiamento via MCP

Il responsabile del progetto ha approvato questo collaudo il 2 dicembre 2026 come perimetro di chiusura della 1.5 a Cubase Artist chiuso. [Decisione di chiusura](DECISIONS.md#chiusura-della-milestone-15-a-cubase-chiuso)

Il 1° dicembre 2026, a Cubase Artist chiuso, il client MCP di Codex ha scoperto 76 strumenti e ha negoziato `2025-11-25` con l’EXE Native AOT Windows x64 estratto dallo ZIP di collaudo. Il client è stato avviato con un profilo temporaneo. Due sessioni STDIO indipendenti hanno ripetuto le letture sulle revisioni MCP `2025-11-25` e `2026-07-28`.

## Forma e ruoli

Il nuovo strumento di sola lettura `music_arrange_theme` accetta in linea `motif` (documento v1 in Do maggiore, 4/4, due battute) e `variation`. Restituisce la forma in `sections`, le tracce con ruolo e canale in `document.voices`, le parti in `document.parts` e le origini in `melodyOrigins`. Il documento può essere passato direttamente al confronto e all’anteprima.

Per ottenere r3, il client ha fornito anche `velocityEdit` per il pad e `transition: true`. Per r4 ha ripetuto la chiamata con gli stessi argomenti e `densityEdit` riferita a r3. Gli arrangiamenti ricevuti coincidono integralmente con i due file di riferimento dei precedenti incrementi, comprese le 128 origini melodiche e, in r4, le quattro origini delle nuove note di basso. [Motivo](../tests/CubaseMCP.UnitTests/Fixtures/Music/two-bar-motif-r1.json) · [Variante ritmica](../tests/CubaseMCP.UnitTests/Fixtures/Music/two-bar-motif-variation.json) · [Velocity del pad](../tests/CubaseMCP.UnitTests/Fixtures/Music/four-section-pad-velocity.json) · [Densità del basso](../tests/CubaseMCP.UnitTests/Fixtures/Music/four-section-return-density.json)

| Sezione | Battute | Voci attive e canali MIDI | Note r3 | Note r4 |
| --- | --- | --- | ---: | ---: |
| Introduzione | 1–8 | Melodia (1) | 32 | 32 |
| Tema | 9–16 | Melodia (1), basso (2) | 40 | 40 |
| Sviluppo | 17–24 | Melodia (1), basso (2), pad armonico (3) | 66 | 66 |
| Ripresa | 25–32 | Melodia (1), basso (2) | 40 | 42 |

## Differenze r3–r4

Codex ha passato i due `document` restituiti dal server a `music_compare_revisions`. Le sei differenze riguardano il basso della ripresa. Per ogni ID il runner ha confrontato l’intera nota restituita in `before` o `after` con la partitura archiviata. Il confronto del contesto, comprese parti, voci e mappe, ha restituito un oggetto vuoto.

| Battuta | ID rimosso | ID aggiunti | Attacchi assoluti delle aggiunte | Durata per nota |
| --- | --- | --- | --- | ---: |
| 29 | `b29.bass.1` | `b29.bass.2`, `b29.bass.3` (Do–Sol) | 53760, 54720 | 960 tick |
| 30 | `b30.bass.1` | `b30.bass.2`, `b30.bass.3` (Fa–Do) | 55680, 56640 | 960 tick |

## Anteprima MIDI multitraccia

Codex ha chiamato `music_preview_midi` per ciascuna revisione. A partire dalle partiture di riferimento, il runner ha risolto voce e canale di ciascuna parte, sommato l’attacco relativo all’inizio della parte e ordinato le note per tick, canale, altezza e ID. Ha confrontato tutti i campi di ciascun evento ricevuto, comprese velocity e durata. [Verifiche del runner](../tests/CubaseMCP.Tests/ArrangementCheck.cs)

| Revisione | Melodia · canale 1 | Basso · canale 2 | Pad · canale 3 | Totale | Ultimo rilascio |
| --- | ---: | ---: | ---: | ---: | ---: |
| r3 | 128 | 26 | 24 | 178 | 61440 tick |
| r4 | 128 | 28 | 24 | 180 | 61440 tick |

## Catalogo e riscontri di esecuzione

| Prova | Risultato |
| --- | --- |
| Catalogo `2025-11-25`, con handshake | 75 definizioni della 1.4 identiche campo per campo e nello stesso ordine. Un’aggiunta in posizione 76, `music_arrange_theme`. |
| Catalogo `2026-07-28`, con metadati per richiesta | Stesso esito confrontando nuovamente entrambi gli eseguibili. |
| Build Release e xUnit | Zero avvisi ed errori, documentazione XML generata, 253 test superati. Il test del nuovo contratto usa un catalogo MIDI che rifiuta l’accesso. |
| Collaudo dell’arrangiamento | 19 verifiche su ciascun percorso STDIO e 23 attraverso Codex, per un totale di 61. Le due revisioni, il confronto e le due anteprime coincidono sui tre percorsi. |
| Regressione musicale | 84 verifiche STDIO della suite musicale precedente superate sulla candidata. |

Le evidenze locali sono in `artifacts/1.5/collaudo`. La cartella `codex` contiene le risposte ricavate dal client. Le altre due cartelle di risposte portano il nome del protocollo. I log sono `client-codex.log`, `catalogo.log`, `regressione-musicale.log` e `xunit.trx`.

| Artefatto locale | SHA-256 |
| --- | --- |
| EXE estratto della 1.4 | `6D9C5A226C910E6BF5D06B947DFC047031A39889F244C372C0A1783113CFB4B0` |
| EXE estratto della candidata 1.5 | `8B43DE7178E9E9CA3B22A9D8EF5163E32D812E4F76AB6D11626533351B7B29E9` |
| ZIP della candidata con EXE e licenza MIT | `DC269A0800D54EBBF71F9BC2B411C5C190AC1A1DA83D5C898926A9E07B58049F` |

## Ripetere il collaudo

Usare una cartella di uscita nuova, il client Codex, l’EXE della 1.4 e le due partiture JSON verificate negli incrementi precedenti. Il runner registra la candidata nel proprio profilo temporaneo e scrive le risposte di ogni client nella cartella di uscita. [Generazione delle revisioni di riferimento](PIANO_1.5.md) · [Eseguibile di riferimento 1.4](VERIFICA_1.4_MCP.md)

```powershell
$lab = 'artifacts/1.5/ripetizione-mcp'
$baseline = 'artifacts/1.4/collaudo/estratto/CubaseMCP.exe'
$r3 = 'artifacts/1.5/transizione/r3.json'
$r4 = 'artifacts/1.5/densita/r4.json'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
Compress-Archive -LiteralPath "$lab/native/CubaseMCP.exe", 'LICENSE' -DestinationPath "$lab/candidata.zip"
Expand-Archive -LiteralPath "$lab/candidata.zip" -DestinationPath "$lab/estratto"
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
$exe = "$lab/estratto/CubaseMCP.exe"
& $runner $exe --arrangement-offline $r3 $r4 $lab --codex
& $runner $exe --compare-catalog-1.4 $baseline
& $runner $exe --music-offline
```
