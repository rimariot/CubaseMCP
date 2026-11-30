# Milestone 1.1 · Verifica di chiusura e rischi per la 1.2

**30 novembre 2026, Cubase Artist 16.0.5 su Windows x64.** Il responsabile del progetto ha approvato la chiusura della milestone 1.1 nel perimetro assistito verificato. Il musicista identifica la copia, seleziona la parte e verifica il salvataggio alla riapertura. Il server può osservare l'attivazione, misurare la selezione e impedire la ripresa di un workflow ambiguo. L'identità persistente del progetto, l'accesso diretto alle singole parti e il salvataggio via MCP restano aperti. [Decisione di chiusura](DECISIONS.md#chiusura-della-milestone-11-nel-perimetro-assistito) · [Criteri del piano](PIANO_1.1.md) · [Priorità della visione](VISION_2.0.md)

## Criteri e prove

| Criterio | Esito e condizioni |
| --- | --- |
| Compatibilità con la 1.0.0 | Build Release con zero avvisi ed errori e XML generato. Superati 101 test xUnit. L'EXE Native AOT estratto espone 69 strumenti. Il confronto con l'EXE stabile ha verificato tutti i campi e l'ordine dei primi 66 per MCP `2025-11-25` e `2026-07-28`. Il runner STDIO con Artist e con il client Codex ha superato 202 verifiche complessive usando il bridge installato 0.8.0, wire 1. [Baseline](VERIFICA_1.1_DISCOVERY.md) |
| Cambio progetto e ripresa | In una sola connessione STDIO, il runner ha verificato A associato, B omonimo disassociato, Hub senza contesto e A riaperto con una nuova attivazione. Due tentativi espliciti di ripresa rifiutati. I test con trasporto simulato contano zero comandi di modifica su target ambiguo. [Test di protezione](../tests/CubaseMCP.UnitTests/ProjectDiscoveryTests.cs) |
| Inventario con copertura dichiarata | Nel secondo incremento il bridge di sviluppo 0.9.0 ha restituito 33 canali tracce e 34 MixConsole, cinque pagine per vista. Rinomina e cambio selezione hanno interrotto la scansione. La copertura arriva a 64 canali per zona, con sentinella sul successivo. Lo 0.8.0 installato espone solo il banco corrente, con esito parziale. [Confronto con Artist](VERIFICA_1.1_INVENTARIO.md) |
| Timeline ripetibile | Confermati i bordi della parte selezionata e il ripristino di cursore e locatori. Due parti coincidenti su tracce diverse restituiscono gli stessi bordi. Traccia di appartenenza, cardinalità e identità dell'oggetto richiedono riscontro nella finestra Progetto. [Prova delle selezioni](VERIFICA_1.1_INVENTARIO.md) |
| Protezione della copia e recupero | Nel terzo incremento Artist ha riaperto a freddo il backup con le sorgenti isolate. Il Pool ha risolto entrambi i WAV nella copia, il meter ha mostrato segnale e la riga info ha confermato bersaglio e controllo. L'originale ha conservato i bordi iniziali. La prova copre audio su file. Nel quarto incremento è stata riaperta anche una parte MIDI creata nella copia. [Backup e recupero](VERIFICA_1.1_RECUPERO.md) |

### Due copie con lo stesso nome

Il controllo precedente accettava su B il solo valore `automaticResumeAllowed=false`, presente anche su A associato. Il runner ora richiede un contesto valido diverso da A, `state=unbound`, `logicalProjectId=null` e la protezione di sola osservazione. Richiede una terza attivazione alla riapertura di A. Per ripetere la prova usare `--association-lab` con un giornale 1.0 copiato e mantenere la stessa connessione. Controllare ogni percorso nel selettore di Artist e attendere che l'handshake confermi il bridge prima di validare un progetto aperto. [Runner](../tests/CubaseMCP.Tests/ProjectAssociationCheck.cs) · [Comandi di laboratorio](VERIFICA_1.1_DISCOVERY.md)

| Passaggio osservato in Artist | Risposta della candidata |
| --- | --- |
| A, `Omonimo/Rischi strumenti.cpr` | `verified/assisted`, identità dichiarata `laboratorio-A`, contesto `1796065847793-9823055015276816`. |
| B, `Strumenti/Rischi strumenti.cpr` | `verified/unbound`, contesto `1796065936245-13318591737303143`. «Bongos» aveva lo stesso ID in entrambe le copie. `workflow_recover` con conferma ha restituito `failed/project_identity_unverified`. |
| Progetti chiusi, Hub visibile | `unavailable/timeout`, contesto e capacità nulli, protezione attiva. |
| A riaperto dal percorso iniziale | `verified/unbound`, contesto `1796066002859-9801414415784182`. Una nuova richiesta di ripresa è stata rifiutata con lo stesso motivo. |

