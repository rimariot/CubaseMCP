# Collegamento a Cubase Artist e collaudo 0.2

## Installazione

Per installare la distribuzione 1.0, configurare le porte e registrare l’eseguibile del pacchetto in Codex, seguire la [guida operativa](GUIDA_1.0.md). Il bridge incorporato si identifica come 0.8.0.

Il server 0.9.0 usa lo stesso script 0.8.0. Un handshake che riporta entrambe queste versioni è atteso. Per le misure di mastering aprire l’editor SuperVision sull’insert del bus selezionato, scegliere il modulo Loudness in LUFS e attivare il reset all’avvio e il mantenimento allo stop. [Procedura e prove](VERIFICA_0.9.md)

L’eseguibile 0.8 aggiorna il bridge ufficiale 0.7.0. Dopo la ricarica, verificare `bridgeVersion` uguale a `0.8.0`. Gli snapshot usano le due porte MIDI Remote di controllo. Per il confronto fra due acquisizioni salvate, la DAW può essere chiusa. [Collaudo 0.8](VERIFICA_0.8.md)

L’eseguibile 0.7 aggiorna anche lo script ufficiale 0.6.0. Per automazione, editing e Recording Assistant bastano le due porte di controllo. La configurazione degli ingressi di registrazione rimane quella scelta nella DAW. [Procedura ed esiti in Artist](VERIFICA_0.7.md)

Con l’eseguibile 0.3 `--install-bridge` riconosce e aggiorna il driver ufficiale 0.2.0. Una copia personalizzata è preservata. Le prove di trasporto e gestione tracce sono raccolte nel [verbale 0.3](VERIFICA_0.3.md).

L’installer 0.4 riconosce anche lo script ufficiale 0.3.0. Nel progetto di collaudo l’handshake ha restituito `bridgeVersion: "0.4.0"` e `hostVersion: "16.0.5"` dopo la ricarica in Cubase. [Controlli e misure MixConsole](VERIFICA_0.4.md)

L’eseguibile 0.5 aggiorna anche il bridge ufficiale 0.4.0. Dopo la ricarica, `cubase_status` restituisce `bridgeVersion` uguale a `0.5.0`. [Collaudo dei plugin](VERIFICA_0.5.md)

La 0.6 aggiorna il bridge ufficiale 0.5.0. Per registrare una composizione creare in loopMIDI una porta musicale `CubaseMCP Notes N` per ogni canale usato e un’unica `CubaseMCP Playback`. Assegnare a ciascuna traccia MIDI l’ingresso dedicato, l’uscita comune e il suo canale N. Tenere la porta di ritorno esclusa dagli ingressi monitorati. Se le porte vengono create a progetto aperto, aprire una volta i relativi menu nell’Inspector della traccia per rendere disponibili le nuove voci a DirectAccess. [Configurazione, partitura e rilettura](VERIFICA_0.6.md)

1. Avviare loopMIDI nella sessione Windows di Cubase. Nella scheda **Setup** aggiungere `CubaseMCP Control In` e `CubaseMCP Control Out`. Il server trasmette alla prima porta e ascolta sulla seconda. [loopMIDI, sito dell’autore](https://www.tobias-erichsen.de/software/loopmidi.html)
2. Eseguire `CubaseMCP.exe --install-bridge`. Il comando stampa il percorso installato. La radice è la cartella Documenti del profilo Windows corrente. Lo script si trova in `Steinberg\Cubase\MIDI Remote\Driver Scripts\Local\CubaseMCP\Bridge\CubaseMCP_Bridge.js`. Ripetendo il comando viene verificata l’uguaglianza del file già presente. In caso di contenuto diverso il comando segnala il conflitto e conserva il file locale.
3. Avviare Cubase e aprire un progetto. Nella zona MIDI Remote, il controller **CubaseMCP – Bridge** si associa alle porte per nome e pubblica la pagina **Bridge**. Le porte servono esclusivamente a questa coppia server/driver. [Guida MIDI Remote Steinberg](https://steinbergmedia.github.io/midiremote_api_doc/getting-started/)
4. Eseguire `CubaseMCP.exe --probe` oppure invocare `cubase_status` da Codex. Il comando locale emette un oggetto JSON e termina con codice 0 per una connessione verificata, 2 per una sonda senza esito positivo. Il comando senza argomenti avvia il server MCP su STDIO. [Formato e diagnostica](MIDI_PROTOCOL.md)

Se la sonda riporta `missing_port`, controllare con `midi_list_devices` l’ingresso Control Out e l’uscita Control In visti da Windows. Con `timeout`, controllare che sia aperto un progetto, che la pagina Bridge sia attiva e che il driver abbia entrambe le porte assegnate. Ripetere la chiamata dopo aver ripristinato il collegamento.

## Prova del 29 novembre 2026

Windows 11 x64, Cubase **Artist** verificato nel titolo della finestra e nell’Hub, versione **16.0.5** restituita da MIDI Remote. Installati loopMIDI 1.0.16.27 e il bridge incorporato 0.2.0. Il collaudo ha usato un progetto dedicato con una sola traccia audio vuota. Il trasporto è rimasto fermo per tutta la prova.

| Condizione | Risposta osservata |
| --- | --- |
| Due porte presenti, Cubase chiuso | `unavailable`, `reason: timeout`, `capabilities: null` |
| Cubase Artist Hub, nessun progetto aperto | `unavailable`, `reason: timeout` |
| Progetto vuoto con pagina Bridge attiva | Handshake verificato in 255,4 ms. Mapping, oggetti di trasporto e MixConsole, metodi di command binding e DirectAccess presenti. Radice del canale e conteggio parametri illeggibili |
| Stesso progetto con Audio 01 selezionata | Handshake verificato in 186,9 ms. Lettura della radice del canale selezionato e del conteggio dei suoi parametri riuscita |
| Client Codex con progetto attivo | Tutti e cinque gli strumenti invocati. `cubase_status` ha riportato Cubase 16.0.5, bridge 0.2.0, wire 1 e tutti e sette i flag a `true`. Sonda completata in 104,9 ms |

### Perdita e ripristino nella stessa sessione MCP

Il processo del server è rimasto aperto durante le tre richieste JSON-RPC. È stato chiuso e riaperto solo il progetto di collaudo, lasciando attive le due porte. I tempi misurati comprendono la scansione e l’apertura delle porte.

| ID richiesta | Stato in Cubase | Esito |
| --- | --- | --- |
| 2 | Progetto salvato con Audio 01 selezionata | `verified`, sette flag positivi, 243,2 ms |
| 3 | Ritorno all’Hub | `unavailable`, `reason: timeout`, `capabilities: null` |
| 4 | Riapertura dello stesso progetto | `verified`, versione host 16.0.5 e sette flag positivi, 35,4 ms |

### Build e test

La build Release è terminata con zero avvisi ed errori. Sono passati 18 casi xUnit e 51 controlli d’integrazione sul binario Native AOT, includendo il percorso Codex → MCP → WinMM → Cubase → MCP. Il client ha usato un profilo temporaneo e ha negoziato la revisione MCP `2025-11-25`. Il runner con `--require-bridge` richiede una risposta correlata da una mapping page attiva di Cubase 16. [Comandi di riproduzione](../README.md#riprodurre-il-collaudo)

L’API ha riportato `hostApplication: "Cubase"`. La sonda lascia `activeProject` a `null`. La prova di DirectAccess riguarda il canale selezionato e la possibilità di leggerne il conteggio dei parametri. Controllo del trasporto, scritture in MixConsole e inventario dei singoli parametri appartengono alle fasi successive. [Matrice delle capacità](CAPABILITIES.md)
