# Piano di sviluppo 1.5 · Arrangement & Orchestration

**Chiusura approvata il 2 dicembre 2026** per i quattro incrementi collaudati a Cubase chiuso. [Decisione](DECISIONS.md#chiusura-della-milestone-15-a-cubase-chiuso) · [Verbale MCP](VERIFICA_1.5_MCP.md)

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

## Secondo incremento · Transizione alla ripresa

**Partitura attesa.** Applicare la transizione alla revisione 2 del primo incremento. Nella battuta 24 il basso tiene Do per due movimenti, passa a Re sul terzo e a Sol sul quarto. Il Sol risolve sul Do della ripresa. Il pad di Do maggiore si rilascia all'ingresso del Sol, lasciando un quarto (480 tick) alla sola melodia con il basso. Gli intervalli indicano attacco incluso e rilascio escluso, in tick assoluti.

| Voce e canale | Evento | Altezza MIDI | Velocity | Attacco | Rilascio |
| --- | --- | ---: | ---: | ---: | ---: |
| Basso · 2 | `b24.bass.1` | 36 (Do1) | 76 | 44160 | 45120 |
| Basso · 2 | `b24.bass.2` | 38 (Re1) | 76 | 45120 | 45600 |
| Basso · 2 | `b24.bass.3` | 43 (Sol1) | 76 | 45600 | 46080 |
| Pad · 3 | `b24.pad.1`, `b24.pad.2`, `b24.pad.3` | 48, 52, 55 | 68 | 44160 | 45600 |
| Basso · 2 | `b25.bass.1` | 36 (Do1) | 76 | 46080 | 48000 |
| Melodia · 1 | `b24.lead.4`, poi `b25.lead.1` | 60, 60 | 80, 90 | 45600, 46080 | 46080, 46560 |

Il registro della melodia è 60–67. Confrontare per ID tutte le sue 128 note e le origini con r2. In r3 sono attesi 178 eventi, con quattro durate modificate (il primo Do del basso e la triade del pad) e due nuove note di basso. Sul confine tra sviluppo e ripresa devono suonare solo `b25.lead.1` e `b25.bass.1`.

**Collaudo del 1° dicembre 2026 a Cubase chiuso.** Superati tutti i 246 test xUnit. L’anteprima ha verificato il rilascio del pad tra i tick 45599 e 45600 e il passaggio dal Sol al Do tra i tick 46079 e 46080. Tutte le 128 note della melodia coincidono per ID, parte, canale, altezza, velocity, attacco e durata, con le stesse origini di r2. Sull’eseguibile Native AOT Windows x64, `music_compare_revisions` ha confermato le quattro durate e le due aggiunte, e `music_preview_midi` ha riprodotto le voci attive ai quattro tick. Il rapporto xUnit, i documenti r2 e r3, il confronto e l’anteprima del confine si trovano in `artifacts/1.5/transizione`. [Test di accettazione](../tests/CubaseMCP.UnitTests/ThemeArrangementTests.cs)

Per ripetere il caso con la velocity del pad a 68, passare `--transition` dopo la richiesta di revisione del primo incremento.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.ThemeArrangementTests
$lab = 'artifacts/1.5/transizione'
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
$exe = "$lab/native/CubaseMCP.exe"
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
$motif = "$corpus/two-bar-motif-r1.json"
$variation = "$corpus/two-bar-motif-variation.json"
$edit = "$corpus/four-section-pad-velocity.json"
& $exe --arrange-theme $motif $variation $edit 2> "$lab/r2.json"
& $exe --arrange-theme $motif $variation $edit --transition 2> "$lab/r3.json"
```

## Terzo incremento · Densità del basso nella ripresa

Il comando locale `--revise-density` legge l’arrangiamento r3 salvato nel secondo incremento. Nelle battute 29 e 30 sostituisce le due fondamentali tenute con quattro note da due movimenti a velocity 76. Il basso passa da 8 a 10 note nelle otto battute della ripresa e la partitura passa da 178 a 180 note. [Richiesta di revisione](../tests/CubaseMCP.UnitTests/Fixtures/Music/four-section-return-density.json)

| Battuta | Nota rimossa da r3 | Note aggiunte in r4, in ordine di attacco | Tick assoluti di attacco | Durata di ciascuna |
| --- | --- | --- | --- | ---: |
| 29 | `b29.bass.1` · Do | `b29.bass.2` · Do (36), `b29.bass.3` · Sol (43) | 53760, 54720 | 960 |
| 30 | `b30.bass.1` · Fa | `b30.bass.2` · Fa (41), `b30.bass.3` · Do (36) | 55680, 56640 | 960 |

**Blocco per traccia e sezione.** È modificabile la parte `return.bass`, sul canale 2, tra i tick 46080 incluso e 61440 escluso. Sono bloccati la melodia, il pad e tutte le parti di introduzione, tema e sviluppo. Il controllo risolve la parte effettiva di ogni nota rimossa e aggiunta. Una violazione rifiuta l’intera richiesta, anche dopo una sostituzione valida. Il documento e la revisione indicati nella richiesta devono corrispondere alla sorgente. Ogni aggiunta richiede un ID nuovo rispetto all’intera r3 e alle altre aggiunte.

**Origini e ripetibilità.** Per ciascuna delle quattro aggiunte, `densityOrigins` identifica la nota rimossa e la sua revisione sorgente. Le 128 voci di `melodyOrigins` continuano a identificare l’occorrenza, l’evento e la revisione del motivo. Applicare la richiesta due volte alla stessa r3 deve produrre due r4 identiche. Applicare la richiesta per r3 a r4 deve segnalare la revisione errata.

**Collaudo del 1° dicembre 2026 a Cubase chiuso.** Superati tutti i 252 test xUnit. Il confronto per ID ha confermato le due rimozioni, le quattro aggiunte e l’identità delle 176 note comuni, comprese quelle della transizione al tick 46080. I test hanno verificato i blocchi sia sulle rimozioni sia sulle aggiunte, le 128 origini melodiche e le quattro nuove origini del basso. Sull’eseguibile Native AOT Windows x64, due esecuzioni dalla r3 del collaudo precedente hanno prodotto file r4 identici byte per byte. Il confronto MCP ha restituito gli stessi sei ID e il comando locale ha respinto due richieste miste per voce o sezione bloccata. Le evidenze sono in `artifacts/1.5/densita`. [Test di accettazione](../tests/CubaseMCP.UnitTests/ThemeArrangementTests.cs)

Per ripetere il caso dalla radice del repository, usare il file r3 del secondo incremento.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.ThemeArrangementTests
$lab = 'artifacts/1.5/densita'
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
$exe = "$lab/native/CubaseMCP.exe"
$source = 'artifacts/1.5/transizione/r3.json'
$edit = 'tests/CubaseMCP.UnitTests/Fixtures/Music/four-section-return-density.json'
& $exe --revise-density $source $edit 2> "$lab/r4.json"
```

## Quarto incremento · Consegna al client

Il 1° dicembre 2026, a Cubase chiuso, il client Codex ha letto dall’EXE Native AOT estratto le quattro sezioni, le otto parti e i ruoli delle tre voci. Ha confrontato i sei ID del basso tra r3 e r4 e ricostruito le anteprime multitraccia di 178 e 180 note. Su entrambi i protocolli le 75 definizioni della 1.4 coincidono con le prime 75 della candidata. Il nuovo strumento è `music_arrange_theme`. [Verbale, evidenze e comandi di ripetizione](VERIFICA_1.5_MCP.md)
