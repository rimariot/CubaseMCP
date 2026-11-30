# Milestone 1.3 · Documento musicale e confronto offline

Il 30 novembre 2026 il confronto delle due revisioni di `artist-phrase-17` ha ritrovato le due parti tra le misure 17 e 23 e tutte le 40 note. L'unico campo musicale cambiato è la velocity di `bass-01`, il primo Do2 del basso, da 104 a 96. Il corpus include le letture storiche di Cubase Artist 16.0.5. La prova della 1.3 si esegue offline. [Prima della modifica](../tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-r1.json) · [Frase rivista](../tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-r2.json) · [Due catture MIDI](../tests/CubaseMCP.UnitTests/Fixtures/Music/artist-playback.json)

## Contratto della versione 1

`schemaVersion` identifica il formato. La coppia `documentId`, `revision` identifica una revisione immutabile. Le revisioni conservano gli ID delle voci, delle parti e delle note corrispondenti. Sono identificatori locali al documento, sensibili a maiuscole e minuscole. `source` registra la provenienza della revisione. [Schema JSON](schema/musical-document-v1.schema.json) · [Lettore e scrittore C#](../src/CubaseMCP/Music/MusicalDocument.cs)

| Dato | Convenzione |
| --- | --- |
| Posizione | 480 tick per quarto. Il tick assoluto 0 corrisponde a `1.1.1.0` in Artist. |
| Mappe | Tempo in BPM e metrica dal tick 0. I cambi hanno tick assoluti strettamente crescenti. La tonalità dichiara tonica e modo. Una mappa vuota lascia la tonalità aperta. |
| Voce e parte | Ogni parte indica la propria voce. Il ruolo e il canale MIDI da 1 a 16 sono espliciti. I bordi della parte sono l'intervallo assoluto semiaperto `[startTick, endTick)`. |
| Nota | L'attacco assoluto è `part.startTick + note.offsetTick`. La durata è positiva e il rilascio può coincidere con la fine della parte. Altezza MIDI 0–127, velocity di attacco 1–127. Con la convenzione di Artist MIDI 60 è Do3 e MIDI 48 è Do2. |

Il lettore e lo scrittore verificano anche l'unicità degli ID per tipo, i riferimenti tra eventi, parti e voci e il contenimento delle note nella parte. La proiezione verso `ScoreNote` risolve il canale e l'attacco assoluto conservando l'ID dell'evento.

## Come si ricostruiscono le revisioni

1. **Spartito.** Il compilatore produce la griglia nominale dalle quattro misure in Do maggiore, 4/4 a 120 BPM. I pattern assegnano gli accordi al canale 1 e il basso al canale 2. Tonalità e ruoli provengono dallo spartito. [Partitura 0.6](VERIFICA_0.6.md#partitura)
2. **Tick dell'editor e bordi.** Per la revisione 1 sono state trascritte le righe `Editor-accordi.jpeg` e `Editor-basso.jpeg` della 1.1. Alla copia delle due parti dalla misura 5 alla 17 corrisponde una traslazione di dodici misure, che conserva attacchi locali e durate. Per la revisione 2 sono state controllate le righe `elenco-accordi.png` ed `elenco-basso.png` della copia riaperta. La riga info di ciascuna parte fornisce i bordi. Gli ID sono assegnati nel corpus. [Lettura originale](VERIFICA_1.1_CHIUSURA.md) · [Copia e modifica](VERIFICA_1.2_REVISIONE.md#realizzazione-in-artist) · [Riapertura](VERIFICA_1.2_CHIUSURA.md#confronto-dopo-la-riapertura)
3. **Ritorno MIDI indipendente.** Il corpus conserva le 40 coppie osservate in `1.2/revisione/prima.log` e le 40 di `1.2/chiusura/riaperta.log`. Canale e altezza identificano il gruppo di note, l'ordine di attacco distingue le ripetizioni. Il confronto richiede velocity esatta e usa la tolleranza storica di 60 ms per attacco e durata, con origine dei tempi a misura 18. Entrambe le catture sono complete, con zero messaggi spaiati. I campioni e i parametri inclusi sono stati confrontati con i log originali. [Confronto 1.2](VERIFICA_1.2_REVISIONE.md#risultati-delle-catture)

| Verifica | Risultato |
| --- | --- |
| Bordi in entrambe le revisioni | Accordi e basso occupano `[17.1.1.0, 23.1.1.0)`, ossia `[30720, 42240)`. Sono sei misure. Le note suonano nelle misure 18–21. |
| Confronto esatto per ID | 24 note di accordi e 16 di basso. Su `bass-01` restano canale 2, MIDI 48, attacco `18.1.1.2` (tick locale 1922) e durata 239 tick. Le altre 39 note coincidono in ogni campo. |
| Editor rispetto alla griglia dello spartito | Al massimo 2 tick di scarto su attacchi e durate. Entrambe le revisioni conservano i tick letti nell'editor. |
| Ritorno MIDI rispetto ai tick dell'editor | 40/40 in ciascuna revisione. Scarti massimi di attacco e durata rispettivamente 2,10 e 4,08 ms prima della modifica, 2,19 e 4,00 ms dopo la riapertura. |

## Ripetere le verifiche

Dalla radice del repository, il primo comando esegue i casi xUnit del documento con il corpus incorporato. Gli altri due pubblicano ed eseguono il validatore locale sulla frase rivista.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --filter-class CubaseMCP.UnitTests.MusicalDocumentTests
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o artifacts/1.3/documento/native
& ./artifacts/1.3/documento/native/CubaseMCP.exe --validate-document tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-r2.json
```

- **Build e xUnit.** Build Release con XML generato, zero avvisi ed errori. Superati tutti i 132 casi, inclusi i 109 della baseline. I 23 casi del documento sono passati anche da una directory di lavoro separata con il solo corpus incorporato. Coprono round-trip, riferimenti assenti, ID duplicati, durate e mappe invalide, fine esclusiva e traslazione della parte. [Test offline](../tests/CubaseMCP.UnitTests/MusicalDocumentTests.cs)
- **Eseguibile Native AOT.** Entrambe le revisioni conformi allo schema JSON sono state lette dall'EXE win-x64. Per ognuna il validatore ha riportato 2 parti, 40 note e codice 0. Una copia con `schemaVersion` 9 ha restituito codice 1 e ha indicato il campo. STDOUT vuoto nei tre casi. SHA-256 della candidata `DE9B76C6253C3A5FE3D8F0AEDDD4A949A6D886AE4158A7F877E68FBE20D5FA36`.
- **Compatibilità.** Il confronto STDIO sulle revisioni MCP `2025-11-25` e `2026-07-28` conferma campi e ordine delle 70 definizioni 1.2 e delle 66 stabili. Verificati il tag `v1.0.0` al commit `b382634`, i digest dello ZIP e dell'EXE 1.0.0 e quello del CPR sorgente della 1.2. I rapporti di questa esecuzione sono in `artifacts/1.3/documento/`. I collaudi del client Codex e di Artist di riferimento sono quelli della 1.2. [Baseline stabile](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali) · [Digest della copia riaperta](VERIFICA_1.2_CHIUSURA.md#salvataggio-identità-e-prove-ripetibili)
