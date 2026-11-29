# Collaudo VST 0.5.0 su Cubase Artist

Il 29 novembre 2026 l’eseguibile Windows x64 Native AOT ha interrogato Cubase Artist 16.0.5 tramite MCP su STDIO, WinMM, loopMIDI e il bridge MIDI Remote 0.5.0. Il collaudo ha usato la copia «CubaseMCP 0.5 - VST», con il trasporto fermo. Il titolo della finestra ha identificato l’edizione Artist. L’handshake ha restituito il nome Cubase, la versione 16.0.5 e il protocollo MIDI 1.

## Slot e parametri osservati

Su Audio 01, il bridge ha restituito 22 posizioni in tre pagine. Il primo dei 16 insert conteneva MonoDelay, gli altri 15 erano vuoti. Tutti e cinque i moduli strip erano popolati. Lo slot strumento era indisponibile sul canale audio. Su «Instrument Track 01» il bridge ha identificato HALion Sonic nello slot strumento.

| Posizione | Plugin | Parametri esposti |
| --- | --- | ---: |
| Audio 01, insert 1 | MonoDelay | 12 |
| Audio 01, strip gate | Noise Gate | 41 |
| Audio 01, strip compressor | Standard Compressor | 46 |
| Audio 01, strip tools | DeEsser | 44 |
| Audio 01, strip saturator | Tape Saturation | 21 |
| Audio 01, strip limiter | Standard Limiter | 35 |
| Instrument Track 01, strumento | HALion Sonic | 3.537 |

Cubase ha identificato il produttore «Steinberg Media Technologies» e il formato «VST 3.8.0». MonoDelay e i moduli strip riportavano la versione 16.0.5.54. HALion Sonic riportava 7.5.10.1206. Una richiesta con offset 3.536 ha letto l’ultimo parametro di HALion, `PitchBend`, con valore normalizzato 0,5, display «64» e `nextOffset` nullo.

## Scrittura, rilettura e ripristino

Per ciascuna riga il client ha eseguito cinque richieste distinte. Ha letto il parametro iniziale, inviato la modifica, riletto il parametro, ripristinato il valore iniziale e riletto il ripristino. Tutte e cinque le richieste hanno restituito `verified` in ciascuna prova.

| Plugin e parametro | Iniziale | Valore inviato, normalizzato | Rilettura indipendente | Ripristino riletto |
| --- | --- | ---: | --- | --- |
| MonoDelay · Mix, indice 5 | 50,0% | 0,375 | 37,5% | 50,0% |
| Standard Compressor · Threshold, indice 0 | −20,0 dB | 0,5 | −30,0 dB | −20,0 dB |
| HALion Sonic · S1 Pan, indice 3 | C | 0,25 | L50 | C |

L’editor nativo «Audio 01: Ins. 1 - MonoDelay» ha mostrato Mix al 37,5% e poi al 50,0%. La lettura di Mix al 37,5% ha restituito `value` pari a 0,375, `plain` pari a 37,5 e `display` uguale a `37.5 %`. In questo caso Cubase include l’unità nel display e lascia `units` nullo.

## Identità, permessi di scrittura e quantizzazione

- Una richiesta con contesto obsoleto ha restituito `stale_context`. Dopo la selezione di Audio 01, una lettura indirizzata alla precedente traccia strumento ha restituito `channel_selection_changed`.
- Una scrittura con istanza o binding alterati ha restituito rispettivamente `instance_changed` e `binding_changed`. Le letture su un insert vuoto e sull’indice 12 di MonoDelay hanno restituito `empty_slot` e `index_out_of_range`.
- Con Write attivo nell’editor di MonoDelay, il bridge ha risposto `automation_write_active_or_unknown`. Ha rilevato anche un cambio di Write avvenuto dopo la ricarica dello script. Dopo aver disattivato Write, la scrittura di ripristino è riuscita. I pulsanti Read e Write sono stati riportati allo stato iniziale.
- Cubase ha esposto i due parametri Randomize di MonoDelay come non automatizzabili. Il bridge li ha elencati con `writable: false`.
- Il controllo discreto TempoSync era On. Con una richiesta di 0,75 il plugin ha mantenuto 1 (On). Il bridge ha restituito `unknown / readback_mismatch` con il valore effettivo. Una successiva lettura ha confermato On.

## Riproduzione

1. Installare il bridge incorporato, ricaricare gli script MIDI Remote e aprire la copia di collaudo. [Istruzioni](../README.md#collegare-cubase-artist)
2. Usare `mixconsole_channels` e `mixconsole_select` per selezionare Audio 01. Passare il contesto e l’ID restituiti a `vst_slots`, partendo da offset 0.
3. Copiare `slot` e `instance` di MonoDelay in `vst_parameters`. Leggere Mix con `vst_parameter_read` usando il suo `index` e conservare il valore iniziale.
4. Inviare a `vst_parameter_set` gli stessi quattro identificatori di contesto, canale, slot e istanza, insieme a `index`, `binding` e `value`. Rileggere con `vst_parameter_read`. Ripetere con il valore iniziale per il ripristino.

L’inventario riflette il canale selezionato e i parametri pubblicati dall’istanza. La copertura misurata riguarda i plugin Steinberg elencati. Prodotti di terzi possono pubblicare nomi, tipi, unità o insiemi di parametri differenti. [API DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/)

## Eseguibile e test

La build Release si è conclusa con zero errori e zero avvisi. Sono passati 40 test xUnit e 123 controlli di integrazione con l’eseguibile Native AOT, Cubase aperto e il client Codex. Il client ha scoperto 28 strumenti MCP. La copia di progetto è stata salvata con i valori di prova ripristinati, il trasporto fermo e Audio 01 disarmata. [Comandi di collaudo](../README.md#riprodurre-il-collaudo)

| File | SHA-256 |
| --- | --- |
| CubaseMCP.exe, Windows x64, 2.113.536 byte | `FAFB48B0A1CC211ABA3134942C1385936327738BC71D3E51794418D5B3D15F24` |
| CubaseMCP_Bridge.js | `69F9F8F578FB62F50516E7AF05FC01B998AD58A4E54F57490EC8D7F9225B11B9` |
