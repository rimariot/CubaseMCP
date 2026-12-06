# CubaseMCP 2.0.0 · Verbale di rilascio del 6 dicembre 2026

Il pacchetto distribuito su `main` identifica il server come 2.0.0 Windows x64 Native AOT. Il caso musicale di riferimento è *Neon Dreams*, 112 battute in La minore a 110 BPM. La r6 è il riferimento tecnico più recente. All’ascolto delle otto battute del tema B il musicista ha indicato «Nessuna preferenza» tra r5 e r6 e ha chiesto la sola misura del mix. [Decisione di chiusura](DECISIONS.md#chiusura-della-200-nel-perimetro-assistito)

## Consegna e compatibilità

| Prova | Risultato |
| --- | --- |
| Build Release e xUnit | Zero avvisi ed errori, documentazione XML generata. 422 test superati, zero ignorati. Rapporto locale `artifacts/2.0.0/suite-finale.trx`. |
| Pacchetto | Verificati il checksum esterno, le quattro voci dello ZIP e le tre impronte interne. Il verificatore ha rifiutato, prima dell’estrazione, uno ZIP con checksum errato, una guida alterata con checksum esterno ricalcolato e una voce inattesa. |
| Regressioni su STDIO | Su `2025-11-25` e `2026-07-28` coincidono contenuto e ordine delle prime 66 definizioni con la distribuzione 1.0.0 e delle prime 83 con la 1.9. La posizione 84 è `production_revise_theme_b`. |
| Protocollo, Codex e stabilità | 228 controlli superati sull’EXE estratto dallo ZIP distribuito. 12 avvii, 8.192 letture di `server_info` con p95 di 0,316 ms e 8.192 risposte con richieste concorrenti. Questa serie misura il server senza richiedere un bridge attivo. |
| Revisione musicale sull’EXE estratto | 37 controlli su entrambi i protocolli e da Codex, che ha negoziato `2026-07-28`. Nel confronto r3/r4 il client verifica 48 modifiche e 1.414 eventi protetti. |

| Oggetto distribuito | Byte | SHA-256 |
| --- | ---: | --- |
| `CubaseMCP-2.0.0-win-x64.zip` | 2.984.988 | `0155DF811BAF3019134AB231C82815668D39C3551D77171063CDE659F4D077EB` |
| `CubaseMCP.exe` estratto | 7.474.176 | `50113888F5191863B39EC20C99908BDC3CF08F0956A9E8A83F723200090CF78B` |

Le impronte identificano questa compilazione. Ogni nuova pubblicazione genera il proprio manifesto. Il pacchetto contiene un solo eseguibile, `LEGGIMI.md`, `LICENSE` e `SHA256SUMS.txt`. [Guida inclusa](GUIDA_2.0.md)

## Prestazioni della partitura completa

Sulla candidata del commit `d064921`, un processo Native AOT persistente ha ricevuto 32 richieste MCP `production_preview` in modalità Assistant per ciascuna serie. Per ogni risposta il runner ha controllato le 1.462 note e il tick finale escluso 215.040. Il documento e il Blueprint occupano rispettivamente 163.085 e 3.493 byte JSON UTF-8 compatti. I tempi comprendono lo scambio sulla pipe e la lettura del JSON nel client.

| Condizione | Campioni | Mediana | p95 | Massimo | CPU server | Memoria privata prima → dopo | Handle prima → dopo |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Offline | 32 | 25,860 ms | 34,603 ms | 37,181 ms | 500 ms | 3.854.336 → 33.624.064 byte | 168 → 169 |
| Durante il playback di r6 | 32 | 39,819 ms | 55,094 ms | 70,080 ms | 921,875 ms | 3.874.816 → 33.325.056 byte | 168 → 169 |

Prima e dopo la seconda serie la finestra Progetto mostrava Play attivo, Record spento, 110 BPM e cursore rispettivamente a `27.2.2.7` e `46.3.3.61`. L’osservazione è visiva. Il controllo automatico tramite `--playing <contesto>` richiede un bridge raggiungibile. In questa riapertura il bridge ha restituito timeout. [Runner di misura](../tests/CubaseMCP.Tests/Stability.cs)

## Verifiche musicali e perimetro di rilascio

| Area | Riscontro e condizioni |
| --- | --- |
| Teoria e creatività | Corpus di armonia e conduzione delle voci, armonizzazioni alternative di *Curva in Re*, forma di *Neon Dreams* a 8, 32 e 112 battute. Il confronto r5/r6 dispone di due ascolti da Stereo Out. [Analisi delle voci](VERIFICA_1.3_VOCI.md) · [Alternative e rubrica](PIANO_1.8.md) · [Forma](PIANO_1.9.md) |
| Integrazione e produzione | In Artist la presa completa r4 ha restituito 1.462 note su quattro canali dopo la correzione di una durata. L’identificazione della copia, il routing nell’Inspector, i preset e il montaggio sulle tracce strumento hanno richiesto interventi assistiti. La verifica del percorso autonomo completo resta aperta. [Presa, timbri e riscontri](PIANO_2.0.md) |
| Revisione selettiva | Basso r5 scritto nel registro scelto, trasposizione della parte a zero. La r6 modifica la frase di pad e lead alle battute 25–32. Riletti 48 eventi su 48 della nuova presa, verificate tutte le 366 note protette del basso nella partitura. [Timing e confronto](PIANO_2.0.md#settimo-incremento--otto-battute-del-tema-b) |
| Recupero | Cambio di progetto e riconciliazione verificati in Artist, arresto e interruzione STDIO sul bus di prova, conflitto/disconnessione/cancellazione e ripresa senza duplicati verificati per il Blueprint offline. I verbali distinguono le prove in DAW da quelle simulate. [Recupero in Artist](VERIFICA_1.1_RECUPERO.md) · [Interruzioni](VERIFICA_1.0.md) · [Checkpoint](PIANO_1.7.md) |
| Audio | I due estratti r5/r6 coprono 17,455 s ciascuno. Il WAV dell’intera r6 comprende tutte le sezioni e la coda su Stereo Out. [Estratti A/B](PIANO_2.0.md#presa-e-ascolto-da-stereo-out) · [Misura sul programma completo](#misura-di-stereo-out-sulla-r6) |

Durante il dialogo «Porte mancanti», WinMM ha enumerato in entrambe le direzioni le porte di servizio Notes 1, 3, 4 e Playback che Artist indicava come non mappate. L’operatore ha completato l’apertura. La finestra Progetto ha identificato la r6 e le quattro tracce strumento già montate. Il perimetro di consegna comprende l’esportazione assistita dalla DAW. [Criteri di accettazione](VISION_2.0.md#12-criteri-di-accettazione-e-qualità-della-20)

## Misura di Stereo Out sulla r6

La finestra di Artist indicava «Neon Dreams r6 - Tema B», tempo 110 BPM e locatori da `2.1.1.0` a `116.1.1.0` escluso. Il dialogo di mixdown identificava **Stereo Out**, WAV stereo interlacciato float 32 bit a 44,1 kHz. Le 112 battute musicali e le due battute di coda occupano **10.968.874 fotogrammi, 248,727 s**. La misura legge l’intero file appena esportato. [Procedura di esportazione in Artist](https://www.steinberg.help/r/cubase-artist/15.0/en/cubase_nuendo/topics/export_audio_mixdown/export_audio_mixdown_to_audio_files_mixing_down_t.html)

| Misura sul WAV | Risultato |
| --- | ---: |
| Loudness integrato stereo | −16,088 LUFS |
| Picco di campione sinistro / destro | −3,260 / −3,727 dBFS |
| True peak stimato sinistro / destro | −3,235 / −3,699 dBTP |

Il misuratore di laboratorio applica la pesatura K, blocchi di 400 ms con passo di 100 ms e gate assoluto e relativo. Stima il picco tra campioni con interpolazione sinc a 8× (352,8 kHz). Le verifiche a 44,1 e 48 kHz usano un tono stereo da 1 kHz, un segnale sotto soglia, una sezione a −20 dB relativi e una sinusoide sfasata con picco tra campioni. Il massimo del programma è inferiore a 0 dBTP. Il musicista ha richiesto la sola misura e non ha fissato un target. [Misuratore C# di laboratorio](../eng/Measure-StereoExport.cs) · [Ponderazione, gating e true peak, ITU-R BS.1770-5](https://www.itu.int/rec/R-REC-BS.1770-5-202311-I)

Il WAV locale è `artifacts/2.0.0/neon-dreams-r6-stereo-out.wav`, SHA-256 `5F44D0E443B4AD9731609B7B3AF82ED19F1363E6403CDE7D6C4014C3360DCBE0`. L’impronta del CPR r6 letto al collaudo è `D04753915C4D1D94DE797B372B4C7B811FD6AF4FD63BE8EC8CA3B397E267A986`. Il rapporto descrive il mix al momento dell’esportazione. Una regolazione successiva richiede un nuovo mixdown per aggiornare la misura.

Un secondo calcolo sullo stesso WAV, con interpolazione FFT a 16× su blocchi sovrapposti, ha stimato −3,233 dBTP a sinistra e −3,699 dBTP a destra.

## Ripetere le prove

Dalla radice del repository, con la toolchain Windows x64 descritta nel README, usare una directory di estrazione nuova. I comandi estraggono lo ZIP distribuito. Per ricrearne uno dai sorgenti eseguire `eng/Publish-Release.ps1`. I confronti storici richiedono i binari indicati nei rispettivi verbali. L’ultimo comando richiede il mixdown esportato da Artist.

```powershell
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build --no-progress
$lab = 'artifacts/2.0.0'
$exe = .\eng\Test-Release.ps1 -Archive 'dist/CubaseMCP-2.0.0-win-x64.zip' -Destination "$lab/nuova-estrazione"
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
& $runner $exe --expect-aot --codex --stability
& $runner $exe --score-performance
& $runner $exe --production-revision-offline "$lab/revisione" --codex
& $runner $exe --compare-catalog 'artifacts/1.0.0/estratto/CubaseMCP.exe'
& $runner $exe --compare-catalog-1.9 'artifacts/1.9/collaudo/estratto/CubaseMCP.exe'
dotnet run --file eng/Measure-StereoExport.cs -c Release -- --self-test
dotnet run --file eng/Measure-StereoExport.cs -c Release -- "$lab/neon-dreams-r6-stereo-out.wav"
```
