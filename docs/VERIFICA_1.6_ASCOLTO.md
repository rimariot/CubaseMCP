# Ripresa di r4 · Ascolto in Cubase Artist 16.0.5

Il 3 dicembre 2026 il musicista ha ascoltato due volte le battute 25–32 della ripresa, prima con il basso a **0,00 dB** (A), poi a **−3,62 dB** (B). Dopo il secondo confronto ha riferito «non ho sentito grandi differenze». La copia è stata salvata con il mix A ripristinato.

## Partitura e registrazione

La sorgente musicale è `artifacts/1.5/densita/r4.json`, documento `four-section-theme` revisione 4. La copia di lavoro è stata creata da `artifacts/1.3/collaudo/Progetto/Frase verificata.cpr` con il relativo media del Pool. Artist ha mostrato il percorso completo all’apertura ed è stata selezionata la nuova cartella di lavoro. Il musicista ha autorizzato espressamente la registrazione delle 42 note della ripresa su questa copia. [Partitura e voci](VERIFICA_1.5_MCP.md#forma-e-ruoli)

Il runner ha proiettato i tick della sezione sul sequencer a 480 tick per quarto e verificato tempo fisso di 120 BPM, 4/4, ciclo spento, identità delle due porte e banco inizialmente disarmato. Il ritorno MIDI della regione ha restituito zero note prima della presa. Sono state armate MIDI 01 e MIDI 02, inviate le 42 note sulle rispettive porte `CubaseMCP Notes 1` e `CubaseMCP Notes 2` e disarmate le due tracce. In una riproduzione indipendente su `CubaseMCP Playback` sono tornate tutte le 32 note di melodia e le 10 di basso, con canale, altezza e velocity attesi. Scarto massimo di attacco **2,32 ms** e di durata **6 ms**, entro i 60 ms della prova. Zero Note On o Note Off spaiati. [Runner della presa](../tests/CubaseMCP.Tests/ProductionTake.cs)

Per ripetere la presa su una nuova copia predisposta, il runner accetta `CubaseMCP.Tests.exe <server.exe> --return-take <r4.json> <contesto-attivo> --confirmed` dopo la conferma del musicista. Confronta il contesto con quello della copia identificata e controlla che il ritorno MIDI sia vuoto nella regione prima di armare le due tracce.

## Strumenti e intervento

Le due nuove parti registrate hanno bordi da `24.1.1.0` a `34.1.1.0`, comprendendo il pre-roll e l’arresto. In Artist sono state spostate verticalmente sulle rispettive tracce strumento mantenendo gli stessi bordi. Le note suonano dalla misura 25 fino all’inizio della 33.

| Voce | Traccia e preset nell’Inspector | Slot strumento via DirectAccess | Uscita |
| --- | --- | --- | --- |
| Melodia | House Piano Chords | HALion Sonic 7.5.10.1206 | Stereo Out |
| Basso | Basic Saw Bass | Retrologue 2.5.0.1062 | Stereo Out |

L’intervento B modifica un solo controllo, il fader MixConsole di Basic Saw Bass. L’attesa dichiarata prima dell’ascolto era che emergesse meglio il piano, conservando la leggibilità dei movimenti Do–Sol e Fa–Do del basso nelle battute 29–30. Il valore normalizzato di A era 0,78908658. Al valore richiesto di 0,64 Artist ha riletto −3,62 dB. Ogni esecuzione del workflow ha verificato il parametro e il relativo rollback ha riletto 0,78908658 e 0,00 dB.

## Finestre e misure

Tutti i passaggi partono dal cursore verificato `25.1.1.0` e coprono le stesse otto battute, pari a 16 secondi musicali. Il bridge ha comandato lo stop alla prima osservazione della misura 33. Le posizioni effettive riportate sotto includono la latenza del polling e dell’arresto. Il meter principale di Stereo Out fornisce un massimo **campionato** in dB dai nuovi callback numerici. Il flag di clip è rimasto spento in tutti i campioni. Loudness integrato e true peak sono indisponibili per questi passaggi, misurati con i meter MixConsole.

| Ascolto | Fader basso | Nuove letture VU | Massimo campionato Stereo Out | Arresto osservato |
| --- | ---: | ---: | ---: | --- |
| Primo A | 0,00 dB | 39 | −6,8 dB | 33.2.1.52 |
| Primo B | −3,62 dB | 42 | −8,7 dB | 33.2.1.47 |
| Secondo A | 0,00 dB | 41 | −7,3 dB | 33.2.1.38 |
| Secondo B | −3,62 dB | 41 | −8,3 dB | 33.1.4.86 |

La differenza B − A fra i massimi campionati sul bus vale −1,9 dB al primo ascolto e −1,0 dB al secondo. Le due serie di campioni documentano sia il cambiamento misurato sia la variabilità del polling. Il giudizio del musicista dopo il riascolto è riportato in apertura.

## Copia consegnata e verifiche

Artist ha salvato e riaperto `artifacts/1.6/ascolto/Progetto/Ascolto ripresa 1.6.cpr`. Alla riapertura le due parti erano sulle tracce strumento. Il bridge ha riletto il fader del basso a 0,00 dB e il cursore a 25.1.1.0. Il trasporto era fermo, il ciclo spento, le sette tracce registrabili disarmate e tutti i monitor spenti.

| File | SHA-256 |
| --- | --- |
| CPR sorgente della 1.3 | `3D15288484410B7B08E560B840B02741E01AFE13C887FF84BAE713DF6A4190F2` |
| CPR della ripresa salvato con A | `A5A9D7510231280A851198F3F7479797BD33FAE887EFAA90111AA009A6369B90` |
| Partitura r4 | `C3F46A1493EE4B152FB2629D87642E8B3C7D73A9A5B1BC7C72085FF022AB018D` |

Le evidenze locali in `artifacts/1.6/ascolto` comprendono `presa.log` per l’invio e il ritorno MIDI, `confronto.json` e `riascolto.json` per i campioni, i parametri e i rollback. La candidata Native AOT Windows x64 ha verificato tramite STDIO compilazione nativa, collegamento, trasporto e banco registrabile dopo la riapertura in `riapertura-native.json`. La build Release ha generato la documentazione XML. La suite xUnit ha superato 271 test.
