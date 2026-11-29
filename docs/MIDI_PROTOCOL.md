# Protocollo MIDI Remote

## Snapshot e workflow 0.8

Ogni passo usa un frame della versione wire 1. Le scritture interne di mixer e VST trasportano binding, valore precedente atteso e valore desiderato nella scala del controllo. Il routing MIDI usa i due testi di display. Per armamento e monitor il bridge confronta il flag della traccia individuata per ID. Il confronto avviene nello stesso ciclo host che applica la modifica. Il server richiede poi una seconda lettura. Una risposta persa lascia il passo nel giornale per la riconciliazione. [Collaudo e recupero](VERIFICA_0.8.md)

## Automazione, arrangiamento ed editing 0.7

Le richieste usano i frame di progetto esistenti. L’host conserva lo stato delle operazioni che richiedono più cicli di idle. Un comando mutante viene inviato una sola volta. I comandi nativi di arrangiamento ed editing vengono controllati con `canPerform` nel contesto corrente di Cubase. Un comando elencato nella configurazione di Cubase può risultare indisponibile in quel contesto. [Command binding Steinberg](https://steinbergmedia.github.io/midiremote_api_doc/examples/commandbindings/)

Per una curva, `left` e `right` delimitano la zona autorizzata nella metrica 4/4 del progetto. Il bridge controlla selezione, binding, stato del trasporto, Read e Write, posizione, tempo e margine residuo. Il touch viene rilasciato alla fine della curva o se una precondizione cambia. Ogni passaggio dura da 100 a 1400 ms. Con Write spento, la rilettura associa a ogni valore il display e la posizione effettiva durante una nuova riproduzione. `verified` nella lettura descrive i campioni acquisiti. [Collaudo sul progetto](VERIFICA_0.7.md)

Per leggere i bordi di una selezione, il bridge porta temporaneamente il locatore sinistro sul destro, poi richiede a Cubase di impostarli entrambi sulla selezione. Questa operazione cambia i locatori. Dopo un comando Edit applica la stessa misura e confronta il risultato con la trasformazione attesa. La posizione e la durata degli eventi sono espresse nel formato musicale primario letto dall’host.

## Porte musicali 0.6

Il sequencer invia messaggi brevi Note On e Note Off con WinMM sulla porta `CubaseMCP Notes N` per il canale N. La porta `CubaseMCP Playback` riceve le uscite delle tracce durante una successiva riproduzione. Comandi e conferme del trasporto continuano a viaggiare sulle due porte SysEx del bridge.

`midi_record_targets` osserva i canali registrabili anche se nascosti nel mixer. La presenza di un diciassettesimo canale rende incompleto il banco. Per le tracce MIDI identificate il bridge controlla classe e titolo dei parametri DirectAccess e legge ingresso, uscita e canale. Il comando interno `composer_begin` ricontrolla immediatamente prima di Record il contesto, il cursore, il tempo, il ciclo, l’armamento e il routing delle destinazioni.

La riproduzione acquisisce i messaggi sulla porta di ritorno con timestamp WinMM in millisecondi. Un Note On a velocity zero equivale a un rilascio. Il confronto richiede esatta corrispondenza di canale, nota e velocity e accetta uno scarto su posizione e durata fino al minore tra 60 ms e mezzo sedicesimo. Il risultato include il numero di attacchi o rilasci spaiati. La risposta espone fino a 2048 note di dettaglio con conteggio totale e indicatore di troncamento. Un errore o un overflow di acquisizione invalida la lettura. [Timestamp WinMM](https://learn.microsoft.com/en-us/windows/win32/multimedia/mim-data) · [Risultati in Artist](VERIFICA_0.6.md)

## Plugin VST 0.5

Le quattro operazioni usano i frame di progetto esistenti. Ogni richiesta identifica contesto e canale. `vst_slots` e `vst_parameters` restituiscono `total` e `nextOffset`. La pagina contiene fino a otto elementi e può essere più corta per contenere gli escape Unicode nel limite SysEx. L’offset è un indice a base zero. Un offset uguale al totale restituisce una pagina vuota.

`vst_parameter_set` risolve lo slot, verifica l’istanza e il binding prima di inviare la modifica. Al ciclo successivo DirectAccess rilegge il valore normalizzato. Una differenza inferiore a 0,0001 produce `verified`. Se il plugin mantiene un valore diverso per 1,4 secondi, la risposta è `unknown / readback_mismatch` e contiene il valore osservato. Quando il valore coincide già, basta la lettura corrente. [Esempi dal collaudo](VERIFICA_0.5.md)

## Controlli MixConsole 0.4

Le richieste del mixer usano gli opcode di progetto 03/04. Il banco del mixer comprende fino a otto canali visibili per volta e include i bus esposti da Cubase. Letture e scritture sul dettaglio del canale richiedono `context` e `channelId`. La scrittura richiede anche l’identità `binding` ottenuta leggendo il parametro disponibile. Un cambio di selezione o di binding invalida la richiesta. La registrazione o la scrittura dell’automazione attiva sul canale bloccano le modifiche ai parametri.

Le osservazioni riportano l’ultimo feedback dell’host. Dopo una modifica il bridge attende il callback di ritorno, confronta il valore normalizzato con una tolleranza di 0,0001 e restituisce l’osservazione. Quando la DAW quantizza su un valore diverso, la scadenza restituisce `unknown / readback_mismatch` con il valore effettivo. Le richieste troppo grandi vengono respinte prima della trasmissione. [Dati delle prove](VERIFICA_0.4.md)

## Operazioni di progetto 0.3

L’handshake originale continua a usare gli opcode 01/02. Le operazioni di progetto usano lo stesso prefisso, opcode 03 per la richiesta e 04 per la risposta, sfida a quattro byte, versione wire 01, payload JSON ASCII e terminatore F7. Il server mantiene un buffer WinMM di 8192 byte. I caratteri Unicode nei valori JSON viaggiano come escape. Il timeout di risposta ai comandi è quattro secondi. Un frame di scrittura privo di risposta non viene ritrasmesso.

Il payload della richiesta contiene `tool` e `args`. La risposta contiene `status`, `context` e, quando disponibile, `observed`. Il contesto identifica una specifica attivazione della mapping page. Occorre acquisirlo di nuovo dopo la riapertura del progetto o la ricarica del driver. `activeProject` resta sconosciuto.

| Stato | Significato operativo |
| --- | --- |
| `verified` | La lettura di ritorno soddisfa la condizione richiesta |
| `sent` | Comando di creazione inviato. Dopo il dialogo nativo usare la ricevuta con `track_create_verify` |
| `failed` | Argomento, contesto, porta o prerequisito mancante, oppure banco rimasto invariato dopo lo spostamento |
| `unknown` | Il comando potrebbe essere stato eseguito. Consultare nuovamente lo stato prima di decidere come proseguire |

La ricevuta della creazione è valida per cinque minuti nella stessa attivazione e viene sostituita dalla creazione successiva. La verifica richiede una sola nuova traccia visibile e selezionata, con i precedenti canali ancora presenti nel banco. Il banco deve avere uno slot libero. La verifica sulla medesima ricevuta può essere ripetuta.

## Sonda di collegamento

Il server invia una sfida SysEx sulla porta `CubaseMCP Control In`. Il driver ES5 di Cubase restituisce la sfida e lo stato osservato su `CubaseMCP Control Out`. I nomi indicano la direzione vista da Cubase. Le porte sono dedicate al controllo e la versione wire è indipendente dalle versioni dell’applicazione e di MCP.

## Frame

I valori nella tabella sono esadecimali. Il prefisso comune è `F0 7D 43 4D 50`. `7D` identifica l’uso non commerciale del protocollo locale. Tutti i byte tra `F0` e `F7` hanno il bit più significativo a zero.

| Messaggio | Byte successivi al prefisso |
| --- | --- |
| Richiesta, 12 byte totali | `01 q0 q1 q2 q3 wire F7` |
| Risposta, da 18 a 114 byte totali | `02 q0 q1 q2 q3 wire major minor patch flags lenHost host… lenVersion version… F7` |

La sfida casuale occupa quattro gruppi da sette bit, partendo dal più significativo. La risposta riporta la versione wire supportata dal bridge, attualmente `01`. I tre byte successivi sono la versione dello script. Ogni stringa contiene da 0 a 48 byte ASCII stampabili, preceduti dalla lunghezza. Il decoder scarta eco, frame malformati, dati in eccesso e risposte con sfida diversa.

## Capacità

| Bit, dal meno significativo | Campo MCP | Osservazione eseguita in Cubase |
| --- | --- | --- |
| 0 | `mappingActive` | La mapping page ha elaborato la sonda nel callback di idle |
| 1 | `transportValuesExposed` | Presenza dell’oggetto valori del trasporto |
| 2 | `mixConsoleExposed` | Presenza dell’oggetto MixConsole |
| 3 | `commandBindingExposed` | Presenza del metodo per creare un command binding |
| 4 | `directAccessExposed` | Presenza del metodo per creare DirectAccess |
| 5 | `selectedChannelRootReadable` | DirectAccess attivo ha restituito un identificatore di radice valido per il canale selezionato |
| 6 | `rootParameterCountReadable` | La query sul numero di parametri della radice è riuscita |

Gli ultimi due bit sono letture sul contesto corrente. I bit da 1 a 4 descrivono l’esposizione delle rispettive API. La disponibilità di un comando, di uno specifico parametro o della sua scrittura richiede una prova dedicata. Se il driver risponde a mapping inattivo, riporta zero per tutti i bit.

## Stato e recupero

Ogni chiamata a `cubase_status`, `diagnostics` o `--probe` apre le due porte, verifica il nome sugli handle, invia una nuova sfida e chiude gli handle. Il server attende fino a due secondi dalla trasmissione. Le richieste allo stesso processo attendono la sonda precedente per un massimo di tre secondi. Usare una singola istanza interrogante alla volta sulla stessa coppia di porte. `roundTripMs` misura l’intera operazione, inclusi scansione, apertura e chiusura delle porte.

| Esito | Significato |
| --- | --- |
| `verified` | Risposta correlata, protocollo compatibile, host identificato come Cubase. Le capacità sono quelle di questa risposta |
| `missing_port`, `ambiguous_port`, `port_changed` | Porta assente, nome duplicato oppure identità mutata tra scansione e apertura |
| `timeout` | Nessuna risposta valida entro la scadenza |
| `busy` | Una sonda dello stesso processo occupa ancora il trasporto |
| `incompatible_protocol`, `unverified_host` | Il peer ha risposto ma la versione wire o l’identità dell’host non hanno superato la verifica |
| `midi_error`, `winmm_unavailable` | Errore del driver o indisponibilità dell’API nativa |

In caso di insuccesso, `connection` vale `unavailable`, `reason` riporta la causa e `capabilities` vale `null`. La chiamata successiva ripete l’intero handshake. `activeProject` vale `null` perché la sonda non acquisisce un’identità persistente del progetto. L’edizione Artist si verifica nell’interfaccia di Cubase. [API MIDI Remote](https://steinbergmedia.github.io/midiremote_api_doc/getting-started/) · [MIDIHDR di WinMM](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/ns-mmeapi-midihdr)
