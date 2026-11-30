# Milestone 1.2 · Tempo, metrica, marker ed espressione

Il quarto incremento usa quattro copie indipendenti di `Frase e strumenti.cpr` su Cubase Artist 16.0.5. Tutte partono dalla frase rivista, con 24 note di accordi sul canale 1 e 16 di basso sul canale 2. Il primo Do2 del basso ha velocity 96. La radice delle prove locali è `artifacts/1.2/estensioni/`. Ogni cartella porta il nome del proprio CPR. [Frase di partenza e routing](VERIFICA_1.2_AUDIO.md)

## Tempo e metrica

La misura 20 divide la frase in due metà. In `Tempo.cpr` l'Inspector della traccia Tempo riporta due eventi a gradino, 120 BPM a `1.1.1.0` e 90 BPM a `20.1.1.0`, in 4/4. In `Metrica.cpr` la traccia Metrica riporta 4/4 alla misura 1 e 3/4 alla 20, a 120 BPM. Entrambe le riproduzioni sono partite da misura 17 con il ciclo spento. Il bridge ha campionato posizione e BPM mentre un secondo lettore ha acquisito gli eventi da «CubaseMCP Playback».

| Attacco del basso | Tempo, posizione | Tempo, ms dal primo Do2 | Metrica, posizione | Metrica, ms dal primo Do2 |
| --- | --- | ---: | --- | ---: |
| Do2 iniziale | 18.1 | 0 | 18.1 | 0 |
| Fa2 | 19.1 | 1.998 | 19.1 | 1.999 |
| Sol2 al cambio | 20.1 | 3.999 | 20.1 | 3.998 |
| Sol2 successivo | 20.2 | 4.663 | 20.2 | 4.498 |
| Do2 finale accentato | 21.1 | 6.667 | 21.2 | 6.000 |

Le posizioni della tabella seguono le due mappe lette in Artist. I millisecondi sono differenze fra timestamp WinMM del basso. Dopo il cambio di tempo l'intervallo Sol2–Sol2 è salito a 664 ms, vicino ai 666,7 ms di un quarto a 90 BPM. Dopo il cambio di metrica l'intervallo è stato di 500 ms. Il successivo Do2 accentato cade al secondo movimento della misura 21, quattro quarti dopo il primo Sol2. Il trasporto è passato dal terzo movimento della misura 20 alla misura 21, sempre a 120 BPM. Ciascuna acquisizione contiene 24 attacchi e 24 rilasci sul canale 1, 16 attacchi e 16 rilasci sul canale 2.

Il ritorno MIDI fornisce tempi relativi. La traccia Metrica permette di attribuire il numero di movimento a ciascun attacco. Il bridge ha restituito 27 campioni a 120 BPM e 38 a 90 sulla copia Tempo, 49 a 120 BPM sulla copia Metrica. Il confronto automatico della frase resta qualificato in 4/4 a tempo fisso. Le due variazioni sono verificate per via assistita. Le cartelle `Tempo/` e `Metrica/` contengono ciascuna la schermata `mappa.png`, gli eventi in `midi.log` e le posizioni in `trasporto.json`.

## Marker e curva di volume

In `Automazione.cpr` il marker di ciclo 1 è stato creato con i locatori a 18–20. Spostati i locatori a 13–15, `arrangement_section_recall` li ha riportati a `18.1.1.0` e `20.1.1.0`. L'intervallo è stato riletto a ciclo spento. Il musicista ha autorizzato una sola curva di volume su «Audio 02» in questa finestra. Il panorama dello stesso canale è servito da controllo.

Il binding `channel.volume` identificava «Audio 02 / Volume», il canale `6D3B6CD11FBA82664DEA3D8C91879EA0`. Una prima lettura discordante di Read è stata riconciliata con i pulsanti del canale e una nuova lettura. Un primo invio a cursore oltre l'intervallo ha restituito `failed/outside_authorized_interval` prima del gesto. Riposizionato il cursore, il client STDIO ha sincronizzato Play e la singola curva lineare da 0,30 a 0,68 in 1.200 ms. Il bridge ha restituito `sent` per 12 aggiornamenti da `18.2.1.75` a `18.4.3.75`.

