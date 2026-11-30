# Milestone 1.2 · Routing e ascolto della frase rivista

Il 30 novembre 2026 Cubase Artist 16.0.5 ha riprodotto la frase delle misure 18–21 con HALion Sonic per gli accordi e Retrologue per il basso. Il musicista ha confermato di avere sentito prima gli accordi, poi il basso e infine le due voci insieme. Dopo il ripristino del percorso MIDI, il confronto diretto con la cattura precedente all'ascolto ha confermato **40 note su 40**, compreso il primo Do2 del basso a velocity 96. [Piano 1.2](PIANO_1.2.md) · [Frase rivista di partenza](VERIFICA_1.2_REVISIONE.md)

## Routing e preset

La prova è partita da una copia di `Frase rivista.cpr`, con i bordi di entrambe le parti a `17.1.1.0` e `23.1.1.0`. I due preset sono stati caricati dalla zona Media su nuove tracce strumento. Dopo un tentativo di cambio uscita nell'Inspector, la rilettura di «MIDI 01» mostrava ancora la porta precedente. Per l'ascolto, a trasporto fermo, ciascuna parte è stata quindi spostata verticalmente sulla propria traccia strumento, mantenendo posizione e durata. Le parti di riferimento alle misure 5–11 e il controllo alle misure 13–15 sono rimasti sulle tracce MIDI.

| Voce | Traccia e percorso durante l'ascolto | Riscontro indipendente |
| --- | --- | --- |
| Accordi | «House Piano Chords», ingresso «All MIDI Inputs», canale 1, istanza 02 di HALion Sonic, uscita Stereo Out. | L'editor di HALion Sonic 7 mostrava «House Piano Chords» nel primo slot con uscita Main. MCP ha letto HALion Sonic 7.5.10.1206, 3.537 parametri e `S1 Mute`, indice 0, valore 0, display `Off`. |
| Basso | «Basic Saw Bass», ingresso «All MIDI Inputs», canale 1 della traccia strumento, istanza 03 di Retrologue, uscita Stereo Out. | L'editor di Retrologue 2 mostrava «Basic Saw Bass». MCP ha letto Retrologue 2.5.0.1062, 420 parametri e `Master Volume`, indice 0, valore normalizzato 0,5, display 0,0 dB. Sul ritorno MIDI la voce usa il canale 2. |

I nomi dei preset sono stati letti negli editor. Il connettore installato ha riletto gli slot e i parametri nel contesto `1796071979968-17936130700484787`. Con il basso selezionato, la richiesta sul precedente canale HALion ha restituito `failed/channel_selection_changed`. La risoluzione di HALion è stata osservata sulla traccia caricata da Media. Nel precedente progetto Classic House lo slot era caricato e l'identificativo di istanza risultava indisponibile. [Prova su Classic House](VERIFICA_1.1_CHIUSURA.md#strumenti-routing-e-preset)

## Tre riproduzioni in MixConsole

Ogni passaggio è partito da misura 17 a 120 BPM fissi in 4/4. Il mute è stato applicato alla traccia strumento da escludere. La MixConsole mostrava insieme i due canali strumento e Stereo Out. Sul bus selezionato sono stati campionati `transport_state` e `mixconsole_meters`. Il VU del bus partiva ogni volta da `-oo` e ha restituito nuovi campioni durante le misure 18–21.

| Passaggio ascoltato | Meter attivi nella MixConsole | Letture nella frase | Massimo display VU campionato su Stereo Out |
| --- | --- | ---: | ---: |
| Accordi, basso in mute | House Piano Chords e Stereo Out | 17 | −6,5 |
| Basso, accordi in mute | Basic Saw Bass e Stereo Out | 17 | −6,6 |
| Accordi e basso, mute disattivati | Entrambi gli strumenti e Stereo Out | 18 | −2,6 |

