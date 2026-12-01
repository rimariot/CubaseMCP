# Piano di sviluppo 1.5 · Arrangement & Orchestration

**1° dicembre 2026.** La base è il commit locale `42f0208`, che registra la chiusura della 1.4 a Cubase chiuso. L'obiettivo della 1.5 è sviluppare un tema in una forma multisezionale di almeno 32 battute, assegnare ruoli a tracce distinte, governare densità e transizioni e verificare una revisione circoscritta. [Decisione di chiusura 1.4](DECISIONS.md#chiusura-della-milestone-14-a-cubase-chiuso) · [Roadmap musicale 2.0](VISION_2.0.md)

## Primo incremento · Dal motivo a quattro sezioni

**Brief di accettazione.** «Apri con la melodia sola. Fai entrare il basso nella seconda sezione e il pad nella terza. Nella ripresa togli il pad per riportare in primo piano il tema. Poi dai più rilievo al pad nelle ultime due battute dello sviluppo, conservando melodia e basso».

**Ingresso.** Usare il motivo `two-bar-motif` r1 e la regola ritmica della 1.4. La frase di quattro battute è formata dal motivo nelle prime due e dalla variante r2 nelle successive. Ripeterla due volte per sezione. Il documento atteso `four-section-theme` r1 è in Do maggiore, 4/4 a 120 BPM, con 480 tick per quarto. La numerazione delle battute parte da 1. [Motivo](../tests/CubaseMCP.UnitTests/Fixtures/Music/two-bar-motif-r1.json) · [Regola ritmica](../tests/CubaseMCP.UnitTests/Fixtures/Music/two-bar-motif-variation.json) · [Partitura indipendente della variante](../tests/CubaseMCP.UnitTests/Fixtures/Music/two-bar-motif-r2.json)

| Sezione | Battute incluse | Tick assoluti, fine esclusa | Voci attive | Note attese |
| --- | --- | --- | --- | ---: |
| Introduzione · `intro` | 1–8 | [0, 15360) | Melodia | 32 |
| Tema · `theme` | 9–16 | [15360, 30720) | Melodia, basso | 40 |
| Sviluppo · `development` | 17–24 | [30720, 46080) | Melodia, basso, pad | 64 |
| Ripresa · `return` | 25–32 | [46080, 61440) | Melodia, basso | 40 |

| Voce e ruolo | Regola per ricostruire la partitura attesa |
| --- | --- |
| `lead` · melodia, canale 1 | Conservare per tutte le otto occorrenze della frase altezze, velocity, attacchi e durate della proposta e della risposta. Le 128 note sono riconducibili a occorrenza, ID e revisione del motivo sorgente. |
| `bass` · basso, canale 2 | Una fondamentale sul primo movimento di ogni battuta attiva, tenuta per 1920 tick a velocity 76. Ripetere Do–Fa–Sol–Do, altezze MIDI 36, 41, 43, 36. Sono 24 note. |
| `pad` · armonia, canale 3 | Una triade simultanea sul primo movimento di ogni battuta dello sviluppo, tenuta per 1920 tick a velocity 60. Ripetere le disposizioni MIDI (48, 52, 55), (48, 53, 57), (50, 55, 59), (48, 52, 55). Sono 24 note. |

Ogni coppia sezione–voce attiva ha una parte con ID `<sezione>.<voce>` e i bordi della sezione. Gli ID di nota seguono la forma `b23.pad.1`, con battuta a due cifre e posizione a partire da 1. Nel pad la posizione segue l'altezza crescente. Il documento v1 contiene voci, parti e note. Il risultato di arrangiamento deve anche identificare le sezioni, l'origine delle occorrenze melodiche e l'ambito della revisione.

### Criteri del primo test xUnit a Cubase chiuso

1. **Forma e partitura.** Generare r1 dal brief e confrontare per ID l'anteprima con gli attesi ricostruiti dalle regole sopra. Attesi 3 canali, 8 parti e 176 note distinte. La densità è di 4, 5, 8 e 5 note per battuta nelle rispettive sezioni, contando singolarmente le note simultanee. L'ultimo rilascio cade al tick 61440, a 64 secondi. Una seconda elaborazione degli stessi input deve riprodurre gli stessi ID, origini e valori.
2. **Revisione selettiva.** Richiedere r2 alzando da 60 a 68 la velocity delle tre note del pad nelle battute 23 e 24. Gli attacchi assoluti sono 42240 e 44160. Il confronto deve restituire esattamente `b23.pad.1`–`b23.pad.3` e `b24.pad.1`–`b24.pad.3`, con la sola velocity modificata. Confrontare anche le altre 170 note, i bordi delle sezioni e delle parti, le origini e le mappe. Rileggere r1 per verificare che conservi i valori iniziali.
3. **Conflitto.** Nella stessa richiesta includere la modifica ammessa a `b23.pad.1` e una modifica a `b23.bass.1`, con il basso bloccato. Attesi il rifiuto dell'intera richiesta, una diagnostica che identifichi evento e voce protetta e la r1 integra.