A trasporto fermo è stato spento Write e riletto Read attivo. Due riproduzioni distinte hanno restituito 14 campioni del volume, da −16,1 a −2,49 dB, e 14 campioni del panorama, tutti a 0,5 con display «C». Le posizioni delimitano il gesto inviato. I campioni descrivono il risultato in riproduzione, senza enumerare i punti memorizzati nella corsia. Le letture sono in `Automazione/marker.json` e `Automazione/curva.log`. [Prova precedente con quattro binding](VERIFICA_0.7.md#automazioni)

## Espressione MIDI

In `Espressione.cpr` l'Editor dei tasti ha permesso di disegnare la modulazione sulla sola parte di basso «MIDI 02», canale 2. Nell'Editor elenco sono stati inseriti due pitch bend a gradino e riletti i quattro eventi. Le immagini locali `Espressione/corsie.png` ed `Espressione/elenco.png` documentano la parte. La riproduzione è partita da misura 17 a 120 BPM in 4/4. Nella tabella i tempi hanno per origine il primo Do2 del basso.

| Posizione in Artist | Evento nella parte | Tempo atteso (ms) | Ritorno sul canale 2 (ms e valore) |
| --- | --- | ---: | --- |
| 18.2.1.0 | Inizio rampa CC1, 32 | 500 | 497 ms, CC1 = 31 |
| 18.4.1.0 | Fine rampa CC1, 97 | 1.500 | 1.496 ms, CC1 = 97, ripetuto a 1.542 ms |
| 19.1.4.0 | Pitchbend, +25 nella scala di Artist | 2.375 | 2.370 ms, byte dati 0 e 80, valore a 14 bit 10.240 (+2.048 dal centro) |
| 19.4.1.0 | Pitchbend, 0 | 3.500 | 3.497 ms, byte dati 0 e 64, valore a 14 bit 8.192 (centro) |

Durante la frase sono arrivati 23 messaggi CC1 in ordine crescente o uguale e due pitch bend, tutti sul canale 2. La porta permette di misurare la rampa riprodotta. Il primo valore differisce di un'unità dal punto disegnato e i valori intermedi seguono l'interpolazione di Artist. Per identificare i punti dell'editing e la parte di appartenenza serve la lettura nell'editor. A oltre 10,25 s dal primo Do2 sono arrivati altri tre CC1 e due pitch bend in prossimità dell'arresto, distinti dagli eventi della frase. I dati grezzi sono in `Espressione/midi.log`.

In una riproduzione distinta, `midi_capture_playback` ha acquisito 40 note con zero attacchi o rilasci spaiati. Rispetto allo spartito originale ha restituito `failed/playback_mismatch` per l'unica differenza prevista, il primo Do2 a velocity 96 anziché 104. Il confronto diretto con la cattura **rivista** del terzo incremento ha confermato canale, altezza e velocity di 40/40 note. Gli scarti massimi fra le due esecuzioni sono stati di 2,69 ms sull'attacco e 3,00 ms sulla durata. Il controllo si trova in `Espressione/frase.log`.

## Ripetere la lettura passiva

Aprire la copia interessata, verificare il routing delle due voci verso «CubaseMCP Playback», spegnere il ciclo e posizionare il cursore a misura 17. Dal repository, avviare il client di collaudo dopo la build Release. Alla riga `READY`, avviare Play in Artist. Il client attende fino a un minuto il primo attacco e acquisisce per altri dodici secondi. A fine frase arrestare il trasporto in Artist. Il client apre soltanto l'ingresso WinMM e stampa millisecondi del driver, canale, stato esadecimale e due byte dati decimali. L'opzione di collaudo include CC1 e pitch bend. Il confronto MCP delle note conserva il filtro usato negli incrementi precedenti.

```powershell
$runner = (Resolve-Path 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe').Path
$candidate = (Resolve-Path 'artifacts/1.2/estensioni/estratto/CubaseMCP.exe').Path
& $runner $candidate --observe-midi-lab
```

## Copie e integrità

Le copie con le risorse sono state salvate con il comando nativo di Artist. La sorgente `artifacts/1.2/audio/Progetto/Frase e strumenti.cpr` ha conservato lo SHA-256 `7DF6BE14D333587718AAE95051490B17CE1C1E0B9C472B79708FD06C6663B3A9`.

| CPR sotto `artifacts/1.2/estensioni/` | SHA-256 dopo il salvataggio |
| --- | --- |
| `Tempo/Tempo.cpr` | `EDF0D63344E1CE3A5F9117471CE60D9278752F9951E7498C51E74A9A22769BF9` |
| `Metrica/Metrica.cpr` | `A5880C91E80364861D9D742DA45BD2866A85F8056FFC28E81AC20BC0446AAD48` |
| `Automazione/Automazione.cpr` | `1921BC8670A39D7109DEE01027E7D0FEC1532ADBEA406635782EB268FDCD519D` |
| `Espressione/Espressione.cpr` | `21B2F7547CDB156663AF1B86CCF754D220A72913E1C1DDD23DF82FD814152D33` |

La build Release ha generato la documentazione XML con zero errori e avvisi. Sono passati 109 test xUnit e 198 verifiche di integrazione sulla candidata Native AOT estratta, inclusi bridge e client Codex. SHA-256 della candidata `FB6552E0D79BB8AD5C8664CE6B32C51C5204166F5227623BCE58857FDAF98DA7`. Entrambe le revisioni MCP hanno superato il confronto delle 66 definizioni stabili e delle 69 della 1.1. Il tag `v1.0.0` punta a `b382634`. ZIP ed eseguibile 1.0.0 e bridge installato 0.8.0 corrispondono ai digest di riferimento. [Baseline stabile](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali)
