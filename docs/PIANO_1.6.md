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

## Incrementi successivi

| Incremento | Consegna prevista | Prova di accettazione |
| --- | --- | --- |
| 2 · Qualificare le fonti della DAW | Leggere fonte, unità, finestra, punto della catena e freschezza dei rapporti MixConsole e SuperVision. Riutilizzare le acquisizioni archiviate di Ring05, Stereo Out, insert 15 post-fader. | Dal verbale 0.9 si attendono −25,4 e −28,9 LUFS, −8,24 e −11,84 dBTP. B − A vale −3,5 LU e −3,60 dB. Verificare anche il rifiuto di una finestra diversa e il caso del display fermo. [Misure archiviate](VERIFICA_0.9.md) · [Confronto già disponibile](../src/CubaseMCP/Studio/AudioSession.cs) |
| 3 · Scelta timbrica, mix e ascolto | Sulla ripresa di r4 identificare gli strumenti, i preset effettivamente disponibili e il routing di melodia e basso. Motivare un solo intervento reversibile e dichiarare il risultato sonoro atteso. | Su una copia identificata in Artist, ascoltare A e B dallo stesso cursore per la stessa durata, annotare il giudizio del musicista e rileggere il parametro e le misure disponibili sullo stesso punto della catena. Verificare il ripristino di A. [Forma della ripresa](VERIFICA_1.5_MCP.md#forma-e-ruoli) · [Precedente di routing e ascolto](VERIFICA_1.2_AUDIO.md) |
| 4 · Consegna MCP | Esporre a Codex il rapporto con fonti, finestre, unità, differenze e motivi delle indisponibilità. | Sul binario Native AOT estratto, ripetere il caso offline dal client e confrontare il catalogo con le 76 definizioni della 1.5 su entrambi i protocolli. Collegare i risultati al verbale separato dell’ascolto in Artist. |

Per le misure dal progetto, le fonti già qualificate sono i meter MixConsole e il modulo Loudness di SuperVision nelle condizioni del collaudo 0.9. Se una misura richiede telemetria continua al campione, documentare la lacuna. L’eventuale proposta di Audio Probe VST3 segue la decisione già registrata e richiede un’approvazione dedicata. [Decisione sulle fonti di misura](DECISIONS.md#misure-audio-e-audio-probe-nella-09)