**Verifica degli attesi durante la pianificazione.** Sull'EXE Native AOT della 1.4 sono stati passati in memoria due documenti v1 costruiti con le regole del caso. `music_preview_midi` ha restituito 176 note nelle quattro sezioni, con ultimo rilascio a 61440. `music_compare_revisions` ha individuato i sei cambi di velocity previsti. [Contratti MCP di riferimento](VERIFICA_1.4_MCP.md)

**Primo incremento verificato il 1° dicembre 2026 a Cubase chiuso.** xUnit ha confrontato per ID tutte le 176 note generate, le 128 origini melodiche e le densità di ogni battuta. Il confronto integrale di r1 e r2 ha confermato i sei cambi da 60 a 68 e l'identità delle altre 170 note, delle sezioni e delle origini. Nella richiesta mista, il tentativo su `b23.bass.1` ha identificato la voce bloccata `bass` e lasciato integra r1, inclusa `b23.pad.1`. Superati 243 test xUnit, di cui quattro dedicati all'arrangiamento. Sull'EXE Native AOT Windows x64 sono stati ripetuti generazione, revisione e conflitto. Le evidenze locali sono in `artifacts/1.5/forma`. [Test di accettazione](../tests/CubaseMCP.UnitTests/ThemeArrangementTests.cs)

### Ripetere la generazione e la revisione

Il comando locale `--arrange-theme` costruisce la proposta e la risposta dal motivo e dalla variazione, poi le orchestra secondo il brief. Restituisce su STDERR un oggetto JSON con il documento v1, le quattro sezioni, le 128 origini melodiche e la voce e le battute modificabili. Il terzo file, facoltativo, indica gli eventi da portare alla velocity richiesta. Il controllo usa la voce della parte e i tick effettivi della nota. Se un evento viola il vincolo, il comando termina con codice 1 e una diagnostica. [Richiesta per il pad](../tests/CubaseMCP.UnitTests/Fixtures/Music/four-section-pad-velocity.json) · [Richiesta con basso bloccato](../tests/CubaseMCP.UnitTests/Fixtures/Music/four-section-locked-bass.json)

Dalla radice del repository, a Cubase chiuso, eseguire i test e generare entrambe le revisioni.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.ThemeArrangementTests
$lab = 'artifacts/1.5/forma'
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
$exe = "$lab/native/CubaseMCP.exe"
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
$motif = "$corpus/two-bar-motif-r1.json"
$variation = "$corpus/two-bar-motif-variation.json"
& $exe --arrange-theme $motif $variation 2> "$lab/r1.json"
& $exe --arrange-theme $motif $variation "$corpus/four-section-pad-velocity.json" 2> "$lab/r2.json"
& $exe --arrange-theme $motif $variation "$corpus/four-section-locked-bass.json"
```

## Incrementi successivi

| Incremento | Consegna e criterio di accettazione |
| --- | --- |
| 2 · Tessiture e transizioni | Preparare l'ingresso nella ripresa con un movimento del basso nella battuta 24 e un rilascio anticipato del pad. Dichiarare registri, attacchi e rilasci attesi prima della trasformazione. Verificare per voce la transizione al tick 46080 e l'integrità della melodia. |
| 3 · Revisione per sezione e traccia | Estendere il caso a una richiesta che cambi la densità di una sezione con aggiunte e rimozioni. Rendere espliciti ruoli e sezioni bloccati. Verificare differenze per ID, conflitti, conservazione delle origini e ripetibilità dalla stessa revisione. |
| 4 · Consegna al client | Far leggere a Codex forma, ruoli e differenze e ricostruire l'anteprima multitraccia sull'EXE Native AOT estratto. Confrontare il catalogo con le 75 definizioni della 1.4 su entrambi i protocolli. Un eventuale riscontro in Artist avrà un verbale proprio con copia del progetto, routing per voce ed eventi riletti. |
