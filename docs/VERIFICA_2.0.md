# CubaseMCP 2.0.0 · Collaudo della candidata del 6 dicembre 2026

Il pacchetto locale identifica il server come 2.0.0 Windows x64 Native AOT. La release distribuita resta la v1.0.0. Il caso musicale di riferimento è *Neon Dreams*, 112 battute in La minore a 110 BPM. La r6 è il riferimento tecnico più recente. All’ascolto delle otto battute del tema B il musicista ha indicato «Nessuna preferenza» tra r5 e r6 e ha chiesto la sola misura del mix, senza obiettivo di loudness o interventi sul livello.

## Consegna e compatibilità

| Prova sulla candidata | Risultato |
| --- | --- |
| Build Release e xUnit | Zero avvisi ed errori, documentazione XML generata. 422 test superati, zero ignorati. Rapporto locale `artifacts/2.0.0/suite.trx`. |
| Pacchetto | Verificati il checksum esterno, le quattro voci dello ZIP e le tre impronte interne. Il verificatore ha rifiutato, prima dell’estrazione, uno ZIP con checksum errato, una guida alterata con checksum esterno ricalcolato e una voce inattesa. |
| Regressioni su STDIO | Su `2025-11-25` e `2026-07-28` coincidono contenuto e ordine delle prime 66 definizioni con la distribuzione 1.0.0 e delle prime 83 con la 1.9. La posizione 84 è `production_revise_theme_b`. |
| Protocollo, Codex e stabilità | 228 controlli superati sull’EXE estratto. 12 avvii, 8.192 letture di `server_info` con p95 di 0,131 ms e 8.192 risposte con richieste concorrenti. Questa serie misura il server senza richiedere un bridge attivo. |
| Revisione musicale sull’EXE estratto | 37 controlli su entrambi i protocolli e da Codex, che ha negoziato `2026-07-28`. Nel confronto r3/r4 il client verifica 48 modifiche e 1.414 eventi protetti. |

| Oggetto locale | Byte | SHA-256 |
| --- | ---: | --- |
| `CubaseMCP-2.0.0-win-x64.zip` | 2.984.990 | `D58BE85ECBA9062A58E47BEEC2915D740DF042336EA92240CF8099B7247B2EE2` |
| `CubaseMCP.exe` estratto | 7.474.176 | `8C11844CD132B8999A733A8C0CC7F3AA1CB6795D6D72A9979C21DDB0C65D9DE4` |

Le impronte identificano questa compilazione. Ogni nuova pubblicazione genera il proprio manifesto. Il pacchetto contiene un solo eseguibile, `LEGGIMI.md`, `LICENSE` e `SHA256SUMS.txt`. [Guida inclusa](GUIDA_2.0.md)

## Prestazioni della partitura completa

Un processo Native AOT persistente ha ricevuto 32 richieste MCP `production_preview` in modalità Assistant. Per ogni risposta il runner ha controllato le 1.462 note e il tick finale escluso 215.040. Il documento e il Blueprint occupano rispettivamente 163.085 e 3.493 byte JSON UTF-8 compatti. I tempi comprendono lo scambio sulla pipe e la lettura del JSON nel client.

| Campioni | Mediana | p95 | Massimo | CPU server | Memoria privata prima → dopo | Handle prima → dopo |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 32 | 25,860 ms | 34,603 ms | 37,181 ms | 500 ms | 3.854.336 → 33.624.064 byte | 168 → 169 |

Questa serie è offline. Per una misura durante l’ascolto, il runner accetta `--playing <contesto>` e richiede che Artist segnali playback attivo sullo stesso contesto ai due estremi, registrazione spenta e cursore avanzato. [Runner di misura](../tests/CubaseMCP.Tests/Stability.cs)

## Verifiche musicali e perimetro di rilascio

| Area | Riscontro e condizioni |
| --- | --- |
| Teoria e creatività | Corpus di armonia e conduzione delle voci, armonizzazioni alternative di *Curva in Re*, forma di *Neon Dreams* a 8, 32 e 112 battute. Il confronto r5/r6 dispone di due ascolti da Stereo Out. [Analisi delle voci](VERIFICA_1.3_VOCI.md) · [Alternative e rubrica](PIANO_1.8.md) · [Forma](PIANO_1.9.md) |
| Integrazione e produzione | In Artist la presa completa r4 ha restituito 1.462 note su quattro canali dopo la correzione di una durata. L’identificazione della copia, il routing nell’Inspector, i preset e il montaggio sulle tracce strumento hanno richiesto interventi assistiti. La verifica del percorso autonomo completo resta aperta. [Presa, timbri e riscontri](PIANO_2.0.md) |
| Revisione selettiva | Basso r5 scritto nel registro scelto, trasposizione della parte a zero. La r6 modifica la frase di pad e lead alle battute 25–32. Riletti 48 eventi su 48 della nuova presa, verificate tutte le 366 note protette del basso nella partitura. [Timing e confronto](PIANO_2.0.md#settimo-incremento--otto-battute-del-tema-b) |
| Recupero | Cambio di progetto e riconciliazione verificati in Artist, arresto e interruzione STDIO sul bus di prova, conflitto/disconnessione/cancellazione e ripresa senza duplicati verificati per il Blueprint offline. I verbali distinguono le prove in DAW da quelle simulate. [Recupero in Artist](VERIFICA_1.1_RECUPERO.md) · [Interruzioni](VERIFICA_1.0.md) · [Checkpoint](PIANO_1.7.md) |
| Audio | I due estratti r5/r6 coprono 17,455 s ciascuno. I picchi misurati sui WAV sono picchi di campione in dBFS. La misura integrata in LUFS e il massimo in dBTP sull’intero brano sono ancora aperti. Il 6 dicembre la riapertura di r6 ha segnalato le porte MIDI di servizio Notes 1, 3, 4 e Playback come non mappate. [Finestra e dati degli estratti](PIANO_2.0.md#presa-e-ascolto-da-stereo-out) |

Durante il dialogo «Porte mancanti», `midi_list_devices` ha enumerato tutte e quattro le porte segnalate sia in ingresso sia in uscita in Windows. `cubase_status` ha restituito `timeout` e nessun progetto attivo verificato. Il dialogo riguarda il mapping delle porte MIDI nel CPR. La decisione di chiusura deve tener conto del percorso assistito, della misura richiesta sul programma completo e delle prove di sicurezza effettivamente svolte in Artist. [Criteri di accettazione](VISION_2.0.md#12-criteri-di-accettazione-e-qualità-della-20)

## Ripetere le prove

Dalla radice del repository, con la toolchain Windows x64 descritta nel README, usare una directory di estrazione nuova. Per i confronti storici servono i binari di riferimento indicati nei rispettivi verbali.

```powershell
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build --no-progress
.\eng\Publish-Release.ps1 -NoRestore
$lab = 'artifacts/2.0.0'
$exe = .\eng\Test-Release.ps1 -Archive "$lab/CubaseMCP-2.0.0-win-x64.zip" -Destination "$lab/nuova-estrazione"
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
& $runner $exe --expect-aot --codex --stability
& $runner $exe --score-performance
& $runner $exe --production-revision-offline "$lab/revisione" --codex
& $runner $exe --compare-catalog 'artifacts/1.0.0/estratto/CubaseMCP.exe'
& $runner $exe --compare-catalog-1.9 'artifacts/1.9/collaudo/estratto/CubaseMCP.exe'
```
