# Milestone 1.3 · Intervalli, scale e accordi

Il 1° dicembre 2026 la suite offline ha verificato la costruzione e la trasposizione di scale, triadi e accordi di settima. Do–Mi–Sol e Mi–Sol–Do hanno entrambi fondamentale Do. Nel primo caso il basso è Do e l'accordo è in stato fondamentale. Nel secondo il basso è Mi e l'accordo è in primo rivolto. [Casi musicali eseguibili](../tests/CubaseMCP.UnitTests/MusicTheoryTests.cs)

## Convenzioni

- **Altezze e intervalli.** Temperamento equabile a 12 semitoni e registro di Artist, con Do3 = MIDI 60. Un intervallo contiene due distanze orientate, i passi fra lettere e i semitoni. Da Do a Do diesis sono 0 passi e 1 semitono, da Do a Re bemolle 1 passo e 1 semitono. Il ritorno usa l'opposto di entrambe le distanze. Una nota fuori da MIDI 0–127 produce l'errore `pitch_out_of_range`. [Altezze e trasposizione](../src/CubaseMCP/Music/SpelledPitch.cs)
- **Scale.** Il compilatore e il motore condividono i profili maggiore, minore naturale, dorico, misolidio, minore armonica e minore melodica. Per quest'ultima si usa la forma jazz, con sesto e settimo grado alzati in entrambe le direzioni rispetto alla minore naturale. Ogni grado mantiene la propria lettera. [Profili e gradi](../src/CubaseMCP/Music/MusicalScale.cs)
- **Accordi.** Per costruire una triade o una settima si sovrappongono terze sul grado richiesto. Per riconoscere una disposizione, le lettere delle note identificano la pila di terze e i semitoni ne determinano la qualità. La nota più grave determina il rivolto anche in posizione aperta o con raddoppi. Il grado della fondamentale e l'appartenenza di tutte le note alla scala si verificano separatamente. Il riconoscimento richiede uno spelling e una triade o settima completa. [Costruzione e riconoscimento](../src/CubaseMCP/Music/TertianChord.cs)

## Risultati offline

| Prova | Risultato |
| --- | --- |
| Enarmonia | Do diesis 3 e Re bemolle 3 valgono MIDI 61. La trasposizione enarmonica della triade `C#3 E#3 G#3` produce `Db3 F3 Ab3` e conserva le altezze 61, 65, 68. Il ritorno recupera le tre grafie iniziali. |
| Minori di La | In minore armonica il VII è Sol diesis e la settima su quel grado è Sol♯–Si–Re–Fa, diminuita. In minore melodica la discesa inizia La–Sol♯–Fa♯–Mi. |
| Settime e rivolti | Verificate le qualità sui sette gradi di ciascuna delle sei scale, in stato fondamentale e nei tre rivolti, per 168 disposizioni. Il V7 di Do in terzo rivolto ha Fa al basso. Trasposto in Re maggiore ha fondamentale La e basso Sol, ancora in terzo rivolto. |
| Armonia cromatica in Do maggiore | Re♭–Fa–La♭ è una triade maggiore sul II abbassato. Fa–La♭–Do è una triade minore sul IV naturale. Entrambe risultano fuori scala, anche se la fondamentale della seconda è diatonica. |
| Registro | Provate sette trasposizioni da ciascuna delle 128 altezze MIDI. Per ogni risultato ammesso, l'intervallo inverso recupera anche lo spelling e l'ottava. Verificato il rifiuto dell'intera trasposizione quando una nota di una scala o di un accordo supera il limite. |

## Ripetere la prova

Il comando locale `--chord` riceve tonica con ottava, profilo, grado da 1 a 7, numero di note (3 o 4) e rivolto (0 per lo stato fondamentale). Una tonica finale facoltativa trasporta l'intera disposizione. La sintassi delle note usa lettere A–G, `#` o `b` e l'ottava. L'esempio porta il V7 di Do in Re, conservando il terzo rivolto.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.MusicTheoryTests
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o artifacts/1.3/teoria/native
& ./artifacts/1.3/teoria/native/CubaseMCP.exe --chord C3 major 5 4 3 D3
```

- **Build e xUnit.** Baseline di 132 test superata prima dell'incremento. Build Release con XML generato, zero avvisi ed errori. Superati tutti i 178 test, inclusi i 46 casi della teoria, ripetuti anche in una directory di lavoro separata. Il corpus della frase rivista 1.3 resta tra i casi di regressione. [Documento e corpus](VERIFICA_1.3_DOCUMENTO.md)
- **Native AOT win-x64.** Eseguiti otto casi musicali con risultato atteso e due errori di registro, tutti con STDOUT vuoto. Il validatore locale ha riletto le due parti e le 40 note della revisione 2. SHA-256 della candidata `B2A14C393A46299405D5769C8B445007A8D03EE4846AD65A7128BD1F816770A6`. Rapporti in `artifacts/1.3/teoria/`.
- **Compatibilità.** Su entrambe le revisioni MCP il confronto STDIO ha confermato campi e ordine delle 66 definizioni stabili e delle 70 definizioni 1.2. Per `midi_compose` sono state confrontate direttamente le risposte degli EXE stabile e candidato. Le quattro scale pubblicate producono le stesse 21 note sui sette gradi. Le due scale aggiunte si usano nel dominio offline e nel comando locale. I digest dello ZIP e dell'EXE 1.0.0, il tag `v1.0.0` al commit `b382634` e il digest del CPR sorgente 1.2 corrispondono ai verbali. Questo incremento usa le prove musicali offline. [Baseline stabile](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali) · [Ultimo collaudo del client e di Artist](VERIFICA_1.2_CHIUSURA.md)
