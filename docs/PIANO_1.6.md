# Piano di sviluppo 1.6 · Advanced Audio Intelligence

**2 dicembre 2026.** La base è il commit locale `e91ea1b` su `codex/milestone-1.5`, che registra la chiusura della 1.5 a Cubase chiuso. L’obiettivo della 1.6 è motivare una scelta timbrica o un intervento di mix con misure di fonte nota, confrontare due passaggi A/B in condizioni equivalenti e verificare il risultato all’ascolto. La r4 della 1.5 identifica le tre voci, le sezioni e le 180 note cui riferire un futuro passaggio in Artist. [Decisione di chiusura](DECISIONS.md#chiusura-della-milestone-15-a-cubase-chiuso) · [Sound design, mixing e misure nella visione 2.0](VISION_2.0.md#9-sound-design-mixing-e-audio-intelligence)

## Primo incremento · Misura di un segnale stereo noto

**Caso di accettazione offline.** Quanto cambiano i livelli dei due canali quando si dimezza l’ampiezza? A Cubase chiuso, xUnit costruisce in memoria due finestre stereo di un secondo. Il rapporto identifica il segnale sintetico del test come fonte e riporta frequenza di campionamento, canali, intervallo in frame, fondo scala, unità e disponibilità di ciascuna metrica.

**Ingresso riproducibile.** Usare 48.000 frame a 48 kHz, intervallo `[0, 48000)`, due canali in fase e fondo scala lineare pari a 1. Per l’indice di frame `n`, porre `s = sin(2π × 1000 × n / 48000)`. In A i campioni sinistro e destro sono `0,5 × s` e `0,25 × s`. In B dimezzare entrambi i canali di A. La finestra contiene esattamente 1.000 periodi e include i massimi della sinusoide.

| Passaggio e canale | Picco dei campioni, dBFS | RMS, dBFS | Fattore di cresta, dB |
| --- | ---: | ---: | ---: |
| A · sinistro | −6,0206 | −9,0309 | 3,0103 |
| A · destro | −12,0412 | −15,0515 | 3,0103 |
| B · sinistro | −12,0412 | −15,0515 | 3,0103 |
| B · destro | −18,0618 | −21,0721 | 3,0103 |

Gli attesi usano `20 × log10(ampiezza)` per il picco e `ampiezza / √2` per l’RMS lineare. La differenza fra i due livelli in dB è il fattore di cresta. Lo zero dBFS corrisponde al valore lineare 1 anche per l’RMS. In pianificazione i valori sono stati controllati sommando i quadrati dei 48.000 campioni, indipendentemente da queste formule.

### Criteri del primo test xUnit

1. **Misure per canale.** Confrontare i dodici valori della tabella con tolleranza assoluta di 0,001 dB. Attesi zero campioni a fondo scala (`|x| ≥ 1`) su ciascun canale. La correlazione stereo di Pearson sull’intera finestra è +1 in entrambi i passaggi, con tolleranza di 0,000001.
2. **Confronto A/B.** Per ciascun canale B − A deve dare −6,0206 dB sia per il picco sia per l’RMS e 0 dB per la cresta. Ripetendo il calcolo sugli stessi campioni devono coincidere misure, metadati di fonte ed esito del confronto. Se B dichiara una frequenza di campionamento diversa, il confronto deve indicare l’incompatibilità e omettere i delta.
3. **Silenzio e metriche mancanti.** Sostituire entrambi i canali con zeri. Picco e RMS lineari devono valere zero. Per i livelli logaritmici, la cresta e la correlazione, il rapporto JSON deve dare un valore nullo con la ragione fisica pertinente (silenzio o varianza nulla). Per tutti i passaggi, loudness integrato in LUFS e true peak in dBTP devono risultare indisponibili con l’indicazione che questa analisi calcola picco dei campioni e RMS. Il silenzio e una misura indisponibile devono essere distinguibili.

### Collaudo offline del 3 dicembre 2026

I sette casi xUnit dedicati sono passati a Cubase Artist chiuso. I dodici livelli della tabella rientrano nella tolleranza di 0,001 dB. Su entrambi i canali, B − A vale −6,0206 dB per picco e RMS e 0 dB per la cresta. Entrambe le finestre hanno correlazione +1 entro 0,000001 e zero campioni a fondo scala. Ricalcolando A e B dagli stessi buffer si ottiene un rapporto JSON identico. [Test xUnit](../tests/CubaseMCP.UnitTests/StereoSampleMeasurementTests.cs)

Nel silenzio, picco e RMS lineari valgono zero. Per i livelli in dBFS e la cresta il valore è `null` con motivo `silence`. Per la correlazione il motivo è `zero_variance`, anche quando un solo canale è costante. Loudness integrato (LUFS) e true peak (dBTP) riportano sempre `available: false`, valore `null` e motivo `sample_peak_and_rms_only`. Il confronto con B a 44,1 kHz restituisce `sample_rate_mismatch` e omette i delta. Anche uno scarto di un frame nell’inizio o nella lunghezza rende le finestre incompatibili. [Analisi e rapporto JSON](../src/CubaseMCP/Studio/StereoSampleMeasurement.cs)

Il primo comando ripete i sette casi dalla radice del repository con .NET 10. Il secondo esegue la suite completa, che nel collaudo ha superato tutti i 260 test.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.StereoSampleMeasurementTests
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
```

La build Release ha generato la documentazione XML del modulo e dei test. In una prova separata, il client di integrazione ha avviato il server Native AOT Windows x64 e superato 114 controlli di protocollo con `--expect-aot` e `CUBASEMCP_STATE_DIR` impostata su `artifacts/1.6/test-state`. La prova delle misure audio è la suite xUnit sopra indicata.

## Secondo incremento · Confronto delle acquisizioni Ring05

Il 3 dicembre 2026 il collaudo offline ha riletto le due acquisizioni del 29 novembre con `mastering_compare`. Il modulo Loudness 2 di SuperVision 16.0.5.54 ha fornito i display via DirectAccess. I record identificano il canale, l’istanza e lo slot `insert.15`. Il nome **Stereo Out** e la posizione **post-fader** vengono dal verbale della sessione Artist. Le copie di prova conservano i campi originali e aggiungono questa attribuzione in `chainPoint.documentedPlacement`. Per una cattura priva di annotazione il rapporto indica `null` in quel campo. [Verbale Artist](VERIFICA_0.9.md) · [Acquisizioni di prova](../tests/CubaseMCP.UnitTests/Fixtures/Audio)

| Misura | A | B | B − A |
| --- | ---: | ---: | ---: |
| Loudness integrato | −25,4 LUFS | −28,9 LUFS | −3,5 LU |
| True peak | −8,24 dBTP | −11,84 dBTP | −3,60 dB |
| Range mostrato dal modulo | 4,9 LU | 4,9 LU | 0 LU |

La finestra richiesta parte da `1.1.1.0` e dura 16.000 ms in entrambi i passaggi. La posizione di arresto osservata è `9.2.1.33` per A e `9.1.4.99` per B. Il rapporto conserva questi due arresti, il cui scarto risente del polling e dell’arresto del trasporto. Entrambi i passaggi hanno 34 variazioni su 49 letture. L’ultima variazione cade a 16.103 ms per A e a 16.027 ms per B. La freschezza si riferisce ai cambiamenti osservati durante quel passaggio.

Il confronto richiede la stessa partenza e la stessa durata anche con `reference: true`, che permette un altro programma o canale nello stesso progetto. Una finestra diversa restituisce `measurement_scope_mismatch`. Una lettura senza variazioni verificate restituisce `unverified_measurement`. In entrambi i casi il rapporto omette i delta. Nella prova archiviata a editor chiuso SuperVision manteneva −28,6 LUFS e −11,56 dBTP. MixConsole osservava due nuovi callback numerici in 1.286 ms sul meter del canale, con un massimo campionato di −12 dB. La cattura SuperVision restituì `unknown / no_live_supervision_updates`. [Prove xUnit](../tests/CubaseMCP.UnitTests/Ring05MeasurementTests.cs)

Il primo comando ripete gli 11 casi Ring05 con le risorse incorporate. Il secondo esegue la suite completa, che ha superato tutti i 271 test a Cubase chiuso.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.Ring05MeasurementTests
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
```

Nella prova su Windows x64, il server Native AOT ha riletto le due copie annotate da un archivio di test tramite lo strumento esistente `mastering_compare`. Il rapporto JSON su STDIO contiene gli stessi delta della tabella. Il client di integrazione ha superato tutti i 114 controlli di protocollo con `--expect-aot`. La build Release ha generato la documentazione XML del server e dei test.

## Incrementi successivi

| Incremento | Consegna prevista | Prova di accettazione |
| --- | --- | --- |
| 3 · Scelta timbrica, mix e ascolto | Sulla ripresa di r4 identificare gli strumenti, i preset effettivamente disponibili e il routing di melodia e basso. Motivare un solo intervento reversibile e dichiarare il risultato sonoro atteso. | Su una copia identificata in Artist, ascoltare A e B dallo stesso cursore per la stessa durata, annotare il giudizio del musicista e rileggere il parametro e le misure disponibili sullo stesso punto della catena. Verificare il ripristino di A. [Forma della ripresa](VERIFICA_1.5_MCP.md#forma-e-ruoli) · [Precedente di routing e ascolto](VERIFICA_1.2_AUDIO.md) |
| 4 · Consegna MCP | Esporre a Codex il rapporto con fonti, finestre, unità, differenze e motivi delle indisponibilità. | Sul binario Native AOT estratto, ripetere il caso offline dal client e confrontare il catalogo con le 76 definizioni della 1.5 su entrambi i protocolli. Collegare i risultati al verbale separato dell’ascolto in Artist. |

Per le misure dal progetto, le fonti già qualificate sono i meter MixConsole e il modulo Loudness di SuperVision nelle condizioni del collaudo 0.9. Se una misura richiede telemetria continua al campione, documentare la lacuna. L’eventuale proposta di Audio Probe VST3 segue la decisione già registrata e richiede un’approvazione dedicata. [Decisione sulle fonti di misura](DECISIONS.md#misure-audio-e-audio-probe-nella-09)
