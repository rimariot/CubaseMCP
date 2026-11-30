# Piano di sviluppo 1.1 · Advanced Cubase Integration

**Proposta del 30 novembre 2026.** La prima milestone deve permettere al musicista di sapere quale progetto CubaseMCP può riconoscere, quali tracce e parti può osservare e quando serve una nuova associazione. Il primo incremento consegnabile è la discovery del progetto con associazione sicura. L'inventario della timeline dipende dall'esito di questa prova. [Visione 2.0, §§ 5, 11 e 14](VISION_2.0.md)

## Punto di partenza e tutela della 1.0.0

| Riferimento | Riscontro |
| --- | --- |
| Prodotto finito | Il tag annotato `v1.0.0` punta al commit `b3826345f8ad867cc230dec014a4d0f1f7c103a4`. Il punto di partenza del piano è `main` a `57e767f`. Dal tag sono cambiati il README e la documentazione, con l'aggiunta del manuale e della visione. |
| Distribuzione disponibile | Lo ZIP locale in `artifacts/1.0.0` e l'EXE in `estratto` hanno SHA-256 corrispondenti al verbale. Il verbale riporta 66 strumenti MCP, 79 test xUnit, 191 verifiche di integrazione e 40 note rilette su 40 nella presa di prova. Questi sono risultati storici su Artist 16.0.5. [Verbale 1.0](VERIFICA_1.0.md) |
| Ambiente ispezionato | SDK .NET `10.0.302`. Nella cartella utente dei Driver Scripts di Cubase è presente `.api/v1/midiremote_api_v1.d.ts`, SHA-256 `5C179361ABFB3F31A0477DFAFC8525E1164A63654AE8A0EDDA8045CE3E2ED1DB`. Vi compaiono i callback di attivazione, i banchi mixer, i command binding e le query di identità degli oggetti DirectAccess. La persistenza dell'identità di un progetto resta da provare in Artist. |

Sviluppare in un branch dedicato dal commit di partenza, con incrementi piccoli e verificabili. Usare il tag, il pacchetto, i manifesti, i verbali e la guida 1.0 come riferimenti di regressione. Lo script di packaging ricava la destinazione da `Directory.Build.props` e sostituisce lo ZIP esistente. Per ripetere il packaging della baseline usare un worktree separato del tag. Per le build sperimentali pubblicare in una directory 1.1 distinta, con un proprio `CUBASEMCP_STATE_DIR`. Assegnare la versione di rilascio alla candidata dopo il collaudo. [Script di distribuzione](../eng/Publish-Release.ps1) · [Regole di sviluppo](../AGENTS.md)

## Confini dell'intervento

| Componente esistente | Comportamento da riusare nella 1.1 |
| --- | --- |
| [McpSession](../src/CubaseMCP/Protocol/McpSession.cs) e [ToolRegistry](../src/CubaseMCP/Protocol/ToolRegistry.cs) | Gestiscono STDIO, cancellazione, schemi e riserva della DAW fra processi. Introdurre un contratto di discovery versionato e additivo dopo la prova di fattibilità. Conservare nomi, argomenti, risposte e ordine relativo dei 66 strumenti. |
| [BridgeProbe](../src/CubaseMCP/Cubase/BridgeProbe.cs), [ProjectProtocol](../src/CubaseMCP/Cubase/ProjectProtocol.cs), [WinMmBridgeTransport](../src/CubaseMCP/Midi/WinMmBridgeTransport.cs) e [bridge ES5](../src/CubaseMCP/Resources/CubaseMCP_Bridge.js) | L'handshake correlato espone host, versione e capacità. `activeProject` è nullo. Il bridge genera `context` all'attivazione della pagina e lo svuota alla disattivazione. Riusare correlazione e controlli nel callback che precede l'azione. Per l'inventario prevedere pagine entro i limiti dei frame, 2.048 byte in richiesta e 8.192 in risposta. |
| [ComposerSession](../src/CubaseMCP/Midi/ComposerSession.cs) e [NoteReadback](../src/CubaseMCP/Midi/NoteReadback.cs) | Il ritorno MIDI consente il confronto delle note riprodotte in una finestra. La lettura diretta degli eventi di una singola parte richiede una prova distinta. Conservare la separazione delle porte di controllo, note e playback. |
| [StudioSession](../src/CubaseMCP/Studio/StudioSession.cs), [StudioHost](../src/CubaseMCP/Studio/StudioHost.cs) e [AudioSession](../src/CubaseMCP/Studio/AudioSession.cs) | I workflow hanno contesto, precondizioni, verifica dei binding e giornale. Qualificare il comportamento di `rebind` con giornali 1.0. Lo snapshot recupera i parametri acquisiti. Per recuperare parti e media serve una copia del progetto verificata. |

## Sequenza di sviluppo

### 1. Fissare una baseline ripetibile

