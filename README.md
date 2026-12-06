# CubaseMCP 2.0.0

CubaseMCP collega Codex a Cubase Artist su Windows x64. Il server espone 84 strumenti MCP per il progetto, il trasporto, il mixer, gli strumenti virtuali, le partiture MIDI, l’automazione, i workflow e le misure audio. Cubase esegue registrazione, sintesi e DSP. [Matrice delle capacità](docs/CAPABILITIES.md)

| Stato | Versione | Cosa puoi usare |
| --- | --- | --- |
| Versione corrente su `main` | 2.0.0 | Composizione, revisione selettiva e anteprima di *Neon Dreams* su quattro voci e 112 battute. [Ascolti del tema B](#ascoltare-le-due-versioni-del-tema-b) |
| Ultima milestone chiusa | 2.0 · Produzione assistita in Artist | Presa r4 verificata su 1.462 note. Il mixdown completo della r6 misura −16,09 LUFS integrati e −3,24 dBTP. Identificazione della copia, preset e montaggio restano assistiti. [Decisione di chiusura](docs/DECISIONS.md#chiusura-della-200-nel-perimetro-assistito) · [Verbale](docs/VERIFICA_2.0.md) |
| Release distribuita | 2.0.0 · Windows x64 | [Release su GitHub](https://github.com/rimariot/CubaseMCP/releases/tag/v2.0.0) · [Scarica lo ZIP](https://github.com/rimariot/CubaseMCP/releases/download/v2.0.0/CubaseMCP-2.0.0-win-x64.zip) · [Checksum SHA-256](https://github.com/rimariot/CubaseMCP/releases/download/v2.0.0/CubaseMCP-2.0.0-win-x64.zip.sha256) · [Manuale d’uso](docs/MANUALE_2.0.md) |

Il manuale della 2.0.0 segue *Neon Dreams* dall’intro di otto battute alla presa di quattro voci in Artist. Include un esercizio a Cubase chiuso, il recupero dal checkpoint, i due ascolti del tema B e la lettura delle misure di Stereo Out. [Leggi il manuale 2.0.0](docs/MANUALE_2.0.md) · [Scarica il manuale](https://github.com/rimariot/CubaseMCP/releases/download/v2.0.0/MANUALE_2.0.md) · [Manuale storico della 1.0](docs/MANUALE_1.0.md)

## Avvio rapido con Codex

Scaricare lo ZIP 2.0.0 e il checksum dalla tabella, verificare l’impronta ed estrarre il pacchetto in una cartella stabile. La guida `LEGGIMI.md` spiega come collegare l’EXE a Codex e provare la r6. Per compilare dai sorgenti eseguire questi comandi in PowerShell dalla radice del repository.

```powershell
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o artifacts/2.0/native
$server = (Resolve-Path '.\artifacts\2.0\native\CubaseMCP.exe').Path
```

Il runtime .NET e il bridge sono incorporati nell’EXE. Per ricreare lo ZIP con guida, licenza e manifesto SHA-256, eseguire `eng/Publish-Release.ps1`. Il verbale riporta il comando di verifica ed estrazione e le impronte del pacchetto distribuito. [Guida 2.0](docs/GUIDA_2.0.md) · [Ripetere il collaudo del pacchetto](docs/VERIFICA_2.0.md#ripetere-le-prove)

Per registrare **in modo persistente** il server nel proprio profilo Codex, impostare `$server` sul percorso definitivo dell'EXE ed eseguire i seguenti comandi. Il primo scrive la configurazione del profilo. La forma con il doppio trattino è stata verificata con `codex mcp add --help` e con una registrazione temporanea sulla CLI installata.

```powershell
codex mcp add cubase-local -- "$server"
codex mcp get cubase-local
```

Aprire una nuova sessione Codex e chiedere «Usa midi_list_devices di cubase-local ed elenca gli ingressi e le uscite». Per rimuovere la registrazione usare `codex mcp remove cubase-local`. Il collaudo automatico usa un profilo temporaneo. [Configurazione MCP in Codex](https://developers.openai.com/codex/mcp/)

## Anteprima di produzione offline

Per esaminare le otto battute dell’intro di *Neon Dreams* in La minore a 110 BPM, usare l’EXE compilato sopra. Il comando legge partitura e Blueprint. Scrive su STDERR un rapporto JSON con gli eventi MIDI per canale, le attese del piano e le evidenze ancora da raccogliere in Artist.

```powershell
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
& $server --preview-production "$corpus/neon-dreams-intro.json" "$corpus/neon-dreams-intro-blueprint.json"
```

Per esaminare la proposta Co-Composer di 32 battute, passare la partitura r2, il relativo Blueprint e l’intro r1 da conservare. Il rapporto indica quante note coincidono con l’originale e restituisce l’anteprima delle 32 battute su quattro canali MIDI.

```powershell
& $server --preview-production "$corpus/neon-dreams-32-r2.json" "$corpus/neon-dreams-32-r2-blueprint.json" --co-compose "$corpus/neon-dreams-intro.json"
```

Per comporre le successive 80 battute in modalità Autonomous Composer, usare la stessa r2 e il suo Blueprint. Il comando produce la r3 in memoria e scrive il rapporto JSON su STDERR. La proprietà `document` contiene la partitura completa e `protectedPrefix` identifica i 366 eventi conservati.

```powershell
& $server --preview-production "$corpus/neon-dreams-32-r2.json" "$corpus/neon-dreams-32-r2-blueprint.json" --autonomous neon-dreams 2> artifacts/2.0/neon-dreams-112.json
$report = Get-Content -Raw artifacts/2.0/neon-dreams-112.json | ConvertFrom-Json
$report.sections | Format-Table id, firstBar, lastBar
```

Da Codex, invocare `production_preview` passando `document` e `blueprint` come oggetti JSON. Per ripetere il percorso di *Neon Dreams* usare le partiture e i Blueprint del corpus. [Partiture e piani](tests/CubaseMCP.UnitTests/Fixtures/Music)

| Valore di `mode` | Dati da passare | Risultato |
| --- | --- | --- |
| `assistant` | Intro r1 e relativo Blueprint | Anteprima delle 8 battute, con eventi per canale e durata prevista |
| `co_composer` | Proposta r2 e relativo Blueprint, più l’intro r1 in `original` | Anteprima di 32 battute con verifica delle 8 originali |
| `autonomous_composer` | *Neon Dreams* r2 e relativo Blueprint | Partitura r3 di 112 battute, forma, nuovo Blueprint e anteprima. I campi `document` e `blueprint` restituiti si possono rileggere in modalità `assistant` |

### Revisione del tema B nella 2.0

Da Codex, passare i campi `document` e `blueprint` della r3 restituita da `production_preview` a `production_revise_theme_b`. Il risultato contiene la partitura r4, il suo Blueprint e le differenze in `comparison.events`. Per ricalcolare il confronto chiamare `music_compare_revisions` con il documento r3 in `before` e quello r4 in `after`. [Prova su Native AOT](docs/PIANO_2.0.md#secondo-incremento--revisione-del-tema-b-via-mcp)

La revisione accentua le 48 note del lead nelle battute 25–40 e alza di un’ottava la risposta nelle battute 33–40. Le 1.414 note identiche alla r3 comprendono tutte le 366 note del basso. Per ottenere lo stesso risultato dalla riga di comando, usare la r3 prodotta nell’esempio precedente.

```powershell
$lab = 'artifacts/2.0'
$report.document | ConvertTo-Json -Depth 20 | Set-Content "$lab/r3.json" -Encoding utf8
$report.blueprint | ConvertTo-Json -Depth 20 | Set-Content "$lab/r3-blueprint.json" -Encoding utf8
& $server --preview-production "$lab/r3.json" "$lab/r3-blueprint.json" --revise neon-dreams-theme-b 2> "$lab/r4-report.json"
$revision = Get-Content -Raw "$lab/r4-report.json" | ConvertFrom-Json
$revision.comparison.events | Select-Object -First 3 | ConvertTo-Json -Depth 6
```

### Verificare le destinazioni della presa

Controllare il titolo della copia di lavoro in Artist e leggere il valore corrente di `context` con `project_discover` o `transport_state`. Il bridge espone il contesto di attivazione, mentre il titolo identifica la copia nella finestra Progetto. Con la r4 ottenuta sopra, eseguire il preflight in sola lettura.

```powershell
$revision.document | ConvertTo-Json -Depth 20 | Set-Content "$lab/r4.json" -Encoding utf8
$revision.blueprint | ConvertTo-Json -Depth 20 | Set-Content "$lab/r4-blueprint.json" -Encoding utf8
$observedContext = Read-Host 'Contesto MCP appena osservato sulla copia'
& $server --check-production-routing "$lab/r4.json" "$lab/r4-blueprint.json" $observedContext 2> "$lab/routing.json"
$routing = Get-Content -Raw "$lab/routing.json" | ConvertFrom-Json
$routing.voices | Format-Table voiceId, scoreChannel, expectedInput, sendPortStatus, status, reason
```

Il codice di uscita 2 indica una preparazione bloccata. Una sola destinazione mancante o ambigua rende `targets` nullo per l’intera presa. Il codice 0 indica che il rapporto contiene gli ID di routing osservati, ordinati per canale. L’eventuale registrazione richiede una conferma distinta e una nuova verifica delle tracce. [Esempio bloccato](docs/PIANO_2.0.md#terzo-incremento--destinazioni-midi-in-artist) · [Copia con quattro destinazioni verificate](docs/PIANO_2.0.md#quarto-incremento--routing-delle-quattro-voci)

### Ascoltare Neon Dreams r5 in Artist

Sulla workstation apri `artifacts/2.0/neon-dreams-presa/Progetto/Neon Dreams r5 - Synthwave.cpr`. Porta il cursore al locatore sinistro (battuta 2) e premi Play. La musica occupa le battute 2–113 a 110 BPM. Il pad usa *Breezy Flange Pad*, il basso *Basic Saw Bass*, il lead *Brassy Lead* e l’arpeggio *Bell Foundry*. Le 366 note del basso coprono Do2–La3 nella convenzione di Artist (MIDI 48–69). [Partitura r5](tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-112-r5.json) · [Blueprint r5](tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-112-r5-blueprint.json) · [Verifica in Artist](docs/PIANO_2.0.md#registro-scritto-del-basso-nella-r5)

Per ripetere il confronto sulle 1.462 note originali, apri `Neon Dreams r4.cpr` nella stessa cartella. Le quattro tracce della presa inviano a `CubaseMCP Playback`. [Risultati e comando per il confronto MIDI](docs/PIANO_2.0.md#quinto-incremento--presa-midi-di-neon-dreams-r4)

### Ascoltare le due versioni del tema B

I due WAV riproducono le battute 25–32 della partitura, ciascuno per 17,45 secondi, con gli stessi timbri e fader in Artist. Nella r6 il motivo Mi–La–Sol torna dopo una pausa di croma alla battuta 29. La risposta arriva a Do e si posa su La. [A · r5](docs/ascolti/neon-dreams-tema-b-r5.wav) · [B · r6](docs/ascolti/neon-dreams-tema-b-r6.wav)

Sulla workstation il progetto `Neon Dreams r6 - Tema B.cpr` è nella stessa cartella della r5. I locatori racchiudono le battute 26–33 di Artist. Il ritorno MIDI ha verificato tutte le 48 note della nuova presa di pad e lead. [Partitura r6](tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-112-r6.json) · [Blueprint r6](tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-112-r6-blueprint.json) · [Timing e prova di ascolto](docs/PIANO_2.0.md#settimo-incremento--otto-battute-del-tema-b)

## Strumenti

Gli strumenti diagnostici e le letture di trasporto e banco accettano un oggetto vuoto. Prima di una scrittura leggere `transport_state` o `tracks_list` e passare il `context` restituito. Gli schemi completi si ottengono con `tools/list`.

| Nome | Informazioni restituite |
| --- | --- |
| `server_info` | Identità, versione, protocollo negoziato, architettura, modalità di compilazione e runtime incorporato o in uso |
| `system_info` | Windows, architetture, processori logici disponibili, frequenza del timer, capacità CPU da CPUID e intrinsics utilizzabili dal processo |
| `diagnostics` | Stato del protocollo, trasporto, verifica WinMM, conteggi leggibili ed eventuali errori, stato del bridge |
| `midi_list_devices` | Ingressi e uscite WinMM, con nomi Unicode, indici di scansione ed eventuali codici di errore per indice |
| `cubase_status` | Esito di un nuovo handshake, applicazione e versione, porte MIDI, capacità della mapping page e leggibilità del canale selezionato |
| `transport_state` | Play, stop, registrazione, ciclo, metronomo, BPM e tre posizioni nel formato temporale primario di Cubase |
| `transport_play`, `transport_stop`, `transport_record` | Avvio e arresto verificati con i valori del trasporto. Per registrare occorre la conferma esplicita dell’utente e `confirmed: true` |
| `transport_set_cycle`, `transport_set_metronome`, `transport_set_tempo` | Impostazione e rilettura di `enabled` o `bpm` |
| `project_locate` | Imposta `cursor`, `left` o `right` a trasporto fermo. Richiede `time` e il `format` ricevuto dalla DAW |
| `tracks_list`, `tracks_bank` | Finestra di otto canali visibili con nomi, ID e selezione. Spostamenti con `next`, `previous` e `first` |
| `track_select` | Seleziona per `channelId` e verifica l’ID attivo in Cubase |
| `track_create`, `track_create_verify` | Richiede una traccia MIDI o audio mono. Dopo l’eventuale dialogo di Cubase, la ricevuta permette di verificare il nuovo ID senza ripetere la creazione |
| `mixconsole_channels`, `mixconsole_bank`, `mixconsole_select` | Elenca i canali visibili nel banco del mixer, inclusi i bus di ingresso e uscita. Sposta il banco o seleziona il canale per ID |
| `mixconsole_read` | Legge una sezione del canale selezionato. Sezioni disponibili: `channel`, `eq`, `gate`, `compressor`, `tools`, `saturator`, `limiter`, `sends` |
| `mixconsole_set` | Imposta un solo controllo e restituisce il valore riletto. Richiede `context`, `channelId`, `parameter`, `binding` e il valore normalizzato `value` |
| `mixconsole_meters` | Legge i campioni VU, massimo, picco, clip e i primi due canali di misura, con disponibilità e orario del callback |
| `vst_slots` | Scopre gli slot sul canale selezionato e riporta stato, nome, produttore, versione, formato e identificatore di istanza |
| `vst_parameters`, `vst_parameter_read` | Elenca i parametri per pagina o legge un indice. Restituisce titolo, valore normalizzato, valore nella scala del plugin, display, unità disponibili e binding |
| `vst_parameter_set` | Imposta un parametro scrivibile usando gli identificatori osservati e verifica il valore effettivo in Cubase |
| `midi_compose` | Genera un’anteprima in memoria e restituisce canale, altezza, velocity, posizione e durata di ogni nota a 480 tick per quarto |
| `midi_record_targets`, `midi_track_route` | Rileva ID, armamento e routing delle tracce. Imposta e rilegge ingresso, uscita o canale della traccia MIDI selezionata |
| `midi_record_composition` | Registra simultaneamente le voci sulle tracce armate dopo conferma esplicita e arresta il trasporto |
| `midi_readback` | Riproduce le parti su una porta di ritorno dedicata. Restituisce note ricevute, differenze temporali e stato del confronto |
| `automation_state`, `automation_set` | Legge Read e Write del canale selezionato. Modifica un interruttore a trasporto fermo con conferma |
| `automation_vst_bindings` | Individua i controlli continui assegnati al banco dell’istanza insert o strumento selezionata |
| `automation_write_curve`, `automation_read_curve` | Scrive una curva lineare, esponenziale o sinusoidale sul binding scelto entro l’intervallo autorizzato. In una riproduzione successiva acquisisce posizione, valore e display di Cubase |
| `arrangement_state`, `arrangement_section_add`, `arrangement_section_recall` | Legge locatori e disponibilità dei comandi. Inserisce un marker di ciclo e richiama i marker numerati da 1 a 9 |
| `arrangement_chain_observe`, `arrangement_event_trigger` | Osserva il salto della catena nella sezione attesa. Richiede un evento numerato solo se il relativo comando è disponibile nella DAW |
| `editing_selection`, `editing_apply` | Misura i bordi della selezione con i locatori. Duplica, sposta al cursore o divide gli eventi selezionati e rilegge i bordi risultanti |
| `recording_state`, `recording_set` | Legge trasporto, armamento e monitor per traccia, più livello e clip disponibili sul canale selezionato. Prepara le tracce per ID |
| `recording_start`, `recording_punch_locate` | Avvia una presa singola, multitraccia o in ciclo sulle sole tracce autorizzate. Localizza i punti di punch in e out. `transport_stop` termina la presa |
| `snapshot_capture`, `snapshot_list`, `snapshot_get` | Acquisisce da 1 a 32 controlli per ID, elenca gli snapshot locali e rilegge un’acquisizione per ID |
| `snapshot_compare`, `snapshot_restore` | Confronta A/B mostrando identità, valore e display. Ripristina tutti i controlli o le sole `keys` scelte e restituisce il giornale e le letture di verifica |
| `workflow_plan`, `workflow_validate` | Pianifica passi ordinati con valori iniziali e obiettivi e ne verifica le precondizioni in Cubase |
| `workflow_run`, `workflow_status`, `workflow_list`, `workflow_recover` | Esegue, consulta o ritrova un piano. Dopo un’interruzione permette la ripresa o il rollback in ordine inverso |
| `mixing_analyze`, `mixing_balance_plan` | Legge i massimi campionati e il flag di clip sul canale selezionato in riproduzione. Prepara un piano di volume e panorama per tracce e gruppi accessibili |
| `supervision_read` | Cerca il modulo Loudness nell’insert richiesto e rilegge i risultati nativi, anche durante la riproduzione |
| `mastering_capture`, `mastering_compare` | Salva una misura a trasporto fermo, calcola il margine di guadagno rispetto a LUFS e true peak e confronta due acquisizioni o una traccia di riferimento |
| `mastering_chain_plan` | Prepara una sequenza verificabile di modifiche al bus misurato, a EQ, dinamica, processori stereo, saturazione, limiter e parametri VST disponibili |
| `project_discover`, `project_associate`, `project_track_inventory` | Osserva il progetto aperto, lo associa su conferma e ricostruisce l’inventario di tracce e canali |
| `midi_capture_playback` | Ascolta passivamente il ritorno durante il playback e confronta le note con la partitura attesa |
| `music_analyze_harmony`, `music_compare_voicings` | Analizza armonia, progressioni e conduzione delle voci in un documento musicale |
| `music_compose_phrase`, `music_compare_revisions`, `music_preview_midi` | Costruisce frasi, confronta revisioni per ID e restituisce l’anteprima MIDI con attacchi, durate e canali |
| `music_arrange_theme` | Orchestra un motivo in quattro sezioni su melodia, basso e pad, con revisioni selettive della velocity del pad e della densità del basso |
| `audio_compare_samples` | Confronta picco, RMS, cresta e correlazione di due finestre stereo, con unità e motivi delle metriche indisponibili |
| `production_validate` | Verifica piano e partitura in linea. Restituisce l’impronta del Blueprint, l’ordine delle fasi e le approvazioni mancanti |
| `production_run_offline` | Avvia o riprende la simulazione con `action`, `runId` e `maxStages`. Restituisce le fasi eseguite nella chiamata e il checkpoint salvato su disco |
| `music_harmonize_brief` | Genera due armonizzazioni dai brief in linea `melody` e `harmony`. Restituisce il tema, le partiture e le evidenze per battuta |
| `music_revise_harmony` | Riceve il risultato precedente in `proposals` e la modifica in `edit`. Restituisce le due proposte con la revisione applicata al documento e alla battuta richiesti |
| `music_compare_harmonizations` | Legge le revisioni in `proposals` e calcola la rubrica tecnica dagli eventi. La scelta musicale spetta al musicista |
| `production_preview` | Prepara l’anteprima offline nella modalità richiesta e indica le evidenze di routing, playback e audio ancora da raccogliere in Artist |
| `production_revise_theme_b` | Riceve la r3 di *Neon Dreams* e il suo Blueprint e restituisce la r4, l’anteprima e il confronto per nota |

Per confrontare un mix con la DAW, acquisire uno snapshot A, effettuare le modifiche e acquisire B con gli stessi target. Passare i due ID a `snapshot_compare`. Per applicare solo alcune differenze, passare le relative chiavi di A a `snapshot_restore` con il contesto corrente e la conferma. Gli snapshot e i giornali sono salvati in `%LOCALAPPDATA%\CubaseMCP\studio`. La variabile `CUBASEMCP_STATE_DIR` permette di scegliere un archivio diverso. [Esempi e limiti operativi](docs/VERIFICA_0.8.md)

Per comporre, scegliere la tonica MIDI e una scala tra maggiore, minore naturale, dorica e misolidia. Assegnare un grado della scala a ciascuna misura e un pattern di 16 sedicesimi a ogni voce. Sono disponibili accordi, basso, arpeggio, melodia e batteria. Il sequencer usa misure in 4/4 a tempo fisso. [Esempio completo utilizzato in Artist](docs/VERIFICA_0.6.md#partitura)

Per modificare un plugin, leggere `context` e `selectedId` da `mixconsole_channels`. Passarli come `context` e `channelId` a `vst_slots` con `offset` uguale a 0. Usare `nextOffset` fino a `null`. Copiare `slot` e `instance` dal plugin scelto in `vst_parameters`, quindi passare `index`, `binding` e il valore normalizzato desiderato a `vst_parameter_set`. Una successiva chiamata a `vst_parameter_read` interroga nuovamente il plugin. [Procedura e valori osservati](docs/VERIFICA_0.5.md)

Per cambiare il volume, usare `mixconsole_channels`, selezionare il canale con `mixconsole_select` e leggere la sezione `channel`. Copiare `parameter` e `binding` del fader disponibile in `mixconsole_set`. Il valore in ingresso va da 0 a 1 e il campo `display` contiene la rappresentazione di Cubase. Nei controlli di tipo `switch` usare 0 oppure 1. Le mandate diventano disponibili dopo l’assegnazione di una destinazione in Cubase. [Esempio e risultati misurati](docs/VERIFICA_0.4.md)

## Collegare Cubase Artist

1. Avviare loopMIDI e creare le due porte virtuali `CubaseMCP Control In` e `CubaseMCP Control Out`.
2. Eseguire `& $server --install-bridge` nel profilo Windows usato da Cubase. L’installer riconosce le copie ufficiali dalla 0.2 alla 0.7 tramite SHA-256. Se Cubase è aperto, usare **Ricarica** in **Impostazioni → Periferiche esterne → Script MIDI Remote**.
3. Avviare Cubase Artist e aprire un progetto di prova. Nella zona MIDI Remote controllare che compaiano il controller **CubaseMCP – Bridge** e la pagina **Bridge**.
4. Eseguire `& $server --probe`, oppure invocare `cubase_status` da Codex. Una risposta con `connectionVerified: true` include le capacità rilevate durante quella richiesta. Selezionando una traccia audio si può verificare l’accesso al canale. [Installazione e collaudo](docs/CUBASE_INTEGRATION.md)

## Riprodurre il collaudo

Occorrono l'SDK .NET 10.0.302 o una patch della stessa feature band, MSVC x64 con il carico di lavoro C++ desktop e Windows SDK. Il ripristino della soluzione acquisisce i pack Microsoft e xUnit per gli unit test. La diagnostica e l’inventario funzionano anche a DAW chiusa. Il test con il client richiede Codex CLI.

```powershell
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
```

La suite xUnit verifica il preflight e la ripresa del Blueprint, le misure audio, il formato SysEx, le risposte obsolete o incompatibili, il ripristino della connessione e l’installazione del driver. Per interrompere la simulazione locale, premere **Ctrl+C**. Per riprenderla, usare `--run-blueprint-offline` con `resume`, lo stesso ID, la stessa partitura e lo stesso archivio. In caso di conflitto, ripristinare prima la condizione attesa. Se manca ancora la ricevuta della presa, fornire di nuovo l’approvazione simulata. Per il collaudo di integrazione con un progetto aperto il runner accetta `--require-bridge`. [Prova offline 1.7](docs/PIANO_1.7.md) · [Collaudo completo della release 1.0](docs/VERIFICA_1.0.md)

Il runner in `tests/CubaseMCP.Tests` esegue i test di integrazione su pipe reali e confronta i conteggi con chiamate WinMM indipendenti. Con `--codex` registra il server in una directory temporanea e lo invoca tramite l'app-server in una sessione effimera. [Interfaccia app-server](https://developers.openai.com/codex/app-server/)

Per la prova di stabilità lasciare fermo il trasporto. Per ripetere la presa o la prova di interruzione, usare separatamente le modalità `--production-take` e `--interrupt-master` sulla copia predisposta. Il verbale descrive routing, conferme e criteri di lettura per entrambe. [Riprodurre le prove su Artist](docs/VERIFICA_1.0.md#ripetere-le-prove)

## Sorgenti e licenza

I sorgenti adottano tre spazi per livello e i commenti XML standard di C#. La build genera il file di documentazione accanto a ciascun assembly. I tipi pubblici sono documentati in inglese e quelli interni in italiano. [Requisiti non funzionali](docs/REQUIREMENTS.md#requisiti-non-funzionali)

CubaseMCP è distribuito con licenza MIT. Copyright © 2026 Riccardo Mariotti. [Testo della licenza](LICENSE)

## Documentazione

- [Architettura](docs/ARCHITECTURE.md) e [decisioni](docs/DECISIONS.md)
- [Requisiti e rilievo della workstation](docs/REQUIREMENTS.md)
- [Protocollo e messaggi di esempio](docs/MCP_PROTOCOL.md)
- [Protocollo MIDI](docs/MIDI_PROTOCOL.md), [collaudo del bridge 0.2](docs/CUBASE_INTEGRATION.md) e [collaudo dei comandi 0.3](docs/VERIFICA_0.3.md)
- [Matrice delle capacità](docs/CAPABILITIES.md) e [roadmap](docs/ROADMAP.md)
- [Esiti delle fasi A–F](docs/VERIFICA_0.1.md)
- [Regole del progetto](AGENTS.md)
