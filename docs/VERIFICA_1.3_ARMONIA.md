# Milestone 1.3 · Tonalità e progressione della frase

Il 1° dicembre 2026 l'analisi offline ha ricavato **Do–Fa–Sol–Do, I–IV–V–I**, nelle misure 18–21 di entrambe le revisioni. Tutte le triadi sono maggiori, in stato fondamentale. La lettura armonica coincide anche dopo la correzione di velocity del primo Do2 da 104 a 96. La prova usa i tick e le 40 note già verificati su Artist. [Revisione 1](../tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-r1.json) · [Revisione 2](../tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-r2.json) · [Provenienza delle letture](VERIFICA_1.3_DOCUMENTO.md)

| Misura e primo attacco | Accordo e funzione in Do maggiore | Basso | Eventi di accordi sul primo movimento |
| --- | --- | --- | --- |
| 18, tick 32642 | Do, I, tonica | Do2 · `bass-01` | `chord-01`, `chord-02`, `chord-03` |
| 19, tick 34560 | Fa, IV, predominante | Fa2 · `bass-05` | `chord-07`, `chord-08`, `chord-09` |
| 20, tick 36481 | Sol, V, dominante | Sol2 · `bass-09` | `chord-13`, `chord-14`, `chord-15` |
| 21, tick 38402 | Do, I, ritorno dalla dominante | Do2 · `bass-13` | `chord-19`, `chord-20`, `chord-21` |

Il rapporto completo copre 20 gruppi di attacco. Gli indici `firstFrame` e `lastFrame` collegano ciascun cambio ai cinque gruppi che lo sostengono nella frase. Si possono così ritrovare anche le ripetizioni, per un totale di dieci ID distinti a misura.

## Come leggere un'ipotesi

- **Finestra e metrica.** Gli estremi sono tick assoluti nell'intervallo semiaperto `[startTick, endTick)`. Le note già in suono all'ingresso contribuiscono fino al rilascio. Gli attacchi entro tre tick dal primo formano un gruppo se le note suonano insieme. Il gruppo si ferma prima di un rilascio o di una nuova misura. `tick` è il primo attacco o l'ingresso nella finestra, `sampleTick` l'istante comune. Misura e movimento seguono la mappa metrica. Un cambio metrico avvia una misura e un cambio di tonalità apre una nuova sezione. [Proiezione temporale](../src/CubaseMCP/Music/HarmonicTimeline.cs)
- **Raddoppi e passaggi.** Gli ID di ogni raddoppio sono conservati. Ogni classe di altezza ha un voto e il basso è la nota effettivamente più grave. Una nota superiore di una voce melodica può essere trattata come possibile passaggio quando è breve (al massimo un sedicesimo), fuori movimento e collegata per uno o due semitoni nella stessa direzione ai due attacchi vicini della sua parte. I tre attacchi devono essere singoli, a distanza di al massimo un quarto l'uno dall'altro, con sovrapposizione di al massimo tre tick. Il rapporto conserva l'ID del passaggio e quelli dei due vicini. Le voci con ruolo `chords` o `bass` contribuiscono direttamente alla sonorità.
- **Tonalità.** Se la mappa contiene una dichiarazione attiva, `declaredKey` ne riporta tonica, modo e tick di origine. In sua assenza si confrontano dodici toniche nei sei profili della 1.3. Ogni classe presente nella scala vale +3, ogni classe estranea −4. Il basso sulla tonica vale +2 in apertura e +3 in chiusura. Una quinta sopra la tonica come ultimo basso distinto prima della chiusura aggiunge +2. Il rapporto cita gli eventi per ciascun indizio, conserva i primi tre posti con tutti i pari merito e sviluppa una lettura per ogni chiave al punteggio massimo. Si tratta di pesi euristici. [Stima e attribuzione degli indizi](../src/CubaseMCP/Music/HarmonicAnalysis.cs)
- **Accordo, rivolto e funzione.** Si confrontano le classi udite con il vocabolario di triadi e settime. Una corrispondenza completa ha precedenza. Se manca un solo membro, il rapporto lo nomina e mantiene aperta la lettura. Il punteggio favorisce la corrispondenza completa (+8), l'appartenenza diatonica (+2) e la fondamentale al basso (+1). Una preferenza dovuta al solo basso lascia ambigue le sonorità simmetriche. Le funzioni di tonica, predominante e dominante sono riferite alla tonalità della lettura. I casi cromatici o privi di indizi funzionali sufficienti riportano `undetermined`. Lo spelling di accordi e bassi è dedotto dalle altezze MIDI e dal contesto. `dominantToTonic` identifica un V–I fra letture sostenute consecutive nella stessa misura o in misure adiacenti. [Interpretazione degli accordi](../src/CubaseMCP/Music/ChordInterpretation.cs)