Nel worktree di `v1.0.0` eseguire build Release e xUnit, verificare l'XML generato, creare lo ZIP Native AOT e avviare l'EXE estratto con il runner. Conservare commit, versioni, esiti e digest della nuova build nella directory del collaudo. La configurazione con `--expect-aot` verifica il binario anche a DAW chiusa. La prova su workstation aggiunge `--require-bridge --codex --stability`, con progetto di prova aperto e trasporto fermo. Il README riporta i comandi completi. [Riprodurre il collaudo](../README.md#riprodurre-il-collaudo)

Registrare il catalogo e gli schemi 1.0 per entrambe le revisioni MCP supportate. Il runner attuale controlla l'elenco esatto in ordine e, con Artist, il bridge 0.8.0 sul protocollo wire 1. Conservare quel test sul prodotto stabile. Per la candidata verificare ogni contratto storico e controllare a parte le aggiunte. Provare anche la candidata con il bridge 0.8.0 e rendere esplicita ogni capacità nuova indisponibile. [Runner di integrazione](../tests/CubaseMCP.Tests/Program.cs)

### 2. Misurare la fattibilità su due copie di collaudo

Preparare in Artist due progetti A e B in directory distinte con lo stesso nome, tracce omonime e parti note. Annotare per ciascuno il contenuto atteso dalla finestra Progetto, inclusa una traccia o parte di controllo estranea al bersaglio. Predisporre più di otto tracce per attraversare il limite del banco. Eseguire le prove con l'originale del musicista al sicuro e trasporto inizialmente fermo.

Per ogni riga registrare versione ed edizione dell'host, bridge, simbolo o comando candidato, disponibilità runtime, risultato osservato, effetto collaterale e riferimento al riscontro indipendente. Cercare nell'ordine MIDI Remote, DirectAccess, command binding, registrazione MIDI quando pertinente e funzioni native. Le dichiarazioni installate e i riferimenti Steinberg guidano la ricerca. [MIDI Remote](https://steinbergmedia.github.io/midiremote_api_doc/) · [DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/) · [Command binding](https://steinbergmedia.github.io/midiremote_api_doc/examples/commandbindings/)

| Capacità | Esperimento e criterio di accettazione |
| --- | --- |
| Identità e associazione | Confrontare handshake, `context` e identificatori candidati in A → B → A, dopo chiusura e riapertura di A, cambio mapping e ricarica del bridge. Annotare quale progetto è attivo in Cubase a ogni passaggio. Accettare un'identità persistente solo se distingue A da B e riconosce A riaperto. Una copia fisica deve richiedere disambiguazione se eredita lo stesso ID. |
| Inventario | Confrontare banco tracce e banco MixConsole con le rispettive viste. Provare banco iniziale, successivo e finale, tracce nascoste, nomi duplicati, rinomina e cambio selezione durante la scansione. Riportare origine, ambito, campi mancanti e copertura di ogni pagina. Una scansione interrotta o incoerente deve risultare parziale. |
| Timeline e parti | Confrontare traccia, formato temporale e intervallo di parti note con la finestra Progetto. Ripetere con selezione vuota, multipla e con due parti sugli stessi bordi in tracce diverse. `Locators to Selection` modifica i locatori e può restituire l'estensione aggregata. Usarlo solo in una prova che preveda il ripristino. Registrare se Artist permette enumerazione, selezione univoca o soltanto osservazione assistita. [Collaudo dell'editing selezionato](VERIFICA_0.7.md) |
| Copia, salvataggio e recupero | Su A predisporre una copia con le risorse necessarie. Annotare una modifica reversibile, salvare col percorso candidato, riaprire la copia e confrontare la modifica e la parte di controllo. Qualificare separatamente il comando, l'eventuale dialogo e la conferma manuale in Artist. Un esito incerto impone ispezione prima di un altro tentativo. |
| Rischi anticipati della 1.2 | Su materiale noto confrontare le note dell'editor con il ritorno MIDI, verificare se esiste una via documentata per creare una parte nel punto atteso e confrontare slot, istanza e routing con una traccia strumento del template. Annotare a parte disponibilità di caricamento e preset. Consegnare gli esiti alla 1.2 per decidere fra percorso automatico e assistito. |

### 3. Consegnare discovery e associazione sicura

Usare i risultati sull'identità per scegliere il contratto minimo. La lettura deve restituire host e versione, fonte dell'edizione, capacità disponibili, contesto attivo, identità del progetto quando osservabile, grado e motivo dell'associazione. Mantenere distinta l'identità logica scelta dall'utente dagli ID runtime di canali, parti e binding. Una risposta parziale deve distinguere un insieme osservato vuoto da un dato inaccessibile.

Se Artist non espone un'identità persistente affidabile, limitare l'associazione alla sessione assistita. Dopo riapertura, disconnessione o riattivazione, invalidare i riferimenti e richiedere una nuova associazione esplicita. Se il cambio A → B può passare inosservato, rendere disponibile solo l'osservazione per i percorsi che richiedono quella garanzia. Prima di ogni scrittura o ripresa del nuovo percorso rileggere progetto, contesto e target sotto la riserva esistente. Anche dopo un'associazione esplicita, una selezione o un binding cambiato richiede nuova risoluzione.

Provare con xUnit un cambio fra lettura e invio, un giornale storico privo dell'identità nuova, cancellazione e timeout prima e dopo l'invio. Verificare con un trasporto simulato che un target ambiguo produca **zero comandi di modifica**. Registrare separatamente richiesta, invio, conferma, verifica, fallimento ed esito sconosciuto. Dopo un invio senza risposta, riconciliare con una lettura indipendente prima di qualsiasi ripetizione. In Artist ripetere il tentativo di ripresa su B e controllare entrambi i progetti.

Chiudere questo primo incremento acquisendo dal client la risposta con A associato, dopo il tentativo di ripresa su B omonimo e a bridge scollegato. Collegare ciascuna risposta alla prova Artist corrispondente. Questi esempi fissano il contratto su cui costruire l'inventario.

### 4. Estendere l'inventario e qualificare la timeline

Procedere dopo la prova dell'associazione. Restituire prima il banco e la selezione osservabili attraverso le letture esistenti. Aggiungere paginazione o accesso alle parti solo per i percorsi dimostrati. Per ogni intervallo riportare unità, formato e precisione forniti dall'host. Se il contratto usa intervalli semiaperti, esplicitare la conversione. Verificare copertura e limiti con le copie A e B.

Una navigazione che sposta banco, selezione, cursore o locatori è un'operazione con effetti sul progetto o sulla sessione. Usare la riserva, registrare i valori iniziali e verificare quelli finali. Ripristinare sullo stesso target solo se il contesto e le precondizioni lo consentono. Se l'utente cambia progetto o interviene nel frattempo, interrompere e riportare lo stato parziale. Per ogni capacità irraggiungibile indicare il passaggio assistito ripetibile o escluderla dal perimetro qualificato.

## Decisione di fine milestone

Il secondo incremento ha qualificato l'inventario delle due zone MIDI Remote e la misura assistita dei bordi di una selezione. Gli esperimenti sulle parti coincidenti e sulla visibilità definiscono la copertura utilizzabile dagli incrementi successivi. [Verbale inventario e timeline](VERIFICA_1.1_INVENTARIO.md)

Il terzo incremento ha verificato in Artist il backup con due WAV esterni, il salvataggio di uno spostamento e la riapertura a freddo della copia con le sorgenti isolate. Il Pool ha risolto entrambi i WAV nella copia, la MixConsole ha mostrato segnale e la riga info ha confermato i bordi del bersaglio e del controllo. La riapertura dell'originale ha restituito le posizioni iniziali. Per questi media il criterio di protezione della copia è soddisfatto tramite i comandi nativi e la conferma in Artist. L'automazione del salvataggio via MCP resta da qualificare. [Verbale copia, salvataggio e recupero](VERIFICA_1.1_RECUPERO.md)

Il quarto incremento ha verificato i criteri tecnici nel perimetro assistito. Passando da A a B omonimo, la candidata ha perso l'associazione con A. Anche la riapertura di A richiede una nuova conferma. Il confronto con l'Editor elenco ha verificato 40 note su 40 in riproduzione. Artist ha conservato una parte vuota creata alle misure 13–15 e ha caricato «Basic Saw Bass» su una nuova traccia con istanza Retrologue distinta. Per la 1.2 il musicista identifica la parte, conferma routing e preset nell'Inspector o nell'editor e salva dalla DAW. La candidata rifiuta `project_save` prima dell'invio. Il 30 novembre 2026 il responsabile ha approvato la chiusura della 1.1 con questi limiti. [Decisione registrata](DECISIONS.md#chiusura-della-milestone-11-nel-perimetro-assistito) · [Verbale di chiusura](VERIFICA_1.1_CHIUSURA.md) · [Piano della 1.2](PIANO_1.2.md)

- **Evidenze da consegnare.** Aggiornare la matrice con una sezione 1.1 datata che distingua capacità documentate, implementate, collaudate, sperimentali e non supportate. Per ogni voce collegare fonte, via d'accesso, esperimento e limite. Redigere un verbale 1.1 con risultati distinti per xUnit, trasporto simulato, EXE Native AOT estratto, client Codex e Artist reale. [Matrice di partenza](CAPABILITIES.md)
- **Avanzamento alla 1.2.** Richiede regressioni dei contratti 1.0 superate, inventario confrontato con Artist e copertura dichiarata, esiti ripetibili per identità e timeline, protezione della copia dimostrata e zero riprese automatiche su target ambiguo. Un percorso assistito deve descrivere il gesto del musicista, il riscontro successivo e i limiti entro cui può proseguire.
- **Arresto o riduzione del perimetro.** Una scrittura su B destinata ad A, una ripetizione dopo esito sconosciuto o un ripristino sul progetto sbagliato bloccano la candidata. Se mancano riscontri per una funzione essenziale, sottoporre il perimetro ridotto al responsabile prima di dichiarare chiusa la milestone. Riesaminare in quella sede le priorità 1.2 su parti, note, strumenti e salvataggio. Il motore teorico e la composizione avanzata appartengono alle milestone successive.

Le prove di registrazione e le operazioni distruttive o massive richiedono conferma esplicita. Le modifiche all'installazione di Cubase o al bridge installato, le nuove dipendenze e la pubblicazione seguono le autorizzazioni del progetto.