Un primo passaggio, verificato durante il caricamento di B, ha restituito `unavailable/timeout`. Il runner si è fermato prima di chiedere la ripresa. La sequenza completa sopra è stata eseguita dopo l'handshake. Al termine, i due CPR avevano ancora lo stesso SHA-256 e il giornale coincideva con la copia 1.0. Il primo incremento aveva provato anche l'attivazione diretta da A a B e la ricarica dello script. Il bridge installato ha una sola pagina di mapping, perciò la commutazione fra due sue pagine distinte resta senza prova. [Verbale discovery](VERIFICA_1.1_DISCOVERY.md)

## Note e parti MIDI

Sulla copia «Rischi MIDI», in 4/4 a 120 BPM, sono state controllate le due tracce MIDI con ingressi «CubaseMCP Notes 1» e «CubaseMCP Notes 2» e uscita «CubaseMCP Playback» sui canali 1 e 2. Prima della riproduzione è stata disarmata la traccia selezionata. La rilettura ha confermato registrazione e monitor disinseriti su entrambe. Il confronto usa la frase di quattro misure già registrata nel progetto. I comandi che avviano il trasporto o spostano i locatori sono stati esercitati dal client MCP installato sulla copia identificata in Artist. La sessione candidata usata per la prova di associazione resta protetta dalle scritture. [Frase di riferimento](VERIFICA_0.6.md) · [Contratto della sessione protetta](VERIFICA_1.1_DISCOVERY.md)

| Osservazione | Risultato |
| --- | --- |
| «MIDI → Apri l'Editor elenco», una parte alla volta | 24 note di accordi sul canale 1, con velocity 90 e 78, e 16 note di basso sul canale 2, con velocity 104 e 92. L'accordo iniziale è Do–Mi–Sol (60, 64, 67), il basso parte da 48. Entrambe le parti vanno da `5.1.1.0` a `11.1.1.0`. La frase suona nelle misure 6–9. |
| `midi_readback` dalla misura 6 | 40 attese, 40 osservate, zero attacchi o rilasci spaiati. Scarti massimi di 2,90 ms sull'attacco e 5 ms sulla durata, con tolleranza 60 ms. Il ritorno misura le note riprodotte sulla porta configurata. Per attribuirle a una parte o modificarne gli eventi occorre identificarla nell'editor. |
| Creazione di una parte vuota | In Progetto, usare Disegno su «MIDI 01» alla misura 13 e impostare «Fine» a `15.1.1.0` nella riga info. Sulla parte selezionata, `editing_selection` ha riletto `13.1.1.0` e `15.1.1.0`. Ripristinati e verificati cursore `6.1.1.0` e locatori entrambi a `1.1.1.0` nello stesso contesto. Dopo il salvataggio e la riapertura, la riga info mostrava ancora due misure e l'Editor elenco era vuoto. |

