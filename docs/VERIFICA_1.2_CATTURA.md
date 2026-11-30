# Milestone 1.2 · Confronto delle note e cattura passiva

Il 30 novembre 2026 la candidata Native AOT ha verificato **40 note su 40** su Cubase Artist 16.0.5 con il bridge installato 0.8.0, wire 1. Il musicista controlla il trasporto da Artist. Il nuovo strumento MCP `midi_capture_playback` funziona anche nella sessione associata di sola osservazione. Il collaudo ha usato una copia della frase già riscontrata nell'Editor elenco, senza registrare. [Piano 1.2](PIANO_1.2.md) · [Riscontro indipendente nell'editor](VERIFICA_1.1_CHIUSURA.md#note-e-parti-midi)

## Procedura su Artist

1. Aprire per percorso la copia «Cattura passiva.cpr». Verificare in Artist il tempo fisso di 120 BPM, il 4/4 e il formato «Misure e movimenti». La frase occupa le misure 6–9. I comandi Play e Stop rimangono all'operatore.
2. Controllare che il banco registrabile sia completo e disarmato, con il monitor spento sulle due tracce MIDI. «MIDI 01» usa «CubaseMCP Notes 1», «MIDI 02» usa «CubaseMCP Notes 2». Entrambe escono su «CubaseMCP Playback», rispettivamente sui canali 1 e 2. Nel collaudo è stato necessario disarmare «MIDI 01» selezionata all'apertura.
3. Eseguire `project_discover`, controllare il percorso in Artist e confermare `project_associate` nella stessa connessione. Leggere gli ID correnti con `midi_record_targets`. Portare manualmente il cursore a `5.1.1.0`, a ciclo spento. I locatori erano entrambi a `1.1.1.0`.
4. Chiamare `midi_capture_playback` con `context`, `startBar=6`, `targets` nell'ordine delle voci e lo `score` della prova. Avviare Play durante l'attesa (45 secondi) e lasciare scorrere oltre la frase fino alla risposta. Quindi arrestare da Artist. La chiamata interroga `transport_state` e `midi_record_targets`. Per le note apre il solo ingresso WinMM «CubaseMCP Playback». [Spartito di riferimento](VERIFICA_0.6.md) · [Implementazione](../src/CubaseMCP/Midi/PassiveCapture.cs)

Per ripetere i due casi dalla radice del branch, predisporre la copia come sopra e usare il runner Release. Prima di ogni esecuzione controllare il percorso, fermare il trasporto e riportare il cursore alla misura 5. Il secondo comando varia la velocity attesa del basso nello spartito passato al server.

```powershell
$env:CUBASEMCP_STATE_DIR = (Resolve-Path 'artifacts/1.2/cattura/stato').Path
$candidate = (Resolve-Path 'artifacts/1.2/cattura/finale/estratto/CubaseMCP.exe').Path
$runner = (Resolve-Path 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe').Path
& $runner $candidate --passive-lab
& $runner $candidate --passive-lab --expect-mismatch
```

## Risultati sull'eseguibile estratto

| Prova | Riscontro |
| --- | --- |
| Frase di riferimento | `verified`, 24 note di accordi sul canale 1 e 16 di basso sul canale 2. Zero differenze, zero attacchi o rilasci spaiati. Scarti massimi di 2,23 ms sull'attacco e 5 ms sulla durata, con tolleranza 60 ms. Nove posizioni distinte di pre-roll. |
| Stessa riproduzione, velocity attesa del basso ridotta di 8 | `failed/playback_mismatch`. Tutte le 40 note ricevute. Le 24 note di accordi corrispondono. Le 16 differenze riportano unicamente `velocity` sul canale 2. Per il primo Do (48), il confronto mostra 96 atteso e 104 osservato. Scarti temporali massimi 3,91 ms e 6 ms. Nove posizioni distinte di pre-roll. |
| Cursore fermo già a `6.1.1.0` | `failed/position_in_pre_roll_required` prima dell'apertura della porta musicale. |
| Stato del progetto | Contesto `1796069800198-446690084528099`. Gli ID MIDI erano `2855FA8F79626956F0397C34F168` e `2FE449295CE42327901762F46AB987F9`. In entrambi i passaggi il runner ha riletto lo stesso banco e gli stessi locatori, con playback attivo e registrazione spenta dopo la risposta. Dopo lo Stop manuale sono stati riletti cursore `6.1.1.0` e locatori iniziali. |

Durante lo sviluppo Artist ha segnalato per un campione sia Play sia Stop all'avvio, prima dell'avanzamento del cursore. La candidata finale attende il trasporto coerente e due posizioni distinte nel pre-roll. Stima l'origine dai timestamp del cursore e verifica la continuità con le letture successive. Un cambio osservato di contesto, tempo, routing o armamento interrompe la prova. La qualifica riguarda playback in 4/4 a tempo fisso con routing noto e margini liberi intorno alla frase. Per attribuire le note a una parte serve ancora la selezione nell'editor di Artist.

## Come leggere il confronto

`midi_readback` e `midi_capture_playback` condividono il confronto. I campi aggregati storici rimangono disponibili. `comparison.matchedCount` conta le note corrispondenti e `differences` descrive le note cambiate, mancanti o inattese, con valori attesi e osservati. Le posizioni attese sono relative alla frase, a 480 tick per quarto. La parte osservata riporta anche attacco e durata in millisecondi. Gli attacchi e i rilasci spaiati hanno un dettaglio separato con canale, altezza e tempo.

Il confronto associa prima gli eventi per canale, altezza e prossimità temporale. Se rimane una sola coppia sullo stesso tasto, confronta anche un attacco fuori tolleranza. Per un cambio di canale o altezza richiede una corrispondenza temporale univoca in entrambe le direzioni. In un accordo ambiguo segnala gli eventi mancanti e inattesi. Gli elenchi di dettaglio hanno un limite di 2.048 righe, con conteggi completi e indicazione di troncamento. [Confronto](../src/CubaseMCP/Midi/NoteReadback.cs) · [Casi di regressione](../tests/CubaseMCP.UnitTests/ComposerTests.cs)

## Compatibilità e integrità

- Build Release con XML generato, zero avvisi ed errori. Superati 109 test xUnit, inclusi nota mancante e aggiuntiva su due voci, singole proprietà discordanti, accordo ambiguo, messaggio spaiato e discontinuità del clock.
- Il catalogo conta 70 strumenti. Tutti i campi e l'ordine delle 66 definizioni 1.0.0 e delle 69 definizioni 1.1 coincidono per MCP `2025-11-25` e `2026-07-28`. Il runner STDIO e il client Codex hanno superato 198 verifiche complessive con Artist collegato. Le due chiamate con spartito valido sono state esercitate separatamente dal runner in una sessione associata.
- SHA-256 dell'EXE candidato estratto `4B8554A07AC6EE2234434476EB1CF20B1F70427FCC56AA9A1C496EC9C6EBAEE6`. La copia CPR e la sorgente della 1.1 coincidono anche dopo la chiusura di Artist (`08037A24D88207ED5B67D70FBB4A4B559FBD972368DD00F1602F78E81B7681FA`). Il bridge installato conserva il digest `A7AA8E8017861A272AF17D4D6073BC2370504129F31BC652AA1BAA81555E40F1`. Verificati tag, ZIP ed EXE della 1.0.0 contro la baseline. [Integrità della baseline](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali)
- I log locali `riferimento.log`, `velocity.log`, `fuori-pre-roll.log` e `regressione.log` sono sotto `artifacts/1.2/cattura/finale/`. [Runner delle prove assistite](../tests/CubaseMCP.Tests/ProjectAssociationCheck.cs)