## Controprove

| Variazione dell'input | Esito |
| --- | --- |
| Rimozione della tonalità dichiarata | Do maggiore primo con 28 punti. Le sette classi coprono tutti i 40 eventi. `bass-01` e `bass-16` sostengono la tonica iniziale e finale, `bass-12` l'avvicinamento da Sol. Fra le alternative a 21 punti compaiono La minore naturale e Re dorico. |
| Solo Do e Mi al primo attacco | Do maggiore e Do misolidio condividono il primo posto. Nella lettura in Do maggiore, Do maggiore richiede un Sol e La minore in primo rivolto richiede un La. Entrambi gli accordi restano ipotesi e la progressione è vuota. [Estratto con i due ID originali](../tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-dyad.json) |
| Trasposizione di tutte le note di due semitoni | In Re maggiore, sia dichiarato sia stimato, si ottengono Re–Sol–La–Re, gli stessi gradi e lo stesso ritorno V–I. |
| Inversione dell'ordine degli eventi nel JSON | Il rapporto nativo della revisione 2 coincide byte per byte con quello ottenuto nell'ordine originale. |
| Altri casi sintetici | Verificati finestra con note tenute, silenzio, cambi di metrica e tonalità, basso in rivolto, accordo cromatico, passaggio melodico e interruzione del V–I dopo un accordo ambiguo. [Test offline](../tests/CubaseMCP.UnitTests/HarmonicAnalysisTests.cs) |

## Eseguire la prova

Dalla radice del repository, il comando locale scrive su STDERR un rapporto JSON con identità e revisione del documento. Per esercitare l'ambiguità usare `phrase-dyad.json` con gli stessi estremi.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.HarmonicAnalysisTests
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o artifacts/1.3/armonia/native
& ./artifacts/1.3/armonia/native/CubaseMCP.exe --analyze-harmony tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-r2.json 30720 42240
```

La build Release ha generato la documentazione XML con zero avvisi ed errori. Superati i 178 test di baseline e, dopo l'incremento, tutti i **188 test**. I dieci casi di analisi sono passati anche da una directory di lavoro separata con il corpus incorporato. L'EXE Native AOT win-x64 ha verificato entrambe le revisioni, ordine degli eventi, stima, trasposizione, estratto Do–Mi, note tenute e silenzio. Una finestra vuota ha restituito codice 1. STDOUT è rimasto vuoto in tutte le prove locali.

La candidata ha SHA-256 `C9CFC871F46A4FE599D7AA5C5D52535711E003E842EB5820AEABEDF77395517E`. I rapporti nativi e i risultati xUnit sono in `artifacts/1.3/armonia/`. Il confronto STDIO sulle due revisioni MCP ha confermato campi e ordine delle 66 definizioni stabili e delle 70 definizioni 1.2. Verificati il tag `v1.0.0` al commit `b382634`, i digest dello ZIP e dell'EXE 1.0.0 e quello del CPR sorgente. Il collaudo di questo incremento è offline. [Baseline stabile](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali) · [Prove precedenti su Artist](VERIFICA_1.2_CHIUSURA.md)
