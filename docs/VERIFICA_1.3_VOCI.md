# Milestone 1.3 · Conduzione delle voci e contrappunto

Il 1° dicembre 2026 il confronto offline di **La minore → Fa/La** ha trovato due disposizioni nei registri richiesti. Il profilo contrappuntistico preferisce conservare La3 e Do4 e muovere Mi4 di un semitono a Fa4. Il basso è lo stesso evento `bass-a` nelle due disposizioni, con MIDI 69, canale 1, velocity 88 e intervallo assoluto `[0, 960)`. [Esempio della visione](VISION_2.0.md#61-regole-euristiche-e-ricerca) · [Documento con le tre linee](../tests/CubaseMCP.UnitTests/Fixtures/Music/voice-leading-am-f.json) · [Registri e profilo](../tests/CubaseMCP.UnitTests/Fixtures/Music/voice-leading-am-f-query.json)

| Arrivo dal La3–Do4–Mi4 iniziale | Moto del basso, della voce media e della voce alta | Note comuni nella stessa voce | Distanza totale | Estensione all'arrivo | Costo |
| --- | --- | ---: | ---: | ---: | ---: |
| La3–Do4–Fa4 | 0, 0, +1 semitoni | 2 | 1 | 8 semitoni | 3 |
| La3–Fa4–Do5 | 0, +5, +8 semitoni | 1 | 13 | 15 semitoni | 17 |

Il vantaggio di 14 punti si divide in 12 per la minore distanza e 2 per la voce in più che conserva l'altezza. Nella prima disposizione il Do4 è riarticolato da `mid-c1` a `mid-c2`, mentre il La3 è tenuto. Il rapporto distingue queste due situazioni tramite gli ID e i bordi degli eventi.

## Identità, misure e profili

Il confronto campiona due tick assoluti del documento, con l'attacco incluso e il rilascio escluso. Collega prima gli eventi tenuti per ID. Per ogni voce logica collega poi l'unico evento di partenza rimasto all'unico evento di arrivo se la linea residua è monofonica fra i due istanti. Quando il collegamento è ambiguo, `unresolved` elenca gli ID coinvolti e il calcolo dei moti si ferma. Ingressi, uscite e silenzi hanno esito `insufficientEvidence`. [Risoluzione delle identità](../src/CubaseMCP/Music/VoiceLeading.cs)

Per ciascuna linea il rapporto riporta gli eventi di partenza e arrivo, lo spostamento orientato e gli estremi in altezza. Per ogni coppia distingue moto contrario, obliquo, parallelo, simile e voci ferme. Un incrocio richiede l'inversione stretta dell'ordine fra le due altezze. Il moto parallelo conserva la classe dell'intervallo orientato, anche composto, con entrambe le linee in movimento nello stesso verso. La quinta parallela è identificata sul MIDI come intervallo di sette semitoni modulo dodici ai due estremi.

| Termine del costo | Profilo `contrapuntal` | Profilo `parallel-friendly` |
| --- | ---: | ---: |
| Semitono percorso | 1 | 1 |
| Voce che cambia altezza | 2 | 2 |
| Incrocio | 6 | 6 |
| Quinta parallela | 12 | 0 |

Il costo minore ha precedenza. `preference.advantageOverSecond` espone i contributi alla differenza di costo tra la seconda e la prima disposizione. Un contributo negativo indica un criterio favorevole alla seconda. A parità di costo il rapporto restituisce `equalCost`.

## Vincoli e controprove

- **Ricerca.** I registri MIDI sono inclusivi e valgono per entrambi gli istanti. Per le voci con registro esplicito il motore assegna all'arrivo le classi di altezza dell'accordo scritto, conservandone i raddoppi. Può cambiare ottava e distribuire le classi fra le voci. Tiene fissi gli eventi già in suono al primo istante, le voci prive di registro e l'intera linea del basso vincolato. Il basso deve essere la voce più grave ai due istanti, con unisoni ammessi. Ogni alternativa conserva ID, parte, voce, canale, velocity e tempi degli eventi. [Ricerca delle disposizioni](../src/CubaseMCP/Music/VoicingSearch.cs)
- **Registri incompatibili.** Con la voce media limitata a MIDI 72 e l'alta a 72–76, entrambe potrebbero suonare Do. Il Fa richiesto non trova alcuna voce disponibile. Il rapporto restituisce `incompatible`, classe 5 (Fa), un posto richiesto e zero eventi idonei. Per una linea bloccata che cambia altezza nel documento, il confronto conserva l'intera sequenza scritta, compresi gli eventi esterni ai due istanti.
- **Profili a confronto.** Su Do–Sol → Re–La entrambi rilevano una quinta parallela. La penalità è 12 nel profilo contrappuntistico e 0 nel profilo che la ammette. In un caso a due voci con registri MIDI 57–62 e 62–69, il primo profilo preferisce La2–Re3 a costo 12, il secondo Re3–La3 a costo 8. Su Do–Mi → Do–Fa entrambi rilevano moto obliquo. I test coprono anche moto contrario, incontro all'unisono e incrocio effettivo. [Casi eseguibili](../tests/CubaseMCP.UnitTests/VoiceLeadingTests.cs)
- **Frase di Artist.** Ai tick 32642 e 34561 della revisione 2, la voce logica `chords` contiene rispettivamente `chord-01…03` e `chord-07…09`. Le linee interne della triade hanno più accoppiamenti possibili. L'eseguibile restituisce `ambiguous` ed espone i sei ID, senza attribuire incroci o quinte a un accoppiamento arbitrario. [Frase riaperta](../tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-r2.json)

Con `registers` omesso o vuoto si valuta la disposizione scritta. Con i registri specificati il rapporto restituisce fino alle due migliori alternative. Il limite di ricerca predefinito è 100.000 scelte, modificabile con `choiceLimit`. Una ricerca interrotta ha esito `searchIncomplete` e conserva le disposizioni ammissibili già trovate. Solo a graduatoria completa il motore esprime la preferenza. Sull'esempio principale bastano sei scelte. Tre ulteriori casi confrontano la graduatoria con un'enumerazione indipendente, includendo incroci e raddoppi.

## Ripetere la verifica

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.VoiceLeadingTests
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o artifacts/1.3/voci/native
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
& ./artifacts/1.3/voci/native/CubaseMCP.exe --voice-leading "$corpus/voice-leading-am-f.json" "$corpus/voice-leading-am-f-query.json"
```

Il comando locale scrive il rapporto JSON su STDERR. Gli esiti musicali, compreso un vincolo incompatibile, restituiscono codice 0. Una richiesta invalida restituisce codice 1. La build Release ha generato la documentazione XML con zero avvisi ed errori. Superati i 188 test di baseline e, dopo l'incremento, tutti i **211 test**. I 23 casi di conduzione delle voci sono passati anche da una directory separata con il corpus incorporato.

La candidata Native AOT win-x64 ha SHA-256 `D6B67F03A443DBB0D46FA21AFB0F19632EBBBFE6911DD8FF4E042CD91551CED2`. Verificati sull'EXE la preferenza, il basso, la ripetibilità, i due profili, il moto obliquo, l'ambiguità della frase, il vincolo incompatibile e la ricerca parziale. Il rapporto armonico dell'incremento precedente coincide byte per byte. STDOUT vuoto nelle prove locali. I rapporti sono in `artifacts/1.3/voci/`. Il confronto STDIO sulle due revisioni MCP ha confermato campi e ordine delle 66 definizioni stabili e delle 70 definizioni 1.2. Controllati il tag `v1.0.0` al commit `b382634`, i digest di ZIP ed EXE stabili e il digest del CPR sorgente. Questo collaudo usa il corpus offline. [Baseline stabile](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali) · [Ultime prove della frase su Artist](VERIFICA_1.2_CHIUSURA.md)
