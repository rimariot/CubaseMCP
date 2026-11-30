# Milestone 1.2 · Revisione del primo Do del basso

Il 30 novembre 2026, su Cubase Artist 16.0.5, il primo Do del basso è passato da velocity **104 a 96** nella copia locale `artifacts/1.2/revisione/Progetto/Frase rivista.cpr`. Il ritorno MIDI ha confermato **24 note di accordi e altre 15 note di basso invariate**, anche dopo aver chiuso e riaperto il CPR. Tutte le prove hanno usato il bridge installato 0.8.0 e il trasporto nativo in sola riproduzione. [Piano 1.2](PIANO_1.2.md) · [Frase di riferimento](VERIFICA_1.2_CATTURA.md)

## Realizzazione in Artist

1. Duplicata la cartella di «Cattura passiva» e aperto il CPR rinominato «Frase rivista», scegliendo la nuova cartella di progetto in Artist. Nella finestra Progetto la frase iniziale occupava due parti da `5.1.1.0` a `11.1.1.0`. Una parte vuota su «MIDI 01» andava da `13.1.1.0` a `15.1.1.0`.
2. Selezionate le due parti iniziali insieme e usati «Modifica → Copia» e «Incolla» sulla zona libera con cursore a `17.1.1.0`. Si conserva così l'esecuzione originale, inclusi i piccoli scarti dalla griglia. Le due nuove parti hanno inizio `17.1.1.0`, fine `23.1.1.0` e durata `6.0.0.0`. Le note occupano le misure 18–21, con una misura libera prima e una dopo.
3. Eseguita la prima cattura delle due voci. I bordi identici e il nome della prima parte sulla riga info lasciavano ambigua la selezione multipla. Prima di modificare, un clic nello spazio vuoto ha azzerato la selezione. Selezionata poi la sola parte sulla riga «MIDI 02» e controllati nome e bordi nella riga info. «MIDI → Apri l'Editor elenco» ha mostrato 16 righe sul canale 2.
4. Nella prima riga, Do2 (MIDI 48), inizio `18.1.1.2`, fine `18.1.3.1`, è stata modificata la sola cella di velocity. Dopo Invio, l'editor riportava 96. Le altre tre note accentate mostravano 104 e le dodici restanti 92. Richiuso l'editor, la riga info delle due parti selezionate singolarmente confermava i bordi 17–23. La parte vuota di controllo conservava inizio 13, fine 15 e durata di due misure.
5. Riprodotte entrambe le voci corrette e, separatamente, le due parti originali. Salvata la copia con «File → Salva», chiusa e riaperta dalla cartella `revisione/Progetto`. Dopo una nuova associazione è stata riprodotta di nuovo la zona rivista.

## Risultati delle catture

| Riproduzione | Primo Do del basso | Confronto con lo spartito iniziale | Scarto massimo di attacco / durata rispetto allo spartito |
| --- | ---: | --- | ---: |
| Nuova zona prima della modifica, `prima.log` | 104 | 40/40 | 3,10 / 6 ms |
| Stessa zona dopo la modifica, `dopo.log` | 96 | 39/40, unica differenza `velocity` | 4,08 / 5 ms |
| Zona originale alle misure 6–9 dopo la modifica, `controllo.log` | 104 | 40/40 | 4,02 / 5 ms |
| Zona rivista dopo la riapertura, `riaperta.log` | 96 | 39/40, unica differenza `velocity` | 4,09 / 5 ms |

Ogni cattura contiene 40 coppie Note On/Off complete, zero messaggi spaiati e nove posizioni di pre-roll. Lo spartito inviato a MCP mantiene il primo Do a 104 in tutti i passaggi. L'esito `failed/playback_mismatch` nelle due riproduzioni corrette identifica esattamente il cambio richiesto al tick relativo 0, canale 2, altezza 48.

Il runner confronta anche le note effettivamente ricevute nelle due versioni. Accoppia le occorrenze della stessa altezza sullo stesso canale in ordine temporale, controlla le velocity esatte e misura gli scarti di attacco e durata su ogni coppia. Fra prima e dopo, i massimi sulle 40 note sono **2,02 ms e 3 ms**. Fra prima e riaperta sono **2,99 ms e 2 ms**, entro la tolleranza di 60 ms del collaudo a 120 BPM in 4/4. [Confronto fra catture](../tests/CubaseMCP.Tests/NoteRevisionCheck.cs)

## Ripetere la verifica

La candidata Native AOT e lo spartito sono quelli del primo incremento. Le acquisizioni sono locali sotto `artifacts/1.2/revisione/`. Per ripetere l'intera prova, partire da una nuova copia del progetto iniziale, eseguire il primo comando del runner dopo l'incolla e il secondo dopo la correzione. Per verificare direttamente il progetto consegnato, impostare `$baseline` a `artifacts/1.2/revisione/prima.log` ed eseguire soltanto l'ultimo comando.

```powershell
$env:CUBASEMCP_STATE_DIR = (Resolve-Path 'artifacts/1.2/revisione/stato').Path
$runner = (Resolve-Path 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe').Path
$candidate = (Resolve-Path 'artifacts/1.2/cattura/finale/estratto/CubaseMCP.exe').Path
$baseline = 'artifacts/1.2/revisione/prima-' + [guid]::NewGuid().ToString('N') + '.log'
& $runner $candidate --revision-lab 18 | Tee-Object -FilePath $baseline
& $runner $candidate --revision-lab 18 $baseline
```

Prima di ogni esecuzione confermare il percorso della copia in Artist, fermare il trasporto, disattivare il ciclo e posizionarsi a `17.1.1.0`. Disarmare anche la traccia che Artist seleziona all'apertura. Dopo il messaggio del runner avviare Play e attendere l'esito prima di Stop. Per il controllo delle parti originali usare `--passive-lab` con cursore a `5.1.1.0`.

Nella prova il banco completo aveva cinque tracce disarmate. «MIDI 01» e «MIDI 02» avevano monitor spento, ingressi «CubaseMCP Notes 1/2» e uscita «CubaseMCP Playback» rispettivamente sui canali 1 e 2. Il runner ha riletto gli ID `2855FA8F79626956F0397C34F168` e `2FE449295CE42327901762F46AB987F9` e i locatori `1.1.1.0` prima e dopo i passaggi. Il contesto è passato da `1796071209676-371020319596318` a `1796071639720-7268131767332888` alla riapertura. La selezione della parte e la scrittura avvengono in Artist. Il ritorno MIDI misura le due voci in riproduzione.

## Integrità e regressione

- SHA-256 del CPR sorgente `08037A24D88207ED5B67D70FBB4A4B559FBD972368DD00F1602F78E81B7681FA`. SHA-256 del CPR rivisto e salvato `764630C16F879F1BA2F52AE1446442B833DA021BD068A48087FFC4967E9EA2D3`.
- Verificati i digest della candidata Native AOT e del bridge 0.8.0 contro il primo incremento. Build Release con XML generato, zero avvisi ed errori, 109 test xUnit superati. Il runner STDIO e il client Codex hanno superato 198 verifiche con Artist collegato. [Digest della candidata e del bridge](VERIFICA_1.2_CATTURA.md#compatibilità-e-integrità)
- Le 66 definizioni 1.0.0 e le 69 definizioni 1.1 coincidono per campi e ordine su entrambe le revisioni MCP. Verificati il tag `v1.0.0` e gli SHA-256 di ZIP ed EXE contro la baseline stabile. [Baseline 1.0.0](VERIFICA_1.0.md)