Il display di picco trattenuto su Stereo Out è arrivato a −1,7 nel passaggio congiunto. Il flag Clip è rimasto spento in tutti i campioni. I valori sono sulla scala esposta da Artist. La colonna VU usa i campioni correnti per distinguere i singoli passaggi anche quando il picco trattenuto proviene da un passaggio precedente. [Semantica dei meter](VERIFICA_0.4.md#meter-con-segnale)

## Ritorno MIDI

Le due parti sono tornate nella finestra Progetto su «MIDI 01» e «MIDI 02» con i bordi 17–23. Il banco registrabile completo mostrava sette tracce disarmate, tutte con monitor spento. `midi_record_targets` ha confermato «CubaseMCP Notes 1 → CubaseMCP Playback» sul canale 1 e «CubaseMCP Notes 2 → CubaseMCP Playback» sul canale 2. Il progetto è stato salvato da Artist con il cursore a `17.1.1.0`.

La prima cattura della copia e quella dopo il ripristino sono state confrontate sia con lo spartito storico sia fra loro. Rispetto allo spartito iniziale il solo scarto atteso è 104 → 96 sul primo Do2. **Fra le due catture della frase rivista** il runner ha confermato canale, altezza e velocity di tutti i 24 eventi di accordi e dei 16 di basso. Scarti massimi di 4,43 ms sull'attacco e 3 ms sulla durata, entro la tolleranza di 60 ms. Nove posizioni di pre-roll nella lettura finale, zero Note On o Note Off spaiati. I locatori sono rimasti a `1.1.1.0`. [Verifica nel runner](../tests/CubaseMCP.Tests/NoteRevisionCheck.cs)

Per ripetere il confronto aprire `Frase e strumenti.cpr`, verificare percorso e routing, disarmare le tracce e portare il cursore a misura 17 con il ciclo spento. Il comando usa la cattura rivista acquisita prima dell'ascolto. Avviare Play in Artist quando il runner lo richiede e arrestare dopo l'esito. Un riferimento con il Do ancora a 104 o una misura iniziale diversa sono stati rifiutati prima della discovery.

```powershell
$env:CUBASEMCP_STATE_DIR = (Resolve-Path 'artifacts/1.2/audio/stato').Path
$runner = (Resolve-Path 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe').Path
$candidate = (Resolve-Path 'artifacts/1.2/cattura/finale/estratto/CubaseMCP.exe').Path
& $runner $candidate --routing-lab 18 'artifacts/1.2/audio/prima.log'
```

## Progetti e integrità

| CPR locale sotto `artifacts/1.2/` | Uso | SHA-256 |
| --- | --- | --- |
| `revisione/Progetto/Frase rivista.cpr` | Sorgente del secondo incremento | `764630C16F879F1BA2F52AE1446442B833DA021BD068A48087FFC4967E9EA2D3` |
| `audio/Progetto/Ascolto accordi e basso.cpr` | Copia del salvataggio con entrambe le parti sugli strumenti, pronta per l'ascolto dalla misura 17 | `056285060E27FFD984E5D98AE0B940344293899627D61E31FD689C74915E7605` |
| `audio/Progetto/Frase e strumenti.cpr` | Copia finale con le parti sulle due tracce MIDI e i preset ancora caricati | `7DF6BE14D333587718AAE95051490B17CE1C1E0B9C472B79708FD06C6663B3A9` |

Sotto `artifacts/1.2/audio/` si trovano `letture-artist.json` con slot, parametri e campioni di Stereo Out, le immagini `accordi.png`, `basso.png` e `insieme.png`, i log `prima.log`, `ripristino.log` e `ritorno-40.log`. Slot e meter provengono dal connettore installato 1.0.0. Le catture passive sono state eseguite dalla candidata Native AOT 1.2 con lo stesso bridge installato 0.8.0.

Build Release con XML, zero errori e avvisi. Superati 109 test xUnit e 198 verifiche complessive STDIO e client Codex su Artist. Verificati per entrambi i protocolli i campi e l'ordine delle 66 definizioni 1.0.0 e delle 69 definizioni 1.1. Il tag `v1.0.0` e i digest di ZIP, EXE stabile, candidata e bridge coincidono con i rispettivi verbali. [Baseline stabile](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali) · [Candidata 1.2](VERIFICA_1.2_CATTURA.md#compatibilità-e-integrità)
