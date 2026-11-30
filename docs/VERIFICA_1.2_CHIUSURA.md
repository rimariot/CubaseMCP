# Milestone 1.2 · Riapertura della frase rivista e valutazione di chiusura

**30 novembre 2026, Cubase Artist 16.0.5.** Dopo «File → Salva», la chiusura del progetto e la riapertura di `Frase verificata.cpr` dal percorso completo, il ritorno MIDI ha confermato **40/40 note** rispetto alla riproduzione immediatamente precedente al salvataggio. Il responsabile del progetto ha approvato la chiusura della milestone 1.2 nel perimetro assistito verificato. [Decisione](DECISIONS.md#chiusura-della-milestone-12-nel-perimetro-assistito) · [Criteri del piano](PIANO_1.2.md#consegna-della-12)

## Confronto dopo la riapertura

| Oggetto | Atteso | Osservato e fonte |
| --- | --- | --- |
| Frase rivista, misure 18–21 | 24 note di accordi sul canale 1 e 16 di basso sul canale 2, a 120 BPM in 4/4 | Cattura passiva con nove campioni di pre-roll, 40 coppie complete e zero attacchi o rilasci spaiati. Tra prima e dopo coincidono canale, altezza e velocity di ogni nota. Scarti massimi di 3,46 ms sull'attacco e 2,00 ms sulla durata, entro la tolleranza di 60 ms. |
| Correzione del basso | Solo il primo Do2 passa da velocity 104 a 96 rispetto allo spartito originale | L'Editor elenco di MIDI 02 mostra Do2 a `18.1.1.2`, fine `18.1.3.1`, velocity 96. Gli altri tre accenti sono a 104 e le dodici note restanti a 92. Sullo spartito originale MCP segnala `failed/playback_mismatch` con una sola differenza, la velocity del MIDI 48 sul canale 2. |
| Accordi di controllo | Do, Fa, Sol, Do maggiore, con due attacchi per misura | Nell'Editor elenco della parte MIDI 01 si leggono le 24 note sul canale 1. Il primo Do3–Mi3–Sol3 è a velocity 90, il successivo a 78. Il confronto con la cattura precedente conferma tutte le occorrenze. |
| Due parti | Inizio `17.1.1.0`, fine `23.1.1.0`, durata `6.0.0.0` | La riga info di Artist riporta i tre valori su ciascuna parte, selezionata singolarmente sulla propria traccia. Le due righe hanno gli stessi estremi. La selezione distinta attribuisce le note alla parte. |
| Routing MIDI | «CubaseMCP Notes 1/2» → «CubaseMCP Playback» sui rispettivi canali 1/2 | `midi_record_targets` restituisce le due assegnazioni prima e dopo il salvataggio. In entrambe le catture il banco registrabile comprende sette tracce, tutte disarmate e con monitor spento. |
| Accordi, strumento e preset | HALion Sonic con «House Piano Chords» | Nell'editor dell'istanza 02 il primo slot è «House Piano Chords», uscita Main. Nell'Inspector la traccia strumento usa All MIDI Inputs, canale 1 e Stereo Out. MCP rileva HALion Sonic 7.5.10.1206, 3.537 parametri, `S1 Mute` su Off. |
| Basso, strumento e preset | Retrologue con «Basic Saw Bass» | L'editor dell'istanza 03 mostra «Basic Saw Bass». Nell'Inspector si leggono All MIDI Inputs, canale 1 della traccia strumento e Stereo Out. MCP rileva Retrologue 2.5.0.1062, 420 parametri e `Master Volume` a 0,0 dB. Il canale 2 appartiene alla distinta traccia di ritorno MIDI. |
| Media del progetto | WAV disponibile nella cartella della copia | Il Pool riaperto riporta 1 file audio, 1 in uso, 0 esterni e 0 video. Il percorso di Ring05 termina in `chiusura/Progetto/Audio/Ring05.wav`. Riprodotto l'evento su Audio 01 dalla misura 1, con armamento e monitor spenti. Il VU è passato da `-oo` a un massimo campionato di −11,9, con Clip spento nei 12 campioni. |

Il progetto consegnato ha le parti instradate sulla porta di ritorno MIDI. I due strumenti conservano i suoni usati nel terzo incremento per l'ascolto separato e congiunto, confermato dal musicista. Il progetto di ascolto con le parti già sugli strumenti è conservato a parte in `artifacts/1.2/audio/Progetto/Ascolto accordi e basso.cpr`. [Prova di routing e ascolto](VERIFICA_1.2_AUDIO.md)

## Salvataggio, identità e prove ripetibili

1. Dalla sorgente del terzo incremento `audio/Progetto/Frase e strumenti.cpr` è stata creata una copia di preparazione. In Artist, «Backup del progetto» ha raccolto il WAV nella cartella Audio della nuova copia `chiusura/Progetto/Frase verificata.cpr`. Entrambi i percorsi sono relativi a `artifacts/1.2/`.
2. Sulla nuova copia sono stati portati i locatori da 1–1 a 17–23 come riscontro del salvataggio. Con ciclo spento e cursore a 17, la candidata ha eseguito discovery, associazione di sola osservazione e cattura passiva. Il confronto con la cattura rivista del terzo incremento ha confermato 40/40 note, con scarti massimi di 4,41 ms sull'attacco e 3,00 ms sulla durata.
3. Riportato il cursore a 17, «File → Salva» ha cambiato l'impronta del CPR. «File → Chiudi» ha rimosso la finestra del progetto. A progetto chiuso, una lettura del trasporto ha restituito `failed/timeout`. Il percorso completo è stato reimmesso in «File → Apri». All'attivazione, il cursore era a 17 e i locatori erano 17–23, prima di selezionare le parti.
4. La nuova discovery ha restituito `unbound`. Una nuova ricevuta e il riscontro del percorso hanno permesso l'associazione `verified/assisted` con `observationOnly=true`. Il contesto è passato da `1796075413998-30664622954154996` a `1796075594322-7142632812094845`. Gli ID dei due canali MIDI sono ricomparsi uguali. L'identità persistente del progetto resta indisponibile nel bridge 0.8.0. Il trasporto è stato fermato dopo ciascuna riproduzione e riportato a misura 17.

Per ripetere il confronto dopo la riapertura, usare il runner Release con lo stato in `artifacts/1.2/chiusura/stato`, i locatori a 17–23, il cursore a 17 e le tracce disarmate. Avviare Play in Artist quando il runner lo richiede e attendere l'esito prima di Stop.

```powershell
$env:CUBASEMCP_STATE_DIR = (Resolve-Path 'artifacts/1.2/chiusura/stato').Path
$runner = (Resolve-Path 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe').Path
$candidate = (Resolve-Path 'artifacts/1.2/estensioni/estratto/CubaseMCP.exe').Path
& $runner $candidate --routing-lab 18 'artifacts/1.2/chiusura/prima.log'
```

Le evidenze locali in `artifacts/1.2/chiusura/` comprendono `prima.log`, `riaperta.log`, `letture-artist.json` e `media-playback.json`. Le immagini `bordi-*`, `elenco-*`, `routing-*`, `preset-*` e `pool.png` riportano le letture native.

| File | Momento | SHA-256 |
| --- | --- | --- |
| Frase e strumenti.cpr, sorgente | Prima e dopo la prova | `7DF6BE14D333587718AAE95051490B17CE1C1E0B9C472B79708FD06C6663B3A9` |
| Frase verificata.cpr | Appena creato dal backup | `78595202CF6A71B8B182B8F23ADBAE323B2B4E82C7EEEC29BF647D9E126A8865` |
| Frase verificata.cpr | Dopo «Salva» e dopo la riapertura | `3D15288484410B7B08E560B840B02741E01AFE13C887FF84BAE713DF6A4190F2` |
| Ring05.wav, 1.132.740 byte | Copia nel Pool e file di riferimento Windows | `5CCD70CC38F07D3565258F30045F8D09C518B7D07186217615BA9F1BF9D92868` |

## Valutazione dei criteri

| Criterio | Esito e perimetro |
| --- | --- |
| Musicale | Soddisfatto. Realizzazione e correzione della parte nell'editor di Artist, confronto nota per nota via MCP, ascolto tramite template e recupero dopo il salvataggio nativo. Il confronto automatico dei tempi è qualificato a tempo fisso in 4/4. Tempo variabile e metrica hanno una verifica assistita su copie dedicate. Marker, curva di volume e messaggi espressivi hanno riscontri specifici, incluso lo scarto iniziale di un'unità sul CC1. [Revisione](VERIFICA_1.2_REVISIONE.md) · [Ascolto](VERIFICA_1.2_AUDIO.md) · [Estensioni](VERIFICA_1.2_ESTENSIONI.md) |
| Protezione | Soddisfatto per il percorso provato. Alla riapertura la candidata ha richiesto una nuova associazione. Selezionato il basso, la lettura del precedente bersaglio HALion ha restituito `failed/channel_selection_changed`. Il trasporto simulato verifica zero comandi di modifica su identità ambigua, ricevute invalidate da disconnessione o timeout e cancellazione prima o dopo la lettura di conferma. La perdita della risposta a una scrittura produce `unknown` dopo un solo invio. Il workflow rilegge l'effetto prima della ripresa. Le prove di perdita della risposta in volo sono simulate. Il confronto musicale esclude note duplicate e modifiche alle 39 note di controllo. [Associazione su A e B](VERIFICA_1.1_CHIUSURA.md#due-copie-con-lo-stesso-nome) · [Associazione e cancellazione](../tests/CubaseMCP.UnitTests/ProjectDiscoveryTests.cs) · [Invio senza risposta](../tests/CubaseMCP.UnitTests/ProjectTests.cs) · [Riconciliazione](../tests/CubaseMCP.UnitTests/StudioTests.cs) |
| Compatibilità | Soddisfatto. Build Release con XML, zero errori e avvisi. Superati 109 test xUnit, inclusi quelli con trasporto simulato. Sulla candidata Native AOT estratta del quarto incremento sono passate 123 verifiche STDIO e 75 della fase client Codex su Artist. Il primo tentativo nel sandbox si era fermato alla discovery del client. Nella ripetizione completa Codex ha scoperto tutti i 70 strumenti. Il confronto separato ha confermato campi e ordine delle 66 definizioni 1.0.0 e delle 69 della 1.1 sulle revisioni MCP `2025-11-25` e `2026-07-28`. [Baseline 1.0.0](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali) · [Candidata estratta](VERIFICA_1.2_ESTENSIONI.md#copie-e-integrità) |

Il tag `v1.0.0` punta a `b3826345f8ad867cc230dec014a4d0f1f7c103a4`. Gli SHA-256 dello ZIP 1.0.0, dell'EXE stabile, dell'EXE candidato e del bridge 0.8.0 installato coincidono con i rispettivi verbali. I log della regressione sono `xunit.trx`, `integrazione-codex.log`, `catalogo-1.0.log` e `catalogo-1.1.log`.

Il perimetro approvato comprende identificazione assistita della copia, editing e salvataggio nativi, verifica passiva delle note e uso dei due preset su questa workstation. Il salvataggio via MCP, il caricamento generico dei preset e la portabilità delle librerie VST su un'altra macchina restano da qualificare.
