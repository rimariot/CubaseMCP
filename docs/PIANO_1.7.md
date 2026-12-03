# 1.7 · Production Workflow Engine

## Primo incremento · Preflight offline della ripresa di r4

Il piano parte dalla chiusura 1.6, commit `86a1d11`. Il Blueprint v1 descrive tre fasi per le parti `return.lead` e `return.bass` del documento `four-section-theme`, revisione 4. La ripresa copre i tick da 46080 a 61440 escluso e contiene 42 delle 180 note. Il collaudo usa la partitura archiviata e prepara un rapporto in memoria. [Obiettivi della 1.7](VISION_2.0.md#8-production-workflow-engine) · [Origine di r4](PIANO_1.5.md)

| Fase | Capacità richiesta | Dipendenza | Condizione di accettazione prevista |
| --- | --- | --- | --- |
| `preview` | `music_preview_midi` | Nessuna | Individuare le 42 note delle due parti |
| `record` | `midi_record_composition` | `preview` | Registrare la ripresa sulle due tracce autorizzate |
| `verify` | `midi_capture_playback` | `record` | Confrontare 42 ritorni MIDI con gli eventi attesi |

Il Blueprint identifica la partitura con ID, revisione e SHA-256 del JSON UTF-8 generato dal serializzatore del Musical Document v1. Ogni fase dichiara ID, dipendenze, capacità, parti interessate, numero di note atteso, criterio di accettazione, limite di tentativi e strategia in caso di errore. Il preflight controlla i riferimenti e ordina il grafo prima di valutare le autorizzazioni. Una dipendenza inesistente, un ciclo, una parte sconosciuta o un documento diverso invalidano il piano.

Il requisito di autorizzazione deriva dalla capacità. Il preflight accetta facoltativamente un documento separato con `blueprintSha256` e `stageIds`, per simulare l’approvazione delle sole fasi indicate. L’impronta lega l’approvazione al piano completo, incluse revisione e parti. Il rapporto evidenzia le fasi in attesa di autorizzazione e le dipendenze bloccate. L’esecuzione in Artist richiederà verifica del progetto, dei target reali e conferma della registrazione. Il giornale e il recupero dei workflow esistenti riguardano il successivo passaggio all’esecuzione. [Contratti già collaudati](VERIFICA_0.8.md)

## Ripetere il collaudo

Il primo comando esegue i 13 casi xUnit dedicati, che ricostruiscono r4 dalle risorse versionate. La prova sull’EXE può usare l’arrangiamento archiviato in `artifacts/1.5/densita/r4.json`. Per ripeterla anche da un checkout nuovo, i comandi seguenti ricostruiscono r3 e r4 nella cartella di prova. [Blueprint di riferimento](../tests/CubaseMCP.UnitTests/Fixtures/Music/four-section-return-blueprint.json) · [Test xUnit](../tests/CubaseMCP.UnitTests/ProductionBlueprintTests.cs)

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.ProductionBlueprintTests
$lab = 'artifacts/1.7/ripetizione'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
$exe = "$lab/native/CubaseMCP.exe"
& $exe --arrange-theme "$corpus/two-bar-motif-r1.json" "$corpus/two-bar-motif-variation.json" "$corpus/four-section-pad-velocity.json" --transition 2> "$lab/r3.json"
& $exe --revise-density "$lab/r3.json" "$corpus/four-section-return-density.json" 2> "$lab/r4.json"
& $exe --preflight-blueprint "$lab/r4.json" "$corpus/four-section-return-blueprint.json" 2> "$lab/preflight.json"
```

Il comando restituisce 2 quando manca un’autorizzazione, 0 per un piano validato e 1 per un ingresso invalido. Il JSON del rapporto e le diagnostiche dei comandi locali sono su STDERR. Per ripetere la simulazione positiva in PowerShell 7, usare l’impronta restituita dal preflight.

```powershell
$report = Get-Content -Raw "$lab/preflight.json" | ConvertFrom-Json
@{ blueprintSha256 = $report.blueprintSha256; stageIds = @('record') } |
   ConvertTo-Json | Set-Content "$lab/simulated-approval.json" -Encoding utf8NoBOM
& $exe --preflight-blueprint "$lab/r4.json" "$corpus/four-section-return-blueprint.json" "$lab/simulated-approval.json"
```

Il 3 dicembre 2026 il binario Native AOT Windows x64 ha restituito, nell’ordine, `validated`, `awaiting_authorization` e `blocked_by_dependency`. Con l’approvazione simulata della sola fase `record`, tutte e tre le fasi hanno superato il preflight. Passando r3 è stato rilevato `musical_document_mismatch`. STDOUT è rimasto vuoto in tutti e tre i casi. Le evidenze locali sono in `artifacts/1.7/preflight`.

La suite completa ha superato 295 test xUnit. La build Release ha generato la documentazione XML. Il confronto con l’EXE della 1.6 ha confermato le 77 definizioni MCP complete nello stesso ordine su `2025-11-25` e `2026-07-28`.

## Secondo incremento · Ripresa dal checkpoint

Il comando locale `--run-blueprint-offline` simula le fasi del piano sulla partitura archiviata. Dopo ogni fase salva ID, capacità, numero di note e SHA-256 degli eventi ordinati delle parti richieste. Per la ripresa di r4, `verify` confronta l’impronta delle 42 note attese con la ricevuta di `record` letta dal checkpoint. Entrambe le operazioni avvengono offline.

Lo stesso ID di esecuzione identifica il checkpoint anche dopo la chiusura del processo. L’archivio usa il lock e la sostituzione atomica di `StudioStore`. All’avvio di `resume` vengono ricontrollati la partitura, l’impronta del piano e le dipendenze delle ricevute. Le autorizzazioni di simulazione valgono per le fasi ancora da avviare. Se il processo si interrompe durante un calcolo, la ripresa parte dall’ultima ricevuta salvata. Gli effetti della simulazione consistono nelle sole ricevute su disco.

### Ripetere la prova su r4

Usare l’EXE compilato da questo incremento, r4 e il file di approvazione simulata preparati con i comandi precedenti. In PowerShell, `$env:CUBASEMCP_STATE_DIR` seleziona l’archivio di prova. Il limite numerico indica quante nuove fasi può eseguire ciascuna invocazione.

```powershell
$env:CUBASEMCP_STATE_DIR = Join-Path (Resolve-Path $lab) 'studio'
$id = [Guid]::NewGuid().ToString('N')
$plan = "$corpus/four-section-return-blueprint.json"
& $exe --run-blueprint-offline "$lab/r4.json" $plan start  $id 2 "$lab/simulated-approval.json"
& $exe --run-blueprint-offline "$lab/r4.json" $plan resume $id 3
& $exe --run-blueprint-offline "$lab/r4.json" $plan resume $id 3
```

| Avvio dell’EXE | Esito | Fasi eseguite in questa chiamata | Ricevute nel checkpoint |
| --- | --- | --- | --- |
| Inizio con limite 2 | `paused`, codice 2 | `preview`, `record` | `preview`, `record` |
| Ripresa | `completed`, codice 0 | `verify` | `preview`, `record`, `verify` |
| Ripresa dopo il completamento | `completed`, codice 0 | Nessuna | Stesse tre ricevute |

Il 3 dicembre 2026 tre processi Native AOT Windows x64 hanno prodotto i risultati della tabella, con STDOUT vuoto e rapporti JSON su STDERR. Il checkpoint ha conservato lo stesso SHA-256 nell’ultimo passaggio. I sette casi xUnit dedicati contano le invocazioni anche dopo una pausa alla prima fase, un’interruzione durante la verifica, un’approvazione mancante e una ripresa concorrente. Controllano inoltre il rifiuto di un piano o documento diverso e di ricevute incoerenti. La suite completa ha superato 302 test. Le evidenze locali sono in `artifacts/1.7/checkpoint`. [Implementazione](../src/CubaseMCP/Studio/BlueprintWorkflow.cs) · [Test di ripresa](../tests/CubaseMCP.UnitTests/BlueprintWorkflowTests.cs)

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.BlueprintWorkflowTests
```

## Terzo incremento · Recupero dopo un’interruzione

Il checkpoint dello stesso run determina quali fasi riprendere. Il comando locale inoltra Ctrl+C o Ctrl+Break alla simulazione. Dopo il calcolo della fase e prima di salvare la ricevuta, il workflow controlla di nuovo la richiesta di cancellazione. Una volta iniziato il salvataggio atomico, la scrittura procede fino in fondo. Quando il comando rileva la cancellazione, scrive `workflow_cancelled` su STDERR ed esce con codice 2.

| Interruzione provata su r4 | Ricevute già salvate | Esito della ripresa |
| --- | --- | --- |
| Una nota del basso osservato ha una velocity diversa da quella della presa | `preview`, `record` | La verifica segnala `simulated_take_mismatch`. Ripristinata l’osservazione corretta, viene rieseguita solo `verify`. |
| La pipe si chiude a metà del riscontro di `record` | `preview` | `record` rimane in attesa di approvazione. Con l’approvazione simulata, il run completa `record` e `verify`. |
| Il client riceve solo metà della risposta dopo il salvataggio di `record` | `preview`, `record` | Un nuovo processo o una nuova istanza può consultare lo stesso checkpoint. Resta da eseguire solo `verify`. |
| Il token viene cancellato a calcolo finito, prima del salvataggio di `record` oppure `verify` | Tutte le fasi precedenti | La fase interrotta rimane pendente. Alla ripresa, lo stesso run riparte da quella fase. |

Il 3 dicembre 2026 xUnit ha verificato questi cinque casi con il Blueprint delle 42 note di r4, un archivio su disco e una nuova istanza del workflow per ogni ripresa. I contatori delle invocazioni e il confronto delle ricevute confermano che ogni fase già completata viene saltata. Una chiamata ulteriore a workflow completato esegue zero fasi. La disconnessione usa una named pipe locale chiusa durante il trasferimento. La suite completa ha superato 307 test. Il comando xUnit della sezione precedente esegue tutti i 12 casi della classe. [Prove di conflitto, disconnessione e cancellazione](../tests/CubaseMCP.UnitTests/BlueprintWorkflowTests.cs)

In una prova separata, l’EXE Native AOT ha ricevuto il segnale Windows Ctrl+Break dopo il checkpoint di `preview`. È uscito con codice 2. Al riavvio ha eseguito `record` e `verify`. In un’altra prova, il tentativo di ripresa con r3 ha restituito `musical_document_mismatch` e ha conservato l’impronta del checkpoint. Con r4 l’EXE ha ripreso dalla sola `verify`. I rapporti nativi e il risultato xUnit si trovano in `artifacts/1.7/recupero`. Registrazione e ritorno MIDI sono simulati in tutte queste prove.

## Quarto incremento · Workflow via MCP

`production_validate` riceve il `blueprint` v1 e il relativo `document` musicale in linea. Il preflight restituisce l’impronta del piano, il perimetro di ciascuna fase e le autorizzazioni mancanti. Per r4, il client usa il campo `document` dell’arrangiamento archiviato. Per autorizzare la simulazione di `record`, passa in `approval` l’impronta restituita come `blueprintSha256` e la lista `stageIds` contenente solo `record`. [Blueprint di r4](../tests/CubaseMCP.UnitTests/Fixtures/Music/four-section-return-blueprint.json)

`production_run_offline` riceve gli stessi dati e richiede `action` (`start` o `resume`), `runId` (GUID di 32 cifre esadecimali) e `maxStages` (numero massimo di nuove fasi in questa chiamata). Il client sceglie l’ID prima di inviare `start`, così può riprendere anche se perde la risposta. Per `resume` occorrono lo stesso ID, piano, partitura e archivio. Il risultato distingue le fasi appena eseguite in `executedStages` dalle ricevute cumulative in `checkpoint.completedStages`. La simulazione scrive le ricevute nell’archivio locale e calcola i riscontri MIDI sulla partitura.

### Ripresa da Codex su Native AOT

Il 3 dicembre 2026 il client MCP dell’app-server Codex ha caricato l’EXE Windows x64 estratto dallo ZIP e ha negoziato `2026-07-28`. Avvio e ripresa hanno usato due profili Codex temporanei e due processi server distinti con lo stesso archivio di prova. Il preflight ha trovato le 42 note delle battute 25–32. La fase `record` attendeva l’autorizzazione e `verify` attendeva la presa.

| Chiamata su r4 | Esito | Fasi eseguite | Ricevute su disco |
| --- | --- | --- | --- |
| `start`, limite 2, approvazione simulata di `record` | `paused` | `preview`, `record` | 2 |
| Nuovo processo, secondo `start` con lo stesso ID | Errore `record_already_exists` | Nessuna | Le stesse 2 |
| `resume` senza approvazione | `completed` | `verify` | 3, comprese le due ricevute originali |
| Ulteriore `resume` | `completed` | Nessuna | Le stesse 3 |

Ogni ricevuta riporta 42 note con SHA-256 degli eventi `0A8ED55FCF9FF27B1DDB4B7B2734A53C433CBA77B79E00DB9D12D11409E66F8F`. Il runner ha confrontato i checkpoint nelle risposte con i file su disco. Le 38 verifiche del workflow coprono Codex e i due protocolli via STDIO. La suite xUnit ha superato 314 test. Le 40 verifiche di regressione del rapporto audio 1.6 sono passate via STDIO.

### Confronto con il catalogo 1.6

| Protocollo | Definizioni MCP della 1.6 confrontate con `tools/list` | Aggiunte della 1.7 |
| --- | --- | --- |
| `2025-11-25` con handshake | 77 identiche e nello stesso ordine, inclusi schemi e annotazioni | 78 · `production_validate`, 79 · `production_run_offline` |
| `2026-07-28` con metadati per richiesta | 77 identiche e nello stesso ordine, inclusi schemi e annotazioni | Stessi due strumenti nelle posizioni 78 e 79 |

L’EXE estratto della 1.7 ha SHA-256 `5AE01AA86D7258BB3EEBF534E245D3B2A5995A5A193257AD768363420324C29A`. L’EXE archiviato della 1.6 ha SHA-256 `8BD07A3D53F6CDE61F2BC812C0871169EFCAE0A47C140B2D68636993B370CC86`. I rapporti per client, i checkpoint, `client-codex.log`, `catalogo.log` e `suite.trx` sono in `artifacts/1.7/collaudo`. [Collaudo del workflow](../tests/CubaseMCP.Tests/BlueprintCheck.cs) · [Origine della baseline 1.6](VERIFICA_1.6_MCP.md)

Per ripetere la prova dalla radice del repository, usare l’EXE archiviato della 1.6 e l’arrangiamento r4. Se occorre rigenerare r4, seguire i comandi della sezione «Ripetere il collaudo» e impostare `$r4` sul file ottenuto. Usare una nuova cartella di uscita.

```powershell
$lab = 'artifacts/1.7/ripetizione-mcp'
$r4 = 'artifacts/1.5/densita/r4.json'
$baseline = 'artifacts/1.6/collaudo/estratto/CubaseMCP.exe'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
Compress-Archive -LiteralPath "$lab/native/CubaseMCP.exe", 'LICENSE' -DestinationPath "$lab/candidata.zip"
Expand-Archive -LiteralPath "$lab/candidata.zip" -DestinationPath "$lab/estratto"
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
$exe = "$lab/estratto/CubaseMCP.exe"
& $runner $exe --blueprint-offline $r4 $lab --codex
& $runner $exe --compare-catalog-1.6 $baseline
```
