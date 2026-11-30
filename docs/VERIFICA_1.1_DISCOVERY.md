# Milestone 1.1 · Discovery e associazione assistita

Il primo incremento aggiunge due strumenti MCP al server sul branch di sviluppo. Usa il bridge ES5 0.8.0 già distribuito con la 1.0.0 e il protocollo MIDI 1. La discovery interroga l'host e legge il contesto con `transport_state`. L'associazione conserva in memoria la dichiarazione del musicista. [Piano 1.1](PIANO_1.1.md) · [Implementazione](../src/CubaseMCP/Cubase/ProjectDiscovery.cs)

## Contratto della sessione

1. Invocare `project_discover` con `{}`. Il risultato, con `schemaVersion: 1`, descrive host, versione, bridge, capacità, contesto e stato di associazione. Con la pagina attiva restituisce un `observationId` valido per l'ultima discovery in questa connessione STDIO. Una sonda senza riscontro restituisce `unavailable`, motivo e campi indisponibili a `null`. L'edizione si verifica nella DAW. Il bridge identifica l'applicazione e la versione.
2. Verificare in Artist quale copia sia attiva. Invocare `project_associate` con `observationId`, `logicalProjectId` scelto dal musicista e `confirmed: true`. Il server ripete handshake e lettura del contesto. Consuma la ricevuta se l'associazione riesce. `verified` riguarda l'acquisizione della dichiarazione, `assisted` ne indica la natura. Il campo `persistentProjectId` resta nullo.
3. Una richiesta di associazione con argomenti validi attiva la protezione per la durata di quel processo MCP, anche se il controllo della ricevuta fallisce. Le operazioni che possono modificare la DAW, comprese quelle che cambiano temporaneamente la selezione e `workflow_recover`, vengono rifiutate sotto la riserva già usata dalla 1.0. Il motivo è `project_identity_unverified`. Restano disponibili osservazione, letture locali e Stop esplicito con il proprio controllo del contesto.
4. Un cambio di attivazione osservato, la perdita di collegamento o una rilettura incerta invalidano la ricevuta e l'associazione. Al ritorno occorre una discovery e una nuova conferma. Una copia fisica può presentare gli stessi identificatori. Per questo `automaticResumeAllowed` vale sempre `false`, anche dopo la conferma. Una nuova connessione STDIO riparte senza associazione. Il vincolo riguarda la sessione che lo ha attivato. Altri processi e il musicista conservano i rispettivi controlli.

L'implementazione riusa i comandi esistenti senza installare script, leggere i file CPR o aggiungere dipendenze. La protezione opera all'ingresso delle operazioni che richiedono la riserva della DAW, prima dell'accesso al giornale o dell'invio al bridge. I dati storici rimangono leggibili con `workflow_status`. [Registro MCP](../src/CubaseMCP/Protocol/ToolRegistry.cs) · [Test di discontinuità e concorrenza del protocollo](../tests/CubaseMCP.UnitTests/ProjectDiscoveryTests.cs)

## Risultati del 30 novembre 2026

| Prova | Evidenza acquisita |
| --- | --- |
| Baseline | Worktree separato al commit `b382634`, SDK 10.0.302, build Release con XML, zero errori e avvisi, 79 test xUnit superati. Ripubblicato in Native AOT, creato lo ZIP e avviato l'EXE estratto. Il runner con Codex ha superato 172 verifiche senza richiedere il bridge. Con Artist e `--require-bridge --codex --stability` ha superato 189 verifiche sul template Piano, comprese 1.024 letture del trasporto e 1.024 handshake nella prova di carico. Il conteggio del runner dipende anche dagli slot e dai parametri presenti nella sessione. |
| Integrità 1.0.0 | ZIP storico SHA-256 `E504481C119F2F9A1893FAB9DEF86EA43135D03DDCD6860BAE4256E7AE4F6885`, EXE storico `25D4656C86C6E35D8F2C95013F23F13E567837956EC433B6421E93D5B69D6C24`. I digest coincidono con il verbale 1.0. La ricompilazione isolata ha prodotto l'EXE `49B4E6F4FE67D646355F70D3657ADC02F6B1C5A4DAEE7628FDD3485E9E3CDC93` e lo ZIP `4E72F94EEBD1E074620D8D19F31ED14F140B16D4867F5AA7B349A0400E9FDE87`. |
| Candidata e simulazione | Build Release con XML, zero errori e avvisi, 87 test xUnit superati. Il trasporto controllato registra zero comandi di modifica su target ambiguo. Coperti anche sessioni distinte, ricevuta superata o consumata, disconnessione osservata da un altro lettore, cancellazione ai due lati dell'invio della lettura e contesa con una scrittura già in corso. |
| Binari e catalogo | Pubblicato l'EXE Native AOT x64 in una directory 1.1. SHA-256 dell'EXE estratto dall'archivio sperimentale `79CFB8C7B85D7DCBB8810F4998FA8577BF3F61DA063FDE75E14D07766D205DC2`. Confronto strutturale delle prime 66 definizioni completo e in ordine contro il binario storico, sia in MCP `2025-11-25` sia in `2026-07-28`. Il catalogo della candidata contiene 68 strumenti. La versione di distribuzione nel progetto è ancora 1.0.0. |
| Client Codex | Il runner di protocollo e il client Codex effimero hanno completato 177 verifiche sull'EXE estratto con i progetti chiusi e 193 con `--require-bridge` sulla copia A riaperta. La prova a sessione persistente descritta sotto ha usato separatamente gli argomenti validi di associazione. |

