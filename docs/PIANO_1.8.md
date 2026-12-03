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
