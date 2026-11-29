# Collaudo di produzione 1.0.0 su Cubase Artist 16.0.5

Il 29 novembre 2026 è stata utilizzata la copia «CubaseMCP 1.0 - Production» su Windows 11 21H2 x64, build 22000.2538, Intel Core i9-7920X. Cubase ha eseguito la registrazione MIDI, l’editing, la sintesi e il DSP nel progetto. Le prove di consegna hanno avviato il server estratto dall’archivio Windows x64. La sessione usa loopMIDI, il bridge MIDI Remote 0.8.0, il protocollo del bridge 1 e il client Codex CLI 0.171.0-alpha.13.2. [Guida alla distribuzione](GUIDA_1.0.md)

## Presa, editing e riproduzione

- A 120 BPM in 4/4 il sequencer ha composto quattro battute in Re dorico con progressione I–IV–V–I. La parte di accordi usa il canale 1 e il basso il canale 2. Cubase ha ricevuto le voci su `CubaseMCP Notes 1` e `CubaseMCP Notes 2`. L’uscita delle due tracce è `CubaseMCP Playback`.
- Alla battuta 109 il runner ha verificato il trasporto fermo, il ciclo spento, l’inventario completo delle tracce registrabili e zero note di ritorno nella finestra prima della presa. Ha armato soltanto i due destinatari, avviato la registrazione autorizzata e inviato 40 note con ritardo massimo di dispatch di 0,73 ms. Ha verificato Stop, disarmato le tracce e riprodotto il progetto aprendo l’ingresso WinMM di ritorno.
- Il confronto di canale, altezza, velocity, attacco e durata ha restituito **40 note attese e 40 osservate**, zero note-on e note-off senza coppia. Lo scarto massimo è stato **4,73 ms sull’attacco e 3 ms sulla durata**, con tolleranza configurata di 60 ms. Tre ulteriori riproduzioni della presa alla battuta 97 hanno restituito 40/40 ciascuna, con errore massimo di attacco di 2,50, 3,37 e 3,68 ms e di durata di 5, 4 e 5 ms.
- Selezionata nella finestra Progetto la parte accordi della prima presa, `editing_apply` ne ha verificato lo spostamento dall’intervallo 96–102 a 104–110 e il ritorno a 96–102. Il richiamo del marker di ciclo 1 ha ripristinato i locatori 22 e 25. Su Audio 02 la lettura della curva volume con Read attivo e Write spento ha restituito 13 campioni da `2.2.3.34` a `3.1.1.98`, con passaggio da 0,00 a −19,9 dB e risalita fino a −8,86 dB.
- Nella finestra Progetto è stata copiata la parte accordi appena registrata sul campionatore nativo Ring05, nell’intervallo 108–114. Le due parti MIDI originali hanno conservato il routing per la rilettura indipendente. La riproduzione degli accordi dalla battuta 109 ha prodotto su Stereo Out **−30,1 LUFS integrati e −15,25 dBTP**. SuperVision ha restituito 24 variazioni su 25 letture in un’acquisizione richiesta di 8 s. In una riproduzione separata il meter MixConsole ha fornito 11 campioni in 1.667 ms con massimo −16,8 dB e flag di clip spento. Il ritorno MIDI prova entrambe le voci. La misura audio riguarda la voce accordi.

## Console, VST e recupero del workflow

Lo snapshot A di Audio 01 ha memorizzato panorama, guadagno EQ della prima banda, soglia del compressore, livello della prima mandata e Mix di MonoDelay. Il workflow ha portato il pan da C a R25 e si è fermato al checkpoint. Una scrittura separata del Mix da 50,0% a 37,5% ha fatto fallire la precondizione del secondo passo: giornale in fase `partial`, motivo `precondition_changed`. Ripristinata la precondizione a 50,0%, la ripresa del workflow ha riletto Mix a 25,0%.

