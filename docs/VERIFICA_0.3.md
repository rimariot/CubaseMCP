# Collaudo 0.3.0 su Cubase Artist

Il 29 novembre 2026 il server Native AOT Windows x64 ha pilotato Cubase Artist 16.0.5 via STDIO, WinMM e MIDI Remote. Il collaudo è stato eseguito sulla copia di progetto «CubaseMCP 0.3 - Collaudo». Le risposte riportate sotto provengono dalla DAW. L’edizione Artist, il routing e l’armamento della traccia sono stati controllati nell’interfaccia di Cubase.

## Esiti nel progetto aperto

| Operazione | Lettura di ritorno |
| --- | --- |
| Collegamento | `cubase_status` ha restituito `connectionVerified: true`, host Cubase 16.0.5, bridge 0.3.0 e versione wire 1. Nel collaudo dal client Codex l’handshake ha richiesto 95,9 ms. |
| Riproduzione e arresto | Dopo Play, Cubase ha riportato `playing: true` e `stopped: false`. Una seconda richiesta ha letto il cursore avanzato da `1.1.1.112` a `1.3.1.98`. Dopo Stop, `playing: false`, `stopped: true` e `recording: false`. |
| Registrazione | Con autorizzazione esplicita, «MIDI 01» armata, ingresso «All MIDI Inputs», uscita «Non collegato» e «Audio 01» disarmata. Una richiesta indipendente ha letto `recording: true` e `playing: true` a `4.3.1.66`. Dopo Stop, Cubase ha riportato `recording: false` e `stopped: true`. La prova riguarda il trasporto di registrazione. |
| Tempo, ciclo e metronomo | Tempo iniziale 120 BPM, poi 124 e ritorno a 120. Per ciclo e metronomo Cubase ha restituito prima `true` e poi `false` in risposta alle rispettive impostazioni. |
| Posizione | Con trasporto fermo e formato «Misure e movimenti», il locatore destro ha raggiunto `5.1.1.0`, il sinistro `2.1.1.0` e il cursore `3.1.1.0`. |
| Elenco e selezione | `tracks_list` ha restituito nome, slot e ID per i canali visibili. Selezionando «Audio 01» e «MIDI 01» per ID, Cubase ha restituito entrambe le volte il corrispondente `selectedId`. |
| Creazione audio mono | Il comando nativo ha aggiunto un canale con ID `6D3B6CD11FBA82664DEA3D8C91879EA0`, già selezionato nella prima risposta. La lettura successiva ha riportato il nome «Audio 02». |
| Creazione MIDI | Con il dialogo «Aggiungi una traccia» aperto, la richiesta ha restituito `sent` e una ricevuta. La prima verifica ha restituito `unknown / creation_not_observed`. Dopo la conferma della singola traccia nel dialogo, la stessa ricevuta ha restituito `verified` e l’ID `2FE449295CE42327901762F46AB987F9` di «MIDI 02». Tutti e tre gli ID precedenti erano ancora presenti. |
| Navigazione del banco | Dal banco con quattro canali, `next` ha portato «MIDI 02» allo slot 0, unico canale rimasto visibile nella finestra. `previous` e, dopo un secondo `next`, `first` hanno ripristinato i quattro ID. Un ulteriore `first` ha restituito `bank_unchanged`. |
| Cambio di contesto | Dopo aver ricaricato il bridge, una richiesta con il vecchio contesto ha ricevuto `failed / stale_context`. La successiva lettura ha restituito il contesto corrente. |

Alla fine della prova il progetto è stato salvato con quattro tracce, «MIDI 01» selezionata, trasporto fermo, ciclo e metronomo disattivati, 120 BPM, cursore ed entrambi i locatori a `1.1.1.0`.

## Ripetere una verifica

1. Aprire un progetto di prova, leggere `cubase_status` e poi `transport_state`. Conservare il `context` e il `format` del valore da modificare.
2. Per posizionare il cursore, invocare `project_locate` con gli argomenti sotto, sostituendo i valori di contesto e formato con quelli appena letti. Verificare la posizione con una seconda chiamata a `transport_state`.
3. Per provare la creazione, leggere `tracks_list`, scegliere un banco con uno slot libero e invocare `track_create` con il contesto corrente e `kind` uguale a `midi` oppure `audio_mono`. Se il risultato è `sent`, completare il dialogo nativo e passare `context` e `receipt` a `track_create_verify`. La ricevuta resta disponibile per cinque minuti o fino alla creazione successiva.

```json
{
   "context": "<context restituito da transport_state>",
   "target": "cursor",
   "time": "3.1.1.0",
   "format": "Misure e movimenti"
}
```

Il banco comprende fino a otto canali accessibili secondo la visibilità di MixConsole. La creazione richiede un posto libero per confrontare gli ID prima e dopo il comando. Il contesto identifica l’attivazione della pagina MIDI Remote. Il campo `activeProject` resta `null`. [Protocollo del bridge](MIDI_PROTOCOL.md)

## Build e test automatici

- Build Release con .NET SDK 10.0.302, zero errori e zero avvisi. La build ha generato la documentazione XML.
- 29 test xUnit superati. Includono il rifiuto della registrazione priva di conferma, la correlazione dei frame e la perdita della risposta a una scrittura.
- 77 controlli di integrazione superati sul binario distribuito con `--expect-aot --require-bridge --codex`. Codex ha scoperto tutti i 18 strumenti nel profilo temporaneo. La suite valida gli argomenti delle mutazioni senza attivarle. La tabella sopra documenta le chiamate con argomenti operativi effettuate sul progetto. [Comandi per riprodurre la suite](../README.md#riprodurre-il-collaudo)
- Eseguibile Windows x64 di 2.087.424 byte. SHA-256 `6394312F9422F5B5E168164A5FAD6E0A834CAE4149AF177172E3196D48215A35`. Lo script in uso e il sorgente del bridge hanno SHA-256 `AA39B6578B26D5827572E48EEC35426D000F16150A4A7D850F671510C011DFAD`.
