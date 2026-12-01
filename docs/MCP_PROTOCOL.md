# Contratto MCP su STDIO

L'unità di trasporto è una riga UTF-8 contenente un singolo oggetto JSON-RPC 2.0. Il writer emette LF e svuota il buffer dopo ogni risposta. Il lettore accetta CRLF e un'ultima riga conclusa da EOF. Il limite locale è 1 MiB per frame e la profondità JSON massima è 64. Un frame eccessivo viene scartato fino al terminatore. Il server tratta array batch, ID null o frazionari e proprietà duplicate come input non valido. Tutti i messaggi diagnostici del processo sono su STDERR. [Trasporto STDIO](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/stdio) · [JSON-RPC 2.0](https://www.jsonrpc.org/specification)

## Analisi musicale offline della 1.3

Per analizzare un documento musicale v1 il client può scegliere fra i due strumenti di sola lettura della candidata 1.3. Entrambi ricevono il JSON del documento in `arguments.document`. Lo schema completo, inclusi i riferimenti locali in `$defs`, è disponibile in `tools/list` sulle due revisioni MCP.

| Strumento | Altri argomenti | Risposta |
| --- | --- | --- |
| `music_analyze_harmony` | `startTick` incluso e `endTick` escluso, interi assoluti con `0 ≤ startTick < endTick` | Identità e revisione, durata simbolica in millisecondi secondo la mappa di tempo, sezioni, gruppi con ID delle note, tonalità e progressioni candidate. |
| `music_compare_voicings` | `query` con `fromTick < toTick`, profilo `contrapuntal` o `parallel-friendly`, basso vincolato e registri facoltativi | Identità e revisione, eventi collegati, disposizione scritta, alternative nei registri richiesti, costi e motivazione della preferenza. |

Il risultato musicale occupa `structuredContent` ed è ripetuto in `content[0].text`. Un input invalido restituisce `isError: true`, `status: failed`, `reason: invalid_arguments` e una spiegazione in `message`. Ambiguità, registri incompatibili o ricerca musicale incompleta sono esiti consultabili con `isError: false`. [Richiesta eseguibile e collaudo](VERIFICA_1.3_MCP.md)

## Sessione con initialize

Il server negozia la revisione `2025-11-25` per le richieste con handshake. Se la versione proposta è diversa, restituisce quella supportata. Il client può proseguire inviando la notifica initialized oppure chiudere. Sono disponibili ping anche durante l'inizializzazione, tools/list e tools/call dopo la notifica. Le capability del server contengono solo `tools: {}`. Il catalogo è statico e si esaurisce nella prima pagina. [Ciclo di vita](https://modelcontextprotocol.io/specification/2025-11-25/basic/lifecycle)

Queste quattro righe sono un esempio di **STDIN**.

```jsonl
{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-11-25","clientInfo":{"name":"local-client","version":"1"},"capabilities":{}}}
{"jsonrpc":"2.0","method":"notifications/initialized"}
{"jsonrpc":"2.0","id":2,"method":"tools/list"}
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"cubase_status","arguments":{}}}
```

Il client riceve tre risposte con gli ID 1, 2 e 3. Con il bridge attivo la risposta allo strumento contiene `structuredContent.connection = "verified"` e le capacità osservate. Con la DAW irraggiungibile restituisce `"unavailable"`, una causa in `reason` e `capabilities: null`. Il payload è disponibile anche in forma JSON testuale in `content[0].text`. [Campi della risposta e codici diagnostici](MIDI_PROTOCOL.md)

## Richieste senza handshake

Per `2026-07-28` il client indica la revisione e le proprie capability in `params._meta` a ogni richiesta. Può chiamare direttamente gli strumenti oppure iniziare con la discovery. Le risposte di successo includono `resultType` e l'identità del server nei metadati. Catalogo e discovery hanno una durata di cache di 60 secondi. I dati di diagnostica e di inventario sono calcolati a ogni invocazione. [Versionamento](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) · [Discovery](https://modelcontextprotocol.io/specification/2026-07-28/server/discover)

```jsonl
{"jsonrpc":"2.0","id":"d1","method":"server/discover","params":{"_meta":{"io.modelcontextprotocol/protocolVersion":"2026-07-28","io.modelcontextprotocol/clientCapabilities":{}}}}
{"jsonrpc":"2.0","id":"s1","method":"tools/call","params":{"_meta":{"io.modelcontextprotocol/protocolVersion":"2026-07-28","io.modelcontextprotocol/clientCapabilities":{}},"name":"server_info"}}
```

## Errori e terminazione

La 1.0 espone 66 strumenti. Una chiamata di modifica può restituire `failed / daw_operation_busy` mentre un altro client 1.0 possiede la riserva della DAW. Un `failed / busy` ricevuto sul filo MIDI indica invece che la mapping page ha rifiutato il comando prima di accodarlo; il server effettua un ritentativo limitato al medesimo contesto. Una perdita del riscontro dopo l’invio di una scrittura resta un esito sconosciuto. [Concorrenza e gestione dei rifiuti](DECISIONS.md#coordinamento-della-daw-nella-10)

Per i comandi 0.3, `structuredContent.status` rappresenta l’esito applicativo. `verified` e `sent` restituiscono `isError: false`. `failed` e `unknown` restituiscono `isError: true`. Dopo `sent` leggere la ricevuta, completare il dialogo di Cubase e invocare `track_create_verify` con `context` e `receipt`. [Comandi disponibili](../README.md#strumenti)

In 0.6 `midi_record_composition` restituisce `sent` dopo l’invio delle note e indica se il trasporto si è arrestato. Per ottenere `verified` sulle note registrate serve una successiva chiamata a `midi_readback` con la stessa partitura. Una discordanza restituisce `failed / playback_mismatch` con le note osservate. Tenere aperto STDIN durante l’intera registrazione o riproduzione. Dopo la cancellazione su EOF, il server attende fino a dodici secondi per il rilascio dei tasti e l’arresto del trasporto. [Esempio su Artist](VERIFICA_0.6.md)

| Risposta | Condizione |
| --- | --- |
| -32700, ID null | JSON o UTF-8 non valido, chiave duplicata, limite di frame |
| -32600 | Envelope o ID non valido, ID già in corso, seconda inizializzazione |
| -32601 | Metodo sconosciuto per la revisione in uso |
| -32602 | Parametri di protocollo non validi, tool sconosciuto, cursor invalido, handshake o metadati richiesti |
| -32022 | Revisione per richiesta sconosciuta. Il campo data riporta revisione richiesta e revisioni supportate |
| -31000 | Limite locale di 16 chiamate strumenti contemporanee raggiunto |
| result.isError = true | Argomenti supplementari, fallimento dello strumento o scansione MIDI parziale. Il payload conserva i dati leggibili e i dettagli dell'errore |

Gli ID stringa e intero sono distinti e restituiti nella forma ricevuta. Le notifiche restano senza risposta. Una risposta in ingresso priva di una richiesta originata dal server viene ignorata. Una notifica `notifications/cancelled` con `params.requestId` segnala al lavoro in corso di terminare e sopprime la risposta ancora pendente. Una risposta già inviata può precedere la cancellazione. Il client può inviare più richieste senza attenderne l'esito e deve correlarle per ID.

EOF chiude la sessione. Il server concede alle richieste accettate fino a cinque secondi per completarsi, quindi segnala la cancellazione del lavoro residuo. WinMM viene chiamata in modalità sincrona e può osservare la cancellazione tra due chiamate al driver. Nessun metodo shutdown è richiesto. [Cancellazione MCP](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/cancellation) · [Errori degli strumenti](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#error-handling)