Il confronto A/B ha rilevato le due variazioni attese. Dopo `snapshot_restore`, una nuova acquisizione ha confrontato uguali tutti e cinque i controlli, incluso il pan al centro e il Mix a 50,0%. La selezione di canale, lo slot, l’istanza e il binding del parametro sono stati ricavati dal progetto attivo. [Comportamento dei giornali e del ripristino](VERIFICA_0.8.md)

## Mastering A/B

Sul materiale audio Ring05 alle battute 1–9, Stereo Out ospitava SuperVision 16.0.5.54 nell’insert 15 post-fader. Il modulo Loudness era in LUFS, con reset all’avvio e mantenimento allo stop. Le due acquisizioni da `1.1.1.0` hanno richiesto 16 s e osservato ciascuna 33 variazioni su 49 letture. Il target di −29 LUFS e il tetto di −1 dBTP servivano al collaudo.

| Lettura | A | B | Variazione |
| --- | ---: | ---: | ---: |
| Fader Stereo Out | 0,00 dB | −3,62 dB | −3,62 dB |
| Loudness integrato | −25,3 LUFS | −28,9 LUFS | −3,6 LU |
| True peak | −8,31 dBTP | −11,87 dBTP | −3,56 dB |

Il piano di mastering ha applicato il valore al bus, il confronto ha usato le due acquisizioni salvate e il rollback ha riletto il fader a 0,00 dB. Il progetto è stato salvato con il cursore a `1.1.1.0`, locatori 22 e 25, trasporto fermo, ciclo spento e tutte e sei le tracce registrabili disarmate e con monitor spento. Le letture documentano i passaggi riprodotti. SuperVision copre loudness e true peak per questa configurazione. L’analisi spettrale continua e la correlazione numerica restano fuori dal perimetro verificato. [Valutazione di Audio Probe](VERIFICA_0.9.md)

## Concorrenza, arresto e ripristino

Nella prima candidata l’acquisizione delle 40 note alla battuta 97 era riuscita, ma la conclusione della rilettura aveva ricevuto un rifiuto temporaneo del bridge sullo Stop. La lettura successiva mostrava ancora Play. Un comando di arresto separato ha verificato il ritorno allo stato fermo. La versione di consegna ritenta entro il timeout una richiesta rifiutata esplicitamente con `failed/busy` e risposta correlata. Una scrittura senza risposta mantiene l’esito incerto. Il caso di regressione è coperto da xUnit e dai passaggi ripetuti nel progetto.

Due istanze dell’eseguibile hanno conteso la DAW durante una cattura di mastering. Il secondo processo ha ricevuto `daw_operation_busy` tentando di spostare il cursore. Nel primo passaggio la notifica MCP di cancellazione ha fermato il trasporto con la connessione del proprietario ancora aperta. Nel secondo passaggio la chiusura dell’ingresso STDIO durante Play ha innescato il recupero. In entrambi i casi un processo osservatore ha verificato Stop e la possibilità di riportare il cursore alla posizione iniziale. Il coordinamento copre i client CubaseMCP 1.0 della stessa sessione Windows. La DAW e gli altri controller restano operabili durante i comandi.

## Integrazione e prestazioni

La suite xUnit ha superato 79 test. La build Release ha generato anche la documentazione XML. La suite di integrazione controlla la negoziazione MCP, gli ID JSON-RPC, gli input malformati, la chiusura del flusso, l’inventario WinMM, l’identità Native AOT e l’handshake attivo. Il client Codex effimero enumera i 66 strumenti, li invoca e verifica l’esito previsto anche per argomenti mancanti. Una richiesta completa di composizione tramite Codex produce quattro battute e 40 note. Le operazioni di produzione descritte sopra usano argomenti validi e riscontri dalla DAW.

Il runner di protocollo, client e stabilità ha concluso con **191 verifiche superate**. WinMM ha riportato 9 ingressi e 10 uscite, confermati dal confronto indipendente. Codex ha negoziato la revisione MCP `2025-11-25`. La prova sul processo persistente ha usato la revisione `2026-07-28`.