Per la 1.2 è ripetibile il controllo del materiale suonato usando una finestra e un routing noti. Per creare una parte in un punto preciso e verificarne il contenuto serve il gesto in Artist. I comandi di editing disponibili operano sulla selezione. Il catalogo provato non espone creazione per ID né enumerazione delle note della singola parte. [Creazione con Disegno nel manuale Steinberg](https://www.steinberg.help/r/cubase-pro/16.0/en/cubase_nuendo/topics/parts_events/parts_events_midi_parts_creating_t.html) · [Limiti dell'editing selezionato](VERIFICA_0.7.md)

## Strumenti, routing e preset

| Traccia nella copia Classic House | Riscontro in Artist | Risposta MCP |
| --- | --- | --- |
| Classic House Stabs | Inspector con «All MIDI Inputs», HALion Sonic e canale 1. Aperto HALion Sonic 7, lo slot S1 mostrava «House Piano Chords». | `vst_slots` ha letto HALion Sonic 7.5.10.1206 caricato. `instance` e `parameterCount` sono rimasti nulli anche con l'editor aperto. `midi_record_targets` non ha esposto il routing MIDI di questa traccia strumento. |
| Bass del template | Inspector con «All MIDI Inputs», Retrologue e canale 1. | Retrologue 2.5.0.1062, istanza `instrument:1411:4038BD9A2D78745FA3DC3CB28C6CBA6`, 420 parametri. «Master Volume», indice 0 e tag 4201, letto a 0,5 (0,0 dB). Dopo la selezione di Bass la richiesta sul precedente canale ha restituito `failed/channel_selection_changed`. |
| Nuova traccia con Basic Saw Bass | Da Media → VST Instrument, trascinato il preset Retrologue sotto l'ultima traccia. La traccia aggiunta ha portato il totale da 8 a 9. Inspector ed editor «03 – Retrologue» mostravano «Basic Saw Bass». | Nuovo canale e nuova istanza `instrument:2854:9C7D4DCBBE645F76D5F6884D79C10CD`, 420 parametri. Riletto il volume e riselezionato Bass, che conservava la propria istanza. |

Per la 1.2 si può verificare lo slot dopo il caricamento assistito e leggere un parametro quando l'istanza è disponibile. Il nome del preset e il routing vanno verificati in Artist. Le dichiarazioni MIDI Remote v1 installate comprendono `mInstrumentPluginSlot`, `getPluginCollectionByIndex` e `trySetSlotPlugin`. Un caricamento generico via MCP e la scelta automatica del preset restano da dimostrare. [Procedura Steinberg per i preset](https://www.steinberg.help/r/cubase-pro/16.0/en/cubase_nuendo/topics/mediabay/mediabay_loading_instrument_presets_t.html) · [Fonti MIDI Remote della workstation](PIANO_1.1.md)

## Salvataggio via MCP

Con la nuova parte ancora da salvare, l'EXE candidato ha eseguito `tools/list` e `project_discover` nella stessa connessione STDIO. Artist era collegato tramite il bridge installato 0.8.0. La richiesta `tools/call` per `project_save` ha restituito JSON-RPC `-32602`, «Missing or unknown tool name.». Il server ha rifiutato la richiesta prima dell'invio alla DAW. Il digest del CPR era identico prima e dopo.

Sulla stessa copia, «File → Salva» ha cambiato il digest. Dopo chiusura e riapertura dal percorso verificato, Artist mostrava la parte vuota e i suoi bordi. Per la 1.2 il salvataggio qualificato richiede quindi il comando del musicista e la rilettura dopo la riapertura. `makeCommandBinding` è documentato. Un binding di laboratorio per «File → Salva» non è stato installato o eseguito. La prova negativa riguarda il catalogo corrente. [Salvataggio e recupero delle risorse](VERIFICA_1.1_RECUPERO.md)

## Integrità e riscontri locali

| Oggetto | SHA-256 verificato al termine |
| --- | --- |
| ZIP 1.0.0 | `E504481C119F2F9A1893FAB9DEF86EA43135D03DDCD6860BAE4256E7AE4F6885` |
| EXE stabile estratto | `25D4656C86C6E35D8F2C95013F23F13E567837956EC433B6421E93D5B69D6C24` |
| EXE candidato estratto | `7BB11438147C4EA11C3C9F6527E0DCA4CCE754520313FEABBC8B6637D8CAA674` |
| Bridge 0.8.0 installato | `A7AA8E8017861A272AF17D4D6073BC2370504129F31BC652AA1BAA81555E40F1` |
| CPR MIDI sorgente e copia prima del salvataggio nativo | `A53D57AF19A260CCDD0FE4FF16E69ECF5234179D904967AA2BE3097B41AA7D7A` |
| CPR MIDI salvato e riaperto | `08037A24D88207ED5B67D70FBB4A4B559FBD972368DD00F1602F78E81B7681FA` |
| CPR Classic House sorgente | `88FE09C1829D41CA6D08E99D5FEB8AC8EBC6F88FC7FA37E874CA97D920780199` |
| CPR omonimi A e B | `CA946E31845BCDEAFE993B73DBB024BF325DE014B3ED827207D9781C9078FB51` |
| Giornale 1.0 e sua copia di prova | `57A9FA9F9529ED4F21FF4A17856B21938C651FF8893F010C738354EF4FE71245` |

Il tag `v1.0.0` punta al commit `b3826345f8ad867cc230dec014a4d0f1f7c103a4`. Le acquisizioni di questa workstation sono sotto `artifacts/1.1/chiusura/`. I file `letture-midi.json`, `strumenti.json`, `preset-caricato.json`, `bass-dopo-caricamento.json` e `catalogo-salvataggio.json` conservano le risposte. Le immagini degli editor, della parte riaperta e del preset documentano il confronto visivo. I log `associazione-durante-caricamento.log`, `associazione-verificata.log` e `regressione-live-codex.log` distinguono l'arresto durante il caricamento, la sequenza completata e le verifiche di integrazione. [Verbale del prodotto stabile](VERIFICA_1.0.md)
