# Piano di sviluppo 1.4 · Advanced Composition Engine

**1° dicembre 2026.** La 1.4 parte dal commit locale `f333b3e`, che chiude la 1.3. Il primo obiettivo è dare al musicista una risposta verificabile alla richiesta «Mantieni le note del mio motivo e cambia il ritmo». La consegna della milestone è una frase originale descritta da note esplicite, con una variante riproducibile, una spiegazione delle trasformazioni e un'anteprima degli eventi pronti per Cubase. [Decisione di chiusura 1.3](DECISIONS.md#chiusura-della-milestone-13-nel-perimetro-collaudato) · [Visione 2.0, roadmap musicale](VISION_2.0.md)

## Primo incremento · Un motivo di due battute e la sua variante ritmica

**Brief.** In Do maggiore, scrivere una linea che sale da Do a Sol nella prima battuta e torna a Do per gradi nella seconda. La prima versione procede per quarti. Nella variante allungare la prima nota di ciascuna battuta di una croma e far entrare la seconda sul levare del secondo movimento. Il terzo movimento deve tornare sul battere.

**Dati del caso.** Documento v1 `two-bar-motif`, revisione 1 per il motivo e 2 per la variante. Entrambe le revisioni usano 480 tick per quarto. Dal tick 0 valgono 120 BPM, 4/4 e Do maggiore (`C`, `major`). La voce `lead` ha ruolo `melody` e canale MIDI 1. La parte `theme` copre le prime due battute, nell'intervallo assoluto `[0, 3840)`. La tabella usa gli attacchi relativi alla parte (`offsetTick`) e le durate in tick (`durationTicks`). L'estremo finale è escluso. Nella convenzione di Artist, Do3 è MIDI 60.

| ID evento | Nota | MIDI | Velocity | Attacco r1 | Durata r1 | Attacco r2 | Durata r2 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| m01 | Do3 | 60 | 90 | 0 | 480 | 0 | 720 |
| m02 | Mi3 | 64 | 76 | 480 | 480 | 720 | 240 |
| m03 | Sol3 | 67 | 84 | 960 | 480 | 960 | 480 |
| m04 | Mi3 | 64 | 78 | 1440 | 480 | 1440 | 480 |
| m05 | Fa3 | 65 | 90 | 1920 | 480 | 1920 | 720 |
| m06 | Mi3 | 64 | 76 | 2400 | 480 | 2640 | 240 |
| m07 | Re3 | 62 | 84 | 2880 | 480 | 2880 | 480 |
| m08 | Do3 | 60 | 80 | 3360 | 480 | 3360 | 480 |

Durante la preparazione del piano, le due colonne di tempi sono state inviate come documenti v1 a `music_analyze_harmony` sull'EXE Native AOT della 1.3. Per ciascuna revisione il rapporto ha restituito gli otto ID alle altezze e agli attacchi indicati e una durata di 4000 ms.

**Primo incremento verificato il 1° dicembre 2026.** Il generatore legge la revisione 1 e sposta di +240 tick il confine interno alle coppie ordinate `(m01, m02)` e `(m05, m06)`. Gli otto casi xUnit eseguiti a Cubase chiuso confrontano la revisione generata con un atteso indipendente, verificano il rapporto delle modifiche e provano i rifiuti. [Motivo sorgente](../tests/CubaseMCP.UnitTests/Fixtures/Music/two-bar-motif-r1.json) · [Richiesta](../tests/CubaseMCP.UnitTests/Fixtures/Music/two-bar-motif-variation.json) · [Revisione attesa](../tests/CubaseMCP.UnitTests/Fixtures/Music/two-bar-motif-r2.json) · [Test xUnit](../tests/CubaseMCP.UnitTests/RhythmVariationTests.cs)

| Verifica | Criterio di accettazione |
| --- | --- |
| Differenze per ID | I soli attacchi spostati sono `m02` e `m06` (+240). Le durate di `m01` e `m05` aumentano di 240, quelle di `m02` e `m06` diminuiscono di 240. Il rapporto contiene quattro eventi modificati e sei valori temporali cambiati. |
| Identità e fraseggio | Le otto note conservano ID, parte, ordine melodico, altezza, canale e velocity. Le due battute iniziano ai tick 0 e 1920. In entrambe le versioni ogni rilascio coincide con l'attacco successivo e l'ultima nota termina a 3840. La parte dura 4000 ms. |
| Revisione e ripetibilità | Rileggere entrambe le revisioni con il lettore v1 e confrontare gli eventi per ID. Due elaborazioni indipendenti della stessa r1 con gli stessi parametri producono la stessa r2 e lo stesso elenco di modifiche. La r1 conserva tutti i suoi valori iniziali. |
| Rifiuto di una richiesta invalida | Con uno spostamento di +480 la seconda nota avrebbe durata zero. Provare anche un ID assente nella seconda coppia dopo una prima coppia valida. In entrambi i casi la diagnostica deve identificare la coppia e la causa, e nessuna revisione parziale deve essere restituita. |

### Ripetere il collaudo offline