| Operazione misurata sul client | Campioni | p50 | p95 | p99 | Massimo |
| --- | ---: | ---: | ---: | ---: | ---: |
| Avvio di un processo fino alla prima risposta STDIO | 12 | 39,748 ms | 67,556 ms | 67,556 ms | 67,556 ms |
| `server_info` su pipe aperta, una richiesta per volta | 8.192 | 0,258 ms | 0,376 ms | 0,460 ms | 4,581 ms |
| `transport_state` con lettura effettiva da Cubase | 1.024 | 108,482 ms | 127,624 ms | 137,825 ms | 158,664 ms |
| `cubase_status` con handshake correlato | 1.024 | 106,662 ms | 118,195 ms | 127,654 ms | 137,893 ms |

Dopo il riscaldamento, la sessione ha completato in **227,026 s** 1.024 blocchi, per un totale di **18.432 richieste**. Oltre alle serie in tabella ha verificato 8.192 risposte a gruppi di otto richieste simultaneamente in volo, controllandone ID e contenuto. Il trasporto è rimasto fermo, le letture del progetto hanno restituito lo stesso contesto e tutti gli handshake sono riusciti. Il processo server ha consumato 8,625 s di CPU.

Windows ha misurato **4,52 MiB** di memoria privata e **183 handle** prima del carico, **13,17 MiB / 207 handle** al primo checkpoint di 128 blocchi e **13,45 MiB / 210 handle** al termine. Negli otto checkpoint gli handle sono rimasti fra 206 e 210. Questi dati descrivono la finestra di 3 min 47 s su questa workstation, con una sola sessione Artist e il progetto fermo. La prova musicale sotto riproduzione è documentata separatamente sopra. Un collaudo di molte ore o con numerosi progetti richiederebbe una misura dedicata.

## Distribuzione

| Elemento | Byte | SHA-256 |
| --- | ---: | --- |
| CubaseMCP-1.0.0-win-x64.zip | 1.377.670 | `E504481C119F2F9A1893FAB9DEF86EA43135D03DDCD6860BAE4256E7AE4F6885` |
| CubaseMCP.exe estratto | 2.920.448 | `25D4656C86C6E35D8F2C95013F23F13E567837956EC433B6421E93D5B69D6C24` |

Per questo archivio sono stati controllati l’hash esterno, l’elenco esatto delle quattro voci e i tre hash del manifesto interno. L’eseguibile incorpora il bridge ES5. La guida, la licenza MIT e il manifesto accompagnano l’EXE. Lo script di pubblicazione ricrea la distribuzione dai sorgenti e calcola i digest della nuova build. [Script di pubblicazione](../eng/Publish-Release.ps1)

## Ripetere le prove

1. Preparare pacchetto, percorso `$server` e archivio studio scrivibile seguendo il README. Lasciare aperta una copia del progetto con trasporto fermo per la prova `--expect-aot --require-bridge --codex --stability`. [Comandi di build e collaudo](../README.md#riprodurre-il-collaudo)
2. Per una presa autorizzata predisporre le due tracce e le porte indicate sopra, con tutte le tracce disarmate e i monitor spenti, a 120 BPM in 4/4. Individuare sulla timeline una nuova zona vuota dalla battuta precedente la partenza fino a oltre la coda. Le battute 97 e 109 della copia salvata contengono già le prese. Il runner controlla anche il silenzio sul ritorno MIDI prima di armare.
3. Per il test delle interruzioni selezionare Stereo Out, lasciare aperto l’editor SuperVision dell’insert 15 nella configurazione descritta e fermare il trasporto su materiale audio riproducibile. Lanciare le prove separatamente.

```powershell
$barLibera = [int](Read-Host 'Battuta libera verificata nella copia dedicata')
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$server" --production-take $barLibera --confirmed
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$server" --interrupt-master 15 --confirmed
```

I risultati di questa esecuzione sono nella directory locale `artifacts/1.0.0`. `xunit-1.0.0.xml` contiene gli esiti dei test unitari, `presa-finale.log` le note osservate, `letture-artist.json` le richieste e i valori del workflow, `interruzioni.log` le due interruzioni e `integrazione-finale.log` le verifiche di protocollo e i campioni aggregati delle prestazioni.
