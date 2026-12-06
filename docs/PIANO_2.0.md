# 2.0 · AI Music Intelligence & Production Engine

La 2.0 parte dal commit di chiusura `0a96417` della 1.9 su `main`. Il primo incremento affronta la richiesta «Rendi il tema B più epico, ma non cambiare il basso né il resto della forma» sulla partitura di *Neon Dreams* di 112 battute. La variante è una proposta musicale da ascoltare. Il criterio verificabile in questo incremento è la modifica selettiva degli eventi MIDI. [Caso Synthwave](VISION_2.0.md#101-produzione-synthwave) · [Criteri di accettazione della 2.0](VISION_2.0.md#12-criteri-di-accettazione-e-qualità-della-20)

## Primo incremento · Revisione del tema B

Il comando locale legge la partitura r3 e il Blueprint che ne identifica ID, revisione e SHA-256. Controlla la metrica, la lunghezza della forma e i bordi delle due frasi del lead. La r4 conserva gli ID degli eventi, così ogni modifica può essere riletta nel campo `comparison.events` con i valori prima e dopo. [Revisione del lead](../src/CubaseMCP/Music/NeonDreamsComposer.cs) · [Confronto per evento](../src/CubaseMCP/Music/DocumentReview.cs)

| Materiale nella r3 | Intervento verificato nella r4 |
| --- | --- |
| Lead, battute 25–32 | 24 note. Velocity aumentata di 8 sul primo movimento e di 4 sugli altri attacchi, altezze conservate |
| Lead, battute 33–40 | 24 note. Stessi accenti e risposta spostata un’ottava sopra |
| Altre voci del tema B, basso in tutto il brano e battute fuori dal tema B | 1.414 eventi identici, incluse tutte le 366 note del basso e la successiva ripresa del tema B2 |
| Intera partitura | 1.462 eventi. ID, parti, voci, canali, attacchi, durate e mappe musicali conservati. Fine esclusa al tick 215.040, durata prevista 244,364 s |

La revisione interviene anche sulle battute 25–32. Il riferimento del confronto è la r3 identificata dal Blueprint. Il rapporto restituisce la partitura r4, il suo Blueprint, l’anteprima, il confronto e i riscontri disponibili dall’host. Il preflight mantiene la registrazione in attesa di autorizzazione. Per la produzione in Artist restano da verificare routing, presa, playback, misure audio e ascolto delle due versioni sulla copia di lavoro.

### Prove

La build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati **397 test xUnit**. I cinque nuovi casi verificano per ID gli eventi modificati e protetti, la rilettura della r4, la ripetibilità e il rifiuto di un piano obsoleto o di una frase del lead vuota o con bordo esterno al tema. [Test di revisione](../tests/CubaseMCP.UnitTests/NeonDreamsRevisionTests.cs)

Due processi Windows x64 Native AOT avviati dall’EXE estratto hanno prodotto rapporti r4 identici byte per byte con STDOUT vuoto. Il confronto con i 1.462 eventi r3 archiviati dal client Codex ha confermato i 48 interventi e i 1.414 eventi protetti. La rilettura con la coppia partitura/Blueprint r4 ha restituito gli stessi eventi e lo stesso preflight. Una seconda applicazione alla r4 è fallita con `expected_neon_dreams_112_bar_r3`. La r3 con il Blueprint r2 è stata rifiutata con `musical_document_mismatch`. Entrambi i rifiuti hanno restituito codice 1.

| Oggetto | SHA-256 |
| --- | --- |
| Partitura canonica r3 | `0C0AD9205DBC6ABB1F27C638800E9CF405C4D815E9436FF1A5F6394CB7E7E642` |
| Partitura canonica r4 | `DB6524F7EC04D39F38513620CAFF84128F6AFDD7A9E0FE3E09F67D5F3E3BDA4C` |
| EXE Native AOT estratto | `18E02CFCB70698572766F60115132072B46B3DA54EC191E5EFCBFC52A76566D0` |

Sullo stesso EXE sono passati i 34 controlli di regressione delle tre modalità della 1.9 su STDIO e Codex. Il catalogo conta 83 strumenti. Il confronto con l’EXE distribuito della 1.0.0 ha verificato contenuto e ordine delle 66 definizioni originarie su `2025-11-25` e `2026-07-28`. I rapporti, i log, il pacchetto di collaudo e `suite.trx` sono in `artifacts/2.0/revisione`.

### Ripetere la prova

La procedura seguente ricostruisce la r3 dal corpus versionato, applica la revisione e mostra le altezze e le velocity cambiate. Usare PowerShell dalla radice del repository.

```powershell
$lab = 'artifacts/2.0/ripetizione'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
$exe = "$lab/native/CubaseMCP.exe"
& $exe --preview-production "$corpus/neon-dreams-32-r2.json" "$corpus/neon-dreams-32-r2-blueprint.json" --autonomous neon-dreams 2> "$lab/originale.json"
$r3 = Get-Content -Raw "$lab/originale.json" | ConvertFrom-Json
$r3.document | ConvertTo-Json -Depth 20 | Set-Content "$lab/partitura-r3.json" -Encoding utf8
$r3.blueprint | ConvertTo-Json -Depth 20 | Set-Content "$lab/blueprint-r3.json" -Encoding utf8
& $exe --preview-production "$lab/partitura-r3.json" "$lab/blueprint-r3.json" --revise neon-dreams-theme-b 2> "$lab/revisione.json"
$r4 = Get-Content -Raw "$lab/revisione.json" | ConvertFrom-Json
$r4.comparison.events | Select-Object -First 3 | ConvertTo-Json -Depth 6
```

## Secondo incremento · Revisione del tema B via MCP

`production_revise_theme_b` applica in memoria la stessa revisione del comando locale. Accetta due oggetti JSON obbligatori, `document` e `blueprint`, ottenuti da `production_preview` in modalità `autonomous_composer` sulla r2. L’impronta del Blueprint identifica la partitura r3 a cui si applica la revisione. Il risultato contiene il documento r4, il relativo piano, le anteprime e il confronto per ID in `comparison`. [Contratto MCP](../src/CubaseMCP/Protocol/BlueprintTools.cs)

### Confronto r3 e r4 da Codex

Il runner chiede a Codex di generare la r3 dal corpus, passa la coppia restituita al nuovo strumento e richiama `music_compare_revisions` con i due documenti completi. Rilegge quindi la r4 con il suo Blueprint in modalità Assistant. Per ogni ID verifica l’evento MIDI riletto rispetto alla r3, inclusi canale, altezza, velocity, attacco e durata. [Collaudo del client](../tests/CubaseMCP.Tests/ProductionRevisionCheck.cs)

Il 4 dicembre 2026 Codex ha negoziato `2026-07-28` con l’EXE Native AOT estratto. Il confronto ricalcolato coincide con `comparison` nel rapporto di revisione. Cambiano le velocity di 48 note del lead e, per le 24 note delle battute 33–40, anche l’altezza. Per esempio, `b25.lead.1` passa da velocity 98 a 106. In `b33.lead.1` l’altezza MIDI sale da 69 a 81 e la velocity da 95 a 103. Gli altri 1.414 eventi comprendono tutte le 366 note del basso e coincidono in ogni campo. La rilettura arriva al tick 215.040. Il server ha rifiutato la r3 con il Blueprint r4 e una seconda applicazione della revisione alla r4.

I rapporti `r3.json`, `r4.json` e `confronto.json` ottenuti da Codex sono identici byte per byte ai rispettivi rapporti STDIO sui due protocolli. Il rapporto r4 coincide campo per campo anche con quello archiviato dal comando locale nel primo incremento. Le prove sono offline. Il rapporto indica playback non osservato e audio non misurato.

### Catalogo e regressioni

Su `2025-11-25` e `2026-07-28`, le 83 definizioni della 1.9 coincidono integralmente e nello stesso ordine. `production_revise_theme_b` occupa la posizione 84. La build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati **404 test xUnit**, **37 controlli** della revisione tra STDIO e Codex e **20 controlli di regressione** delle tre modalità della 1.9 su STDIO.

L’eseguibile estratto ha SHA-256 `FAF047E99114362FAEAC152F53A44B88E123D52797860A5776A03174FDF58522`. Le evidenze locali sono in `artifacts/2.0/revisione-mcp`. Le sottocartelle `codex`, `2025-11-25` e `2026-07-28` contengono i rapporti. Nella radice si trovano `suite.trx`, `client-codex.log`, `catalogo.log` e `regressione-1.9.log`.

### Ripetere il collaudo MCP

Dalla radice del repository, usare una nuova cartella di uscita. Per il confronto del catalogo serve l’EXE di riferimento archiviato alla chiusura della 1.9. [Impronta della 1.9](PIANO_1.9.md#catalogo-rispetto-alla-18)

```powershell
$lab = 'artifacts/2.0/ripetizione-revisione-mcp'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
Compress-Archive -LiteralPath "$lab/native/CubaseMCP.exe", 'LICENSE' -DestinationPath "$lab/candidata.zip"
Expand-Archive -LiteralPath "$lab/candidata.zip" -DestinationPath "$lab/estratto"
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
$exe = "$lab/estratto/CubaseMCP.exe"
& $runner $exe --production-revision-offline $lab --codex
& $runner $exe --compare-catalog-1.9 'artifacts/1.9/collaudo/estratto/CubaseMCP.exe'
```

## Terzo incremento · Destinazioni MIDI in Artist

Il progetto aperto nella finestra di Artist è **Ascolto ripresa 1.6**, la copia di lavoro già documentata in `artifacts/1.6/ascolto/Progetto/Ascolto ripresa 1.6.cpr`. Il titolo è stato letto dalla finestra Progetto. Il bridge identifica l’attivazione della mappatura e la versione dell’host. Il percorso del CPR proviene dal verbale della copia. La partitura sottoposta al preflight è *Neon Dreams* r4, identificata dal suo Blueprint con SHA-256 `DB6524F7EC04D39F38513620CAFF84128F6AFDD7A9E0FE3E09F67D5F3E3BDA4C`. [Provenienza della copia di lavoro](VERIFICA_1.6_ASCOLTO.md)

### Cosa controlla la preparazione

Il preflight legge la fase di registrazione del Blueprint e le voci delle parti che essa comprende. Due letture di `midi_record_targets` racchiudono l’inventario, la scansione delle porte WinMM e la lettura del trasporto. Il banco dei target deve essere completo e stabile nel contesto osservato. Per ciascuna voce serve una sola traccia MIDI con ingresso dedicato, canale e uscita di ritorno corrispondenti. L’ID runtime identifica la traccia anche in presenza di nomi uguali. Le porte sono enumerate senza aprirle per trasmettere note. [Preflight di routing](../src/CubaseMCP/Studio/ProductionRouting.cs)

Il rapporto indica tutti i candidati osservati per ogni voce e raccoglie i motivi di blocco. Quando anche una sola destinazione resta incerta, l’elenco `targets` da passare alla fase successiva è nullo. La preparazione verifica inoltre isolamento delle altre tracce, ritorno MIDI, trasporto fermo, ciclo spento e corrispondenza del tempo fisso. Un esito `prepared` riguarda il routing in quel contesto e in quell’istante. L’armamento, il controllo dei target al momento della presa e l’autorizzazione alla registrazione appartengono alla fase successiva.

### Destinazioni osservate il 4 dicembre 2026

Alle 00:26 CET il client ha chiamato su STDIO `project_discover`, `midi_record_targets`, `project_track_inventory`, `midi_list_devices`, `transport_state` e di nuovo `midi_record_targets`. Artist 16.0.5 con bridge 0.8.0 ha restituito il contesto `1796311312896-03655846563310439`. L’identità persistente del progetto è indisponibile e l’associazione MCP era `unbound`. Il titolo della finestra Progetto coincideva prima e dopo il collaudo.

| Voce r4 | Canale previsto | Traccia e canale riletti | Ingresso → uscita | Esito |
| --- | ---: | --- | --- | --- |
| Pad | 1 | MIDI 01 · canale 1 | `CubaseMCP Notes 1` → `CubaseMCP Playback` | Unica corrispondenza. ID runtime `2855FA8F79626956F0397C34F168` |
| Basso | 2 | MIDI 02 · canale 2 | `CubaseMCP Notes 2` → `CubaseMCP Playback` | Unica corrispondenza. ID runtime `2FE449295CE42327901762F46AB987F9` |
| Lead | 3 | Nessuna traccia corrispondente | Ingresso atteso `CubaseMCP Notes 3` | Nessun candidato nel banco completo dei target e porta di invio assente in WinMM |
| Arpeggiatore | 4 | Nessuna traccia corrispondente | Ingresso atteso `CubaseMCP Notes 4` | Nessun candidato nel banco completo dei target e porta di invio assente in WinMM |

L’inventario generale esponeva gli otto canali del banco corrente (`partial/current_bank_only`). Il banco dedicato dei target registrabili era completo in entrambe le letture, con sette tracce disarmate e monitor spenti. Le due uscite verificate portano al ritorno MIDI. Le tracce strumento «House Piano Chords» e «Basic Saw Bass» figuravano nell’inventario, ma il bridge non ha esposto un collegamento tra queste tracce e le voci di *Neon Dreams*. L’assegnazione sonora resta da verificare.

La preparazione ha restituito **`blocked`**, con `targets: null`. Oltre alle due destinazioni mancanti, Artist era a **120 BPM** contro i **110 BPM** della partitura. Il trasporto era fermo, con registrazione e ciclo disattivati. Il comando locale e il client MCP in processi distinti hanno riletto gli stessi target, porte e stato di trasporto. Il collaudo ha usato esclusivamente letture.

### Prove e riproduzione

La build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati **417 test xUnit**. I 13 nuovi casi comprendono quattro destinazioni univoche, traccia mancante, doppio candidato, porta assente o duplicata, banco parziale, cambio di contesto e modifica del routing durante la lettura. Nei casi mancanti o ambigui il test richiede `targets: null` per l’intera presa. Sull’EXE Native AOT estratto sono passati anche **22 controlli** di regressione del confronto r3/r4 su STDIO. [Test del preflight](../tests/CubaseMCP.UnitTests/ProductionRoutingTests.cs)

L’EXE del preflight ha SHA-256 `C791680B5165F1907BFB4BEC1EE68F0A5D5167887BA564F4122D21D4FEE0CDAE`. In `artifacts/2.0/routing-artist` sono archiviati `mcp.json` con le risposte degli strumenti, `mcp.log`, il rapporto CLI `preflight.json`, `suite.trx` e `regressione.log`. Il comando locale ha restituito codice 2 con STDOUT vuoto. Il runner restituisce zero quando ha raccolto il rapporto, anche se la preparazione descritta nel JSON è bloccata.

Per ripetere il collaudo su un’altra copia, verificare il titolo nella finestra Progetto e leggere da MCP un contesto corrente. Usare il documento e il Blueprint r4 prodotti nel primo incremento e l’eseguibile appena pubblicato.

```powershell
$lab = 'artifacts/2.0/ripetizione-routing'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
$exe = "$lab/native/CubaseMCP.exe"
$score = 'artifacts/2.0/revisione/r4-document.json'
$plan = 'artifacts/2.0/revisione/r4-blueprint.json'
$observedContext = Read-Host 'Contesto MCP appena osservato sulla copia'
& $runner $exe --production-routing-lab $score $plan $observedContext "$lab/mcp.json"
& $exe --check-production-routing $score $plan $observedContext 2> "$lab/preflight.json"
```

## Quarto incremento · Routing delle quattro voci

Il 4 dicembre 2026 è stata preparata in Artist la copia locale `artifacts/2.0/neon-dreams-routing/Progetto/Neon Dreams r4 - Routing.cpr`, partendo dal CPR salvato di «Ascolto ripresa 1.6» e dai suoi media. All’apertura è stata scelta la nuova cartella di lavoro. L’autorizzazione copriva le porte loopMIDI 3 e 4, le due nuove tracce e il tempo della copia. Il CPR contiene anche le parti preesistenti di laboratorio, visibili su MIDI 01 e MIDI 02. La partitura r4 è il documento di riferimento per verificare il routing. La presa e l’ascolto della r4 restano da eseguire.

| Voce r4 | Traccia in Artist | Ingresso dedicato | Canale riletto | Uscita riletta |
| --- | --- | --- | ---: | --- |
| Pad | MIDI 01 | CubaseMCP Notes 1 | 1 | CubaseMCP Playback |
| Basso | MIDI 02 | CubaseMCP Notes 2 | 2 | CubaseMCP Playback |
| Lead | Neon Dreams Lead | CubaseMCP Notes 3 | 3 | CubaseMCP Playback |
| Arpeggiatore | Neon Dreams Arp | CubaseMCP Notes 4 | 4 | CubaseMCP Playback |

WinMM ha enumerato ciascuna porta di invio una sola volta. Il comando `transport_set_tempo` ha impostato e riletto 110 BPM. Dopo il passaggio al banco successivo, `track_create` ha richiesto una traccia MIDI per volta e `track_create_verify` ha identificato ciascuna nuova traccia. La scrittura delle porte per nome via DirectAccess ha restituito `routing_mismatch`. Gli ingressi e l’uscita del lead sono stati selezionati nell’Inspector. L’arpeggiatore ha ereditato l’uscita. Il bridge ha riletto entrambi i percorsi e impostato i canali 3 e 4. Il ritorno verificato è MIDI. L’assegnazione agli strumenti per l’ascolto resta aperta.

### Verifica dopo la riapertura

Il client MCP ha restituito `prepared` dopo la configurazione. Il CPR è stato chiuso, riaperto dal menu dei progetti recenti e identificato dal titolo della finestra. Il contesto del bridge è cambiato. Artist ha riarmato automaticamente l’arpeggiatore selezionato. È stato selezionato il canale effetti e la copia è stata salvata con tutte le tracce disarmate.

Nel nuovo contesto il client MCP e, in un processo distinto, il comando Native AOT `--check-production-routing` hanno riletto quattro destinazioni univoche con gli stessi ID del primo controllo. Entrambi hanno restituito `prepared`, quattro `targets` ordinati per canale e zero blocchi. Il banco completo comprendeva nove tracce, tutte con armamento e monitor spenti. Il trasporto era fermo a 110 BPM con registrazione e ciclo disattivati. La CLI ha restituito codice 0 e STDOUT vuoto. Sono passati **417 test xUnit** in Release, inclusi i casi di destinazione assente e ambigua.

Le evidenze locali sono in `artifacts/2.0/neon-dreams-routing`. `mcp.json` contiene la prima verifica, `riapertura.json` e `preflight.json` le letture successive, `suite.trx` i test. Il CPR finale ha SHA-256 `0DBDB8B077DF1D4D4FEDB5F505D7CF1A3532BE569A4C2A450FE5D90FCF068EC8`. Il CPR di origine ha conservato l’impronta `A5A9D7510231280A851198F3F7479797BD33FAE887EFAA90111AA009A6369B90`. Per ripetere la verifica si usano i comandi del terzo incremento con il contesto appena letto sulla copia aperta.

## Quinto incremento · Presa MIDI di Neon Dreams r4

Il 4 dicembre 2026 la finestra «Neon Dreams r4 - Routing» mostrava ancora le parti del laboratorio precedente. Il controllo è stato fermato prima della registrazione. Su indicazione dell’utente è stato creato dall’Hub di Artist un progetto vuoto, salvato in `artifacts/2.0/neon-dreams-presa/Progetto/Neon Dreams r4.cpr`. Il titolo della finestra e il contesto del bridge hanno identificato la nuova sessione. Il preflight ha riletto quattro tracce MIDI, ciascuna con ingresso dedicato e uscita `CubaseMCP Playback`.

| Traccia | Ingresso | Canale | Note attese | Note ritornate |
| --- | --- | ---: | ---: | ---: |
| Pad | CubaseMCP Notes 1 | 1 | 336 | 336 |
| Basso | CubaseMCP Notes 2 | 2 | 366 | 366 |
| Lead | CubaseMCP Notes 3 | 3 | 312 | 312 |
| Arpeggiatore | CubaseMCP Notes 4 | 4 | 448 | 448 |

Il runner rilegge documento e Blueprint, controlla l’impronta della r4 e compila tutte le parti coperte dalle fasi di registrazione e verifica. In Artist le battute 2–113 corrispondono alle battute 1–112 della partitura in 4/4 a 110 BPM. Il primo passaggio ha verificato la zona vuota sul ritorno MIDI. Una sola presa autorizzata ha inviato 1.462 note. Il runner ha fermato il trasporto, disarmato le tracce e avviato il playback indipendente.

Il confronto usa i timestamp del ritorno WinMM, con tolleranza di 60 ms su attacco e durata. Nel primo playback sono tornate tutte le note con canale, altezza e velocity attesi e zero messaggi spaiati. 1.461 note rientravano nella tolleranza. Il Si dell’arpeggiatore al tick 110.880, battuta 59.4 del progetto, durava 293 ms contro i 170,45 ms attesi. Lo scarto massimo sugli attacchi era 24,56 ms. Il rapporto ha restituito `failed/playback_mismatch`. La verifica riguarda gli eventi MIDI. L’assegnazione dei timbri e l’ascolto audio restano aperti.

Il secondo playback, effettuato sulla presa salvata, ha rilevato lo stesso Si a 294 ms. Nell’Editor elenco di Artist la nota `b58.arp.7` della partitura corrispondeva al Si sul canale 4 con velocity 65 e attacco a `59.3.4.119`, un tick prima del quarto movimento. La durata scritta era `0.0.2.20` (260 tick). Dopo aver conservato il CPR della presa originale, è stata modificata la sola durata in `0.0.1.30` (150 tick), riletta nell’editor e salvata nel progetto. [Modifica numerica nell’Editor elenco di Artist](https://www.steinberg.help/r/cubase-artist/15.0/en/cubase_nuendo/topics/midi_editors/midi_editors_list_editor_in_event_list_editing_c.html)

**Il playback finale ha verificato tutte le 1.462 note**, con zero differenze e zero messaggi spaiati. Gli scarti massimi sull’intera presa sono stati 24,70 ms sugli attacchi e 26,45 ms sulle durate, entro la tolleranza di 60 ms. Sul ritorno il Si corretto è durato 168 ms. Artist è rimasto fermo a `2.1.1.0`, a 110 BPM, con le quattro tracce disarmate e il monitor spento. Il CPR corretto ha SHA-256 `33B4D464E8AAF53D310D19CC561276DD75E342ACDEF1FBE4B9089BFB4669F045`.

### Ripetere il confronto MIDI

Aprire il CPR del quinto incremento, verificare il titolo della finestra e rileggere il contesto corrente con `transport_state`. Fermare il trasporto, disattivare il ciclo e verificare che le quattro tracce abbiano armamento e monitor spenti. Eseguire dal repository con il runner Release e l’eseguibile Native AOT. La modalità `--playback-only` legge il ritorno durante Play. La modalità distinta `--confirmed` serve alla presa autorizzata su una zona verificata vuota.

```powershell
$lab = 'artifacts/2.0/neon-dreams-presa'
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
$score = 'artifacts/2.0/revisione/r4-document.json'
$plan = 'artifacts/2.0/revisione/r4-blueprint.json'
$observedContext = Read-Host 'Contesto MCP appena osservato su Neon Dreams r4'
& $runner "$lab/native/CubaseMCP.exe" --neon-dreams-take $score $plan $observedContext 2 --playback-only
```

Il runner usa il server su STDIO per le letture del bridge, l’armamento e il ripristino del cursore. Per la partitura compilata usa il sequencer C# del progetto con MIDI Remote e WinMM. La suite xUnit confronta ogni nota compilata con l’anteprima della r4 e rifiuta i Blueprint che restringono la presa o la verifica a un sottoinsieme delle parti. La build Release ha generato la documentazione XML con zero avvisi ed errori. Tutti i 420 test xUnit sono passati. Le evidenze locali comprendono `preflight-quattro-voci.json`, `quattro-voci.log`, `secondo-playback.log`, `playback-finale.log`, `presa-originale.cpr` e `suite.trx`. [Runner di presa e playback](../tests/CubaseMCP.Tests/ProductionTake.cs) · [Test del Blueprint e del routing](../tests/CubaseMCP.UnitTests/ProductionRoutingTests.cs)

## Sesto incremento · Ascolto synthwave di Neon Dreams r4

Il 4 dicembre 2026 la presa verificata è stata aperta in Cubase Artist 16 e salvata come `Neon Dreams r4 - Synthwave.cpr` nella stessa cartella. Dal pannello Media di Artist sono stati caricati quattro preset di fabbrica di Retrologue. Ogni parte MIDI è stata spostata verticalmente sulla propria traccia strumento. La linea info di Artist ha mostrato per tutte e quattro inizio `1.1.1.0`, fine `115.1.1.0` e scostamento zero. Le note occupano le battute 2–113. Nel progetto di ascolto le quattro corsie MIDI rimaste vuote sono nascoste.

| Parte | Preset Retrologue | Fader riletto in MixConsole | VU durante il controllo delle voci |
| --- | --- | ---: | ---: |
| Pad | Breezy Flange Pad | −5,64 dB | −19,1 |
| Basso | Basic Saw Bass | −3,32 dB | −17,2 |
| Lead | Brassy Lead | −4,24 dB | −14,9 |
| Arpeggiatore | Bell Foundry | −7,63 dB | −16,3 |

I nomi dei preset provengono dal browser Media e dalle tracce create in Artist. `vst_slots` ha identificato quattro istanze distinte di Retrologue 2.5.0.1062, ciascuna con 420 parametri. Il controllo iniziale ha campionato i singoli canali tra le battute 60 e 62 e Stereo Out alla battuta 59.3, dove il VU indicava −7,4. I valori VU sono letture del display di MixConsole.

Durante il primo ascolto l’utente ha chiesto il basso un’ottava più in alto. Alla sola parte *Basic Saw Bass* è stata applicata la trasposizione di **+12 semitoni**, confermata e riletta nella linea info di Artist. Il fader del basso è rimasto a −3,32 dB. La presa MIDI con le altezze originali è disponibile in `Neon Dreams r4.cpr`.

### Audio su Stereo Out dopo la trasposizione

Il secondo ascolto è partito da `2.1.1.0` con ciclo spento a 110 BPM. Il trasporto si è fermato a `44.1.4.33`. Nella finestra osservata, da `3.1.1.34` a `43.3.2.6`, il client ha raccolto **40 letture VU aggiornate** su entrambi i lati di Stereo Out. I timestamp dei callback avanzavano rispetto alla lettura a riposo. I massimi VU campionati sul display sono stati **−5,3 a sinistra e −6,7 a destra**. Il display di picco trattenuto ha raggiunto **−4,5** e il flag Clip era spento in tutte le letture. Il bridge ha restituito questi valori sulla scala del mixer, con il campo unità vuoto. La porzione successiva del brano è disponibile nel CPR per proseguire l’ascolto.

Il progetto sonoro è `artifacts/2.0/neon-dreams-presa/Progetto/Neon Dreams r4 - Synthwave.cpr`, SHA-256 `CBBF5249EB447E17B29CE1B340DB6DA26C5D741D3B548F787B639558C0C1706D`. I locatori sono a 2 e 116 per comprendere la coda dopo le 112 battute musicali. Le letture dei quattro strumenti e del bus sono in `artifacts/2.0/neon-dreams-audio/suoni-e-meter.json`. Le letture del riascolto con il basso trasposto sono in `ascolto-basso-ottava.json` nella stessa cartella. La build Release si è conclusa con zero avvisi ed errori e sono passati tutti i **420 test xUnit**.

### Registro scritto del basso nella r5

Nella partitura r5 le 366 note del basso sono scritte un’ottava sopra la r4, da MIDI 48 a 69 (Do2–La3 in Artist). Il test xUnit confronta ogni evento delle due partiture per ID, parte, posizione, durata, altezza e velocity. Cambia soltanto l’altezza del basso. Pad, lead e arpeggio contano insieme 1.096 note identiche alla r4. Il comando Native AOT `--preview-production` sulla partitura e sul Blueprint r5 ha restituito tutte le 1.462 note, con le altezze previste fin dal primo attacco. La suite Release ha superato tutti i 421 test. [Partitura](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-112-r5.json) · [Blueprint](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-112-r5-blueprint.json) · [Test di confronto](../tests/CubaseMCP.UnitTests/NeonDreamsRevisionTests.cs)

In Artist il comando *Congela i parametri MIDI* è stato applicato alla sola parte *Basic Saw Bass* nella copia r5. La linea info ha restituito **Trasposizione 0**. Nell’Editor elenco le prime otto note lette sono La2, La2, Fa2, Fa2, Do2, Do2, Sol2, Sol2. Il progetto salvato sulla workstation è `artifacts/2.0/neon-dreams-presa/Progetto/Neon Dreams r5 - Synthwave.cpr`, SHA-256 `C72DF1A2D529AB601182BAA0748F8F4FC1D635489BBB75015648B48AD9048271`. Le misure di Stereo Out riportate sopra si riferiscono all’ascolto della r4.

## Settimo incremento · Otto battute del tema B

### Timing della r5

Il controllo del 4 dicembre 2026 copre le battute 25–32 della partitura, corrispondenti alle 26–33 del progetto Artist a 110 BPM. Nell’Editor elenco di *Brassy Lead* i 24 attacchi della r5 cadono entro un tick dalla partitura (1,14 ms a 480 tick per quarto). Per esempio il secondo attacco della prima battuta della frase è a `26.3.1.119`, un tick prima di `26.3.2.0`. La partitura ripete in tutte e otto le battute gli attacchi ai tick 0, 1.080 e 1.440. Il secondo cade quindi un sedicesimo dopo il terzo movimento, circa 136 ms. Questa lettura riguarda le posizioni MIDI scritte in Artist. L’attacco percepito comprende anche l’inviluppo del sintetizzatore.

### Melodia, armonia e materiale protetto

Sul Fa del basso la r6 apre con Mi–La–Sol. Alle battute 27–28 il salto raggiunge Do e il Sol diesis del Mi7 con nona bemolle crea tensione prima del ritorno a Fa. Alla 29 il motivo iniziale rientra dopo una pausa di croma. Nelle ultime due battute il pad passa da Sol9 a La minore con nona aggiunta, mentre il lead conclude Do–Si–La. Il basso mantiene il registro scritto nella r5.

Il confronto per ID verifica 1.462 note. Cambiano 24 eventi del lead e 19 del pad. Cinque note degli accordi conservano gli stessi valori. Le 1.414 note fuori dall’intervento comprendono ogni evento delle altre battute e l’intera linea di basso di 366 note. xUnit controlla inoltre mappe, parti, voci, limiti della frase, motivo e cadenza. La build Release ha prodotto la documentazione XML con zero avvisi ed errori. La suite comprende 422 test superati. [Test r5/r6](../tests/CubaseMCP.UnitTests/NeonDreamsRevisionTests.cs) · [Partitura r6](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-112-r6.json)

### Presa e ascolto da Stereo Out

La copia locale `artifacts/2.0/neon-dreams-presa/Progetto/Neon Dreams r6 - Tema B.cpr` deriva dal progetto sonoro r5. Con autorizzazione esplicita sono state rimosse dalla copia le due piste MIDI di servizio vuote *Basso* e *Arpeggiatore*, che condividevano la porta di ritorno. Il primo passaggio sulle piste *Pad* e *Lead* ha verificato la zona vuota. Una sola presa ha inciso 24 note per voce sui canali 1 e 3. Il playback indipendente su `CubaseMCP Playback` ha verificato **48 note su 48**, con zero messaggi spaiati. Gli scarti massimi rispetto alla partitura sono stati **4,82 ms sugli attacchi e 4,91 ms sulle durate**. Il log locale è `artifacts/2.0/neon-dreams-audio/r6-presa-isolata.log`. [Runner di presa e read-back](../tests/CubaseMCP.Tests/ProductionTake.cs)

Prima dell’ascolto sono stati silenziati nell’Editor elenco i vecchi eventi di pad e lead della sola frase. La selezione tra i locatori è stata ristretta di 40 tick a ogni bordo per escludere le code delle battute adiacenti. Le nuove parti sono state spostate verticalmente su *Breezy Flange Pad* e *Brassy Lead*, conservando le posizioni della presa. *Basic Saw Bass* e *Bell Foundry* usano le parti della r5. [Selezione degli eventi tra i locatori in Artist](https://www.steinberg.help/r/cubase-artist/15.0/en/cubase_nuendo/topics/midi_editors/midi_editors_note_events_via_select_submenu_selecting_r.html)

Entrambi i mixdown sono stati esportati da Stereo Out tra `26.1.1.0` e `34.1.1.0` con gli stessi strumenti e fader. I WAV di ascolto contengono ciascuno 769.746 fotogrammi stereo a 44,1 kHz (17,455 s), convertiti dal mixdown float a PCM 16 bit a guadagno unitario. In ciascuna battuta è presente segnale su entrambi i canali. I picchi di campione sinistro e destro sono −5,34 e −4,71 dBFS per A, −5,42 e −5,19 dBFS per B. La preferenza musicale resta all’ascolto. [A · Tema B r5](ascolti/neon-dreams-tema-b-r5.wav) · [B · Tema B r6](ascolti/neon-dreams-tema-b-r6.wav)

## Ottavo incremento · Candidata Windows x64

Il pacchetto di prova identifica il server come 2.0.0. Il collaudo del 6 dicembre copre integrità dello ZIP, regressioni dei cataloghi 1.0 e 1.9, client Codex, xUnit e prestazioni della partitura r6. Il musicista ha indicato di non avere preferenze tra i due ascolti e ha richiesto la sola misura dell’intero brano. [Verbale](VERIFICA_2.0.md)

## Chiusura della 2.0.0

Il mixdown finale della r6 dura 4 min 08,727 s, coda inclusa. Si conclude così la prova richiesta per la chiusura della release nel perimetro assistito approvato. [Misura completa](VERIFICA_2.0.md#misura-di-stereo-out-sulla-r6) · [Decisione di chiusura](DECISIONS.md#chiusura-della-200-nel-perimetro-assistito)