Dalla radice del repository, il primo comando esegue i casi xUnit dedicati. Il comando locale `--vary-rhythm` restituisce su STDERR un oggetto JSON con la revisione generata in `document` e i valori prima e dopo in `changes`. Entrambi operano sui documenti in memoria, senza aprire porte MIDI.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.RhythmVariationTests
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o artifacts/1.4/motivo/native
& './artifacts/1.4/motivo/native/CubaseMCP.exe' --vary-rhythm "$corpus/two-bar-motif-r1.json" "$corpus/two-bar-motif-variation.json"
```

## Secondo incremento · Proposta e risposta

Il documento musicale v1 identifica le note all'interno di una revisione. Per collegare due occorrenze alla stessa nota sorgente, il risultato dell'assemblaggio contiene un documento v1 in `document` e una tabella `origins`. Ogni riga collega un ID della frase a documento, revisione e ID dell'evento di origine. Il lettore v1 e la proiezione MIDI esistenti possono quindi utilizzare direttamente la partitura.

Il comando locale `--assemble-phrase <motivo.json> <variante.json>` accosta due revisioni dello stesso motivo ritmico, con una parte e mappe costanti. La prima parte si chiama `proposal`, la seconda `response`. Gli attacchi rimangono relativi a ciascuna parte. Gli ID della frase, per esempio `proposal.m02` e `response.m02`, rimangono stabili quando si modifica il ritmo della risposta.

| Parte | Battute | Intervallo assoluto in tick | Eventi di origine |
| --- | --- | --- | --- |
| `proposal` | 1–2 | [0, 3840) | `two-bar-motif` r1, da `m01` a `m08` |
| `response` | 3–4 | [3840, 7680) | `two-bar-motif` r2, da `m01` a `m08` |

**Collaudo del 1° dicembre 2026 a Cubase chiuso.** xUnit ha generato la variante dal motivo, assemblato la frase e riletto il risultato serializzato. Per tutti i 16 ID ha confrontato origine, parte, attacco assoluto, durata, canale, altezza e velocity con le due partiture attese. La frase dura 8000 ms. In una seconda revisione della frase, anticipare di 120 tick `response.m02` sposta l'attacco da 4560 a 4440. Cambiano le durate di `response.m01` e `response.m02`. Le otto note della proposta coincidono campo per campo con la prima revisione. La stessa prova è riuscita sull'EXE Native AOT Windows x64. [Test di accettazione](../tests/CubaseMCP.UnitTests/PhraseAssemblyTests.cs)

Per ripetere l'assemblaggio, eseguire dalla radice del repository. Il comando scrive su STDERR il documento con la tabella delle origini.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.PhraseAssemblyTests
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o artifacts/1.4/frase/native
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
& './artifacts/1.4/frase/native/CubaseMCP.exe' --assemble-phrase "$corpus/two-bar-motif-r1.json" "$corpus/two-bar-motif-r2.json"
```

## Incrementi successivi

| Incremento | Consegna prevista | Prova per procedere |
| --- | --- | --- |
| 3 · Comporre da un brief con vincoli | Usare una breve richiesta musicale per produrre una melodia esplicita, uno sviluppo del motivo e un profilo espressivo. Dichiarare registro, forma, accenti e regola o seed di ogni scelta riproducibile. | Su un secondo esempio originale, indicare in quali battute torna il motivo e quali eventi ne cambiano ritmo, altezza o dinamica. Confrontare i risultati con i vincoli del brief. Eseguire anche un caso con registro e altezze richieste incompatibili. |
| 4 · Consegnare la composizione al client | Esporre la proposta simbolica e il confronto tra revisioni via MCP. Proiettare il documento in eventi MIDI ordinati in memoria con voce, canale, altezza, velocity, attacco e durata. | Dall'EXE Native AOT estratto e da un client Codex, richiedere motivo e variante a Cubase chiuso. Ricostruire gli eventi attesi e confrontare separatamente il catalogo con le 72 definizioni della 1.3, su entrambe le revisioni MCP. |

## Verifica della milestone

Riutilizzare il lettore v1, la proiezione delle note e il motore teorico già collaudati. Il primo incremento può esprimere tutti gli eventi della tabella con lo schema esistente. Per un eventuale ampliamento del documento, per esempio per conservare i legami fra occorrenze, descrivere il dato mancante e provare la rilettura del corpus v1. [Documento e proiezione](../src/CubaseMCP/Music/MusicalDocument.cs) · [Compilatore MIDI esistente](../src/CubaseMCP/Midi/Composition.cs)

A conclusione della 1.4, consegnare gli esempi originali con input, regole, risultati attesi e comandi di ripetizione. Registrare nella matrice i riscontri della build Release con XML, dei test xUnit, dell'EXE Native AOT e del client Codex. Per un successivo confronto con un'esecuzione in Artist, documentare la copia associata, il routing e le note rilette. Un'eventuale registrazione richiede la conferma esplicita del musicista. [Prove di riferimento della 1.3](VERIFICA_1.3_MCP.md)
