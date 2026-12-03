# 1.8 · AI Creative Composer

## Primo incremento · Due armonizzazioni della stessa melodia

La 1.8 parte dal commit di chiusura `63355ce` della 1.7. Il primo incremento realizza offline un caso di co-composizione previsto dalla visione del progetto. Il musicista conserva il tema e specifica due direzioni armoniche. Il comando locale `--harmonize-brief` restituisce due partiture Musical Document v1 e indica, battuta per battuta, quali note melodiche sostengono l’accordo scelto. [Obiettivi del compositore](VISION_2.0.md#7-ai-creative-composer--creazione-musicale-sofisticata) · [Chiusura della 1.7](DECISIONS.md#chiusura-della-milestone-17-nel-perimetro-offline)

### Il caso di Curva in Re

Il primo ingresso è il brief melodico della 1.4. Da questo il compositore ricostruisce *Curva in Re*, 16 note in quattro battute di 3/4 a 96 BPM. Il secondo ingresso specifica due insiemi ordinati di gradi ammessi, il grado finale di ciascuna proposta, il registro MIDI 36–55 e la velocity 58. L’accompagnamento tiene una triade in stato fondamentale per battuta sul canale 2. Ogni versione conserva sul canale 1 gli eventi della melodia con gli stessi ID, attacchi, durate, altezze e velocity. [Brief melodico](../tests/CubaseMCP.UnitTests/Fixtures/Music/curva-in-re-brief.json) · [Brief armonico](../tests/CubaseMCP.UnitTests/Fixtures/Music/curva-in-re-harmony.json)

| Battuta | Funzione melodica | Proposta «tonica» | Proposta «aperta» |
| --- | --- | --- | --- |
| 1 | Tema | Re minore · 1200 tick | Fa maggiore · 720 tick |
| 2 | Sequenza | Mi minore · 1080 tick | Sol maggiore · 600 tick |
| 3 | Ripresa | Re minore · 1200 tick | Fa maggiore · 720 tick |
| 4 | Retrogrado | Re minore · 1200 tick | Sol maggiore · 480 tick |

I tick indicano per quanto tempo la melodia suona note della triade, su 1440 tick di melodia per battuta. Il motore sceglie la triade ammissibile con la durata maggiore. A parità prevale il primo grado nell’ordine del brief. Nella seconda battuta, Sol maggiore copre Sol e Si per 600 tick. Anche Mi e Sol, che appartengono a Do maggiore, totalizzano 600 tick. L’ordine del brief seleziona Sol maggiore. Nell’ultima battuta prevale il grado finale richiesto. Così lo stesso Re conclude una versione sulla tonica e l’altra sul IV grado dorico.

Le triadi devono rientrare nel registro e restare sotto la nota melodica più grave della battuta. Il comando segnala la proposta e la battuta se il registro impedisce la scelta. Rifiuta anche due profili che produrrebbero la stessa progressione. Il rapporto conserva i due brief e, per ogni accordo, il grado, la fondamentale, la qualità e gli ID degli eventi che contribuiscono al conteggio. La valutazione eseguita è simbolica. La preferenza fra i due accompagnamenti richiede un ascolto del musicista.

### Ripetere il collaudo

Da PowerShell, nella radice del repository, il comando seguente scrive il rapporto JSON su STDERR. La proprietà `alternatives` contiene le due partiture di 28 note ciascuna, con 16 note melodiche e 12 di accompagnamento.

```powershell
$lab = 'artifacts/1.8/armonizzazione'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
& "$lab/native/CubaseMCP.exe" --harmonize-brief "$corpus/curva-in-re-brief.json" "$corpus/curva-in-re-harmony.json" 2> "$lab/proposte.json"
$report = Get-Content -Raw "$lab/proposte.json" | ConvertFrom-Json
$report.alternatives | ForEach-Object { $_.bars | Format-Table melodyPartId, degree, root, quality, reason, chordToneTicks }
```

Il 3 dicembre 2026 la build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati **326 test xUnit**, inclusi i 12 casi dedicati ad accordi, conservazione del tema, parità, trasposizione, ripetibilità e vincoli incompatibili. Su Native AOT Windows x64, due avvii del comando hanno restituito rapporti identici byte per byte con STDOUT vuoto. Impostando il registro a 39–54, il comando ha segnalato la chiusura impossibile di «tonica» in battuta 4 ed è uscito con codice 1. I rapporti locali e il risultato xUnit si trovano in `artifacts/1.8/armonizzazione`. [Prove xUnit](../tests/CubaseMCP.UnitTests/BriefHarmonizerTests.cs)

Lo strumento MCP esistente `music_preview_midi` ha riletto 28 eventi da ciascuna partitura. Il confronto diretto fra gli eseguibili 1.7 e 1.8 ha confermato 79 definizioni MCP identiche e nello stesso ordine su `2025-11-25` e `2026-07-28`. Sul nuovo EXE sono passati anche i 20 controlli STDIO di regressione del Blueprint offline di r4.

## Secondo incremento · Revisione di una battuta

Nella battuta 2 di *Curva in Re* il brief di «aperta» ammette sia Sol maggiore (IV) sia Do maggiore (VII). La revisione sceglie Do maggiore. La prima proposta aveva premiato Sol maggiore per l’ordine dei gradi in caso di parità. Entrambi gli accordi coprono 600 dei 1440 tick di melodia. Con la nuova triade contribuiscono Mi e Sol, identificati da `bar2.n1` e `bar2.n3`. La chiusura sul IV grado in battuta 4 è ancora quella del brief. [Richiesta di revisione](../tests/CubaseMCP.UnitTests/Fixtures/Music/curva-in-re-harmony-edit.json)

Il comando `--revise-harmony` legge il rapporto delle due proposte già composto e una richiesta con `documentId`, `baseRevision`, `bar` (numerata da 1) e `degree`. La partitura `curva-in-re.aperta` passa da r1 a r2. Il risultato include entrambe le alternative e si può usare come ingresso di una revisione successiva. Una richiesta basata su una revisione superata viene rifiutata. Richiedere il grado già presente sulla revisione corrente restituisce la stessa revisione.

| Evento d’accompagnamento nella battuta 2 | Altezza MIDI r1 | Altezza MIDI r2 |
| --- | --- | --- |
| `bar2.harmony.n1` | 43 · Sol | 48 · Do |
| `bar2.harmony.n2` | 47 · Si | 52 · Mi |
| `bar2.harmony.n3` | 50 · Re | 55 · Sol |

### Ripetere la revisione

Usare il file `proposte.json` ottenuto nella sezione precedente. Da PowerShell, il comando scrive su STDERR il rapporto aggiornato.

```powershell
$lab = 'artifacts/1.8/revisione'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
& "$lab/native/CubaseMCP.exe" --revise-harmony 'artifacts/1.8/armonizzazione/proposte.json' "$corpus/curva-in-re-harmony-edit.json" 2> "$lab/proposte-r2.json"
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.BriefHarmonizerTests
```

Il 3 dicembre 2026 la suite ha superato **335 test xUnit**, inclusi nove casi nuovi per la revisione. Il confronto fra le anteprime verifica tutti i 16 eventi melodici e tutti i 21 eventi delle battute 1, 3 e 4 di «aperta», con ID, parte, voce, canale, tick, durata, altezza e velocity. Un confronto dell’intera proposta «tonica» serializzata ne verifica anche la revisione r1 e le evidenze per battuta. I test coprono inoltre una seconda modifica sul rapporto r2, i limiti del registro e il grado finale imposto dal brief. [Test di revisione](../tests/CubaseMCP.UnitTests/BriefHarmonizerTests.cs)

L’EXE Native AOT Windows x64 ha applicato la richiesta al rapporto archiviato del primo incremento. Lo strumento MCP esistente `music_compare_revisions` ha rilevato soltanto i tre cambi di altezza della tabella, conservando mappe, parti e voci. Due applicazioni sullo stesso r1 hanno restituito il medesimo rapporto byte per byte. Il tentativo di riapplicare la richiesta per r1 al risultato r2 è uscito con codice 1. Le evidenze locali sono `proposte-r2.json`, `confronto.json` e `suite.trx` in `artifacts/1.8/revisione`.

## Terzo incremento · Rubrica tecnica

Il comando locale `--compare-harmonizations` legge il rapporto salvato dopo la revisione. Identifica ogni partitura con il suo ID e numero di revisione e ricava le misure dagli eventi MIDI simbolici. Il riferimento comune è la melodia `curva-in-re` r1, in Re dorico. Il campo `musicalPreference` vale `requires_listening` perché la scelta musicale spetta al musicista dopo l’ascolto.

| Criterio | «tonica» r1 | «aperta» r2 |
| --- | --- | --- |
| Eventi identici alla melodia di riferimento | 16 su 16 | 16 su 16 |
| Accordi, dalla prima alla quarta battuta | Re minore · Mi minore · Re minore · Re minore | Fa maggiore · Do maggiore · Fa maggiore · Sol maggiore |
| Tick di melodia su note della triade, per battuta | 1200 · 1080 · 1200 · 1200 | 720 · 600 · 720 · 480 |
| Copertura sull’intera frase | 4680 / 5760 tick · 81,25% | 2520 / 5760 tick · 43,75% |
| Registro MIDI dell’accompagnamento, ammesso 36–55 | 38–47 | 41–55 |
| Distanza minima fra melodia e accompagnamento | 17 semitoni | 9 semitoni |
| Movimento totale delle tre voci nei cambi di battuta | 12 semitoni | 48 semitoni |
| Salto singolo massimo | 2 semitoni | 7 semitoni |
| Gradi distinti e chiusura prevista dal brief | 2 gradi · i, rispettata | 3 gradi · IV, rispettata |

L’identità della melodia comprende ID delle note, parte, voce, canale, attacco, durata, altezza e velocity. La copertura somma la durata delle note melodiche la cui classe di altezza appartiene alla triade tenuta nella battuta. Il denominatore è la somma delle durate di tutte le note melodiche. Il rapporto conserva gli ID che contribuiscono al numeratore. In battuta 2 di «aperta» r2 sono Mi e Sol (`bar2.n1` e `bar2.n3`), per 600 tick sull’accordo di Do maggiore.

La distanza minima usa la nota melodica più grave e la nota di accompagnamento più acuta di ogni battuta. Per il movimento, la rubrica ordina dal basso all’acuto le tre altezze dell’accompagnamento e confronta le posizioni corrispondenti fra battute consecutive. Somma gli spostamenti assoluti e riporta il maggiore. I cambi di «aperta» r2 valgono rispettivamente 21, 21 e 6 semitoni complessivi. Ogni proposta viene verificata rispetto ai gradi e alla chiusura del proprio brief.

### Ripetere il confronto

Usare `proposte-r2.json` ottenuto con il secondo incremento. Il rapporto JSON è su STDERR.

```powershell
$lab = 'artifacts/1.8/rubrica'
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
& "$lab/native/CubaseMCP.exe" --compare-harmonizations 'artifacts/1.8/revisione/proposte-r2.json' 2> "$lab/confronto.json"
$report = Get-Content -Raw "$lab/confronto.json" | ConvertFrom-Json
$report.alternatives | Format-Table id, revision, matchingMelodyNotes, chordTonePercent, totalMotionSemitones
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.HarmonyRubricTests
```

Il 3 dicembre 2026 la build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati **344 test xUnit**, inclusi i nove casi della rubrica. I test confrontano i valori della tabella con conteggi indipendenti e verificano che una modifica delle note venga rilevata anche quando le annotazioni armoniche archiviate riportano ancora l’accordo precedente. Controllano inoltre una melodia alterata, i vincoli del brief, il rifiuto di partiture incompatibili e la conservazione dell’ordine delle proposte. [Test xUnit](../tests/CubaseMCP.UnitTests/HarmonyRubricTests.cs)

L’EXE Native AOT Windows x64 ha confrontato il rapporto archiviato del secondo incremento. Due esecuzioni hanno prodotto lo stesso JSON byte per byte con STDOUT vuoto. Il confronto e il risultato xUnit sono in `artifacts/1.8/rubrica/confronto.json` e `artifacts/1.8/rubrica/suite.trx`.
