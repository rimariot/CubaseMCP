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