### Cambio progetto su Artist

Nelle directory locali `artifacts/1.1/progetti/A` e `B` sono state aperte due copie del template Artist «Piano Page Layout», entrambe chiamate `Prova identita.cpr`, inizialmente con lo stesso SHA-256. Il percorso è stato verificato nel selettore file nativo per ciascuna copia. L'hub della DAW identificava l'edizione Artist. L'handshake riportava Cubase 16.0.5, bridge 0.8.0, wire 1. Il client del laboratorio ha mantenuto una sola connessione all'EXE estratto e ha letto dall'archivio isolato una copia del giornale 1.0 «Console & MonoDelay».

| Stato verificato nella DAW | Estratto dei risultati del client |
| --- | --- |
| A selezionato e confermato | `project_associate` ha restituito `verified`, `assisted`, `logicalProjectId=laboratorio-A`, `persistentProjectId=null` e `automaticResumeAllowed=false`. Contesto `1796058540626-9261802761116618`. |
| B aperto e attivato direttamente da A | La nuova lettura ha restituito il contesto `1796058953875-31809997294925885`, associazione `unbound`. Il nome «Piano» e il suo `channelId=2855FA8F79626956F0397C34F168` erano identici in A e B. La ripresa del giornale con `confirmed=true` ha restituito `failed / project_identity_unverified`. |
| Entrambi i progetti chiusi, hub visibile | `project_discover` ha restituito `unavailable / timeout`, capacità, contesto e ricevuta nulli. La protezione della sessione è rimasta attiva. |
| A riaperto dallo stesso percorso | Contesto `1796059282429-22219684173353182`, associazione `unbound` e ripresa di nuovo rifiutata. Il giornale di laboratorio ha conservato lo stesso SHA-256 della copia storica. |
| Script ricaricato mantenendo A aperto | In una seconda connessione, A è stato associato e il client ha acquisito una nuova ricevuta. Ricaricati gli script dalla scheda «Periferiche esterne / Script MIDI Remote» di Artist, la stessa connessione ha ripresentato la ricevuta precedente. Il server ha restituito `failed / stale_observation`, contesto `1796059644286-8525144248392809`, associazione `unbound` e protezione ancora attiva. Log locale `artifacts/1.1/ricarica-bridge.log`. [Ricarica degli script MIDI Remote](https://steinbergmedia.github.io/midiremote_api_doc/getting-started/) |

Alla chiusura Artist ha salvato la sola copia di laboratorio A nel suo formato corrente. Il template installato e il progetto di produzione 1.0 sono rimasti estranei alla prova di salvataggio. Il blocco della ripresa è stato misurato prima del salvataggio. I log di questa workstation sono in `artifacts/1.1/associazione-artist.log` e `artifacts/1.1/baseline-artist.log`. [Runner di confronto e collaudo assistito](../tests/CubaseMCP.Tests/ProjectAssociationCheck.cs)

La tranche successiva può qualificare l'inventario per banco e le conseguenze della navigazione sulla selezione utilizzando la modalità assistita. [Piano dell'inventario](PIANO_1.1.md)

## Ripetizione delle prove

Usare l'EXE stabile estratto dal pacchetto e l'EXE candidato estratto dall'archivio di laboratorio, in directory distinte. Eseguire i comandi dalla radice del branch. Lo script di distribuzione 1.0 va eseguito nel worktree del tag. La procedura seguente produce una candidata privata in una directory nuova per ogni esecuzione. Il confronto legge dal processo reale tutti i campi dei 66 strumenti sotto entrambe le revisioni MCP.

```powershell
dotnet build -c Release
dotnet test -c Release --no-build
$lab = Join-Path $PWD ("artifacts/1.1/" + [guid]::NewGuid().ToString("N"))
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 --no-restore -o "$lab/publish"
Compress-Archive -LiteralPath "$lab/publish/CubaseMCP.exe" -DestinationPath "$lab/discovery-lab.zip"
Expand-Archive -LiteralPath "$lab/discovery-lab.zip" -DestinationPath "$lab/estratto"
$env:CUBASEMCP_STATE_DIR = Join-Path $lab "studio"
$candidate = (Resolve-Path "$lab/estratto/CubaseMCP.exe").Path
$stable = (Resolve-Path "artifacts/1.0.0/estratto/CubaseMCP.exe").Path
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$candidate" --compare-catalog "$stable"
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$candidate" --expect-aot --require-bridge --codex
```

Per la prova di cambio progetto preparare due copie di laboratorio omonime in cartelle diverse, con trasporto fermo. Impostare `CUBASEMCP_STATE_DIR` su una directory di laboratorio con un giornale 1.0 copiato. Passare il suo ID al runner. Il runner mantiene la stessa connessione durante l'intera sequenza. A ogni richiesta controllare nella DAW il progetto indicato e digitare `OK`.

```powershell
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$candidate" --association-lab "$journalId"
```
