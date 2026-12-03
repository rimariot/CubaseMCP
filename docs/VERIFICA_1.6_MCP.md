# Collaudo MCP 1.6 · Rapporto audio stereo

Il 3 dicembre 2026 il client MCP di Codex ha misurato una sinusoide di 1 kHz con `audio_compare_samples` sull’EXE Native AOT Windows x64 estratto dallo ZIP. Dimezzando l’ampiezza, picco e RMS sono scesi di 6,0206 dB su entrambi i canali. Il processo di Artist era aperto. Il client ha invocato solo `server_info` e il nuovo strumento, che analizza in memoria i campioni inviati dal chiamante.

## Contratto del rapporto

Gli argomenti `before` (A) e `after` (B) contengono ciascuno la fonte dichiarata dal client (`source`), la frequenza in Hz (`sampleRateHz`), il primo frame (`startFrame`) e due array numerici allineati (`left`, `right`). Il fondo scala lineare vale 1. Per un ingresso periodico, `repeat` specifica quante volte concatenare il blocco stereo. Il valore predefinito è 1. Ogni finestra ammette fino a 192.000 frame dopo l’espansione, entro il limite di trasporto di 1 MiB per richiesta.

Il risultato contiene entrambe le misure e, per finestre compatibili, i delta per canale. `inputKind` identifica i campioni ricevuti in linea e `deltaDirection` vale `after_minus_before`. Gli estremi della finestra sono in frame, con fine esclusiva. Ogni metrica porta valore, unità e disponibilità. Il confronto usa la stessa implementazione del primo incremento. [Contratto MCP](../src/CubaseMCP/Protocol/AudioReportTool.cs) · [Misura e confronto](../src/CubaseMCP/Studio/StereoSampleMeasurement.cs)

## Prova dal client Codex

Il runner ha registrato l’EXE estratto in un profilo temporaneo di Codex. Dopo la discovery dei 77 strumenti, `server_info` ha restituito `NativeAOT` e protocollo `2026-07-28`. Attraverso `mcpServer/tool/call` il client ha inviato un periodo di 48 frame ripetuto 1.000 volte. Le due finestre coprono l’intervallo `[0, 48000)` a 48 kHz. Le ampiezze sinistra/destra erano 0,5/0,25 in A e 0,25/0,125 in B. [Collaudo del client](../tests/CubaseMCP.Tests/AudioReportCheck.cs)

| Canale | Picco A → B (dBFS) | RMS A → B (dBFS) | Δ picco (dB) | Δ RMS (dB) | Cresta A e B (dB) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Sinistro | −6,0206 → −12,0412 | −9,0309 → −15,0515 | −6,0206 | −6,0206 | 3,0103 |
| Destro | −12,0412 → −18,0618 | −15,0515 → −21,0721 | −6,0206 | −6,0206 | 3,0103 |

Entrambe le finestre hanno correlazione +1 e zero campioni a fondo scala. La tolleranza era 0,001 dB sui livelli e 0,000001 sulla correlazione. La seconda chiamata sugli stessi campioni ha restituito lo stesso rapporto. Loudness integrato e true peak hanno unità LUFS e dBTP, valore nullo e motivo `sample_peak_and_rms_only`.

Con B in silenzio, picco e RMS lineari valgono zero, i livelli logaritmici e la cresta riportano `silence` e la correlazione riporta `zero_variance`. Con B a 44,1 kHz il risultato MCP segnala errore e riporta `incompatible / sample_rate_mismatch` con le due misure assolute e senza delta.

## Catalogo rispetto alla 1.5

Il runner ha avviato separatamente l’EXE archiviato della 1.5 e la candidata estratta. Ha confrontato ciascuna delle 76 definizioni JSON complete per posizione, inclusi descrizione, schema e annotazioni, e verificato nome e posizione dell’aggiunta.

| Protocollo | Accesso a `tools/list` | Esito |
| --- | --- | --- |
| `2025-11-25` | Handshake e notifica `notifications/initialized` | 76 definizioni identiche nello stesso ordine. `audio_compare_samples` in posizione 77. |
| `2026-07-28` | Metadati di protocollo per richiesta | 76 definizioni identiche nello stesso ordine. Stessa aggiunta in posizione 77. |

## Evidenze e riproduzione

La build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati 282 test xUnit, inclusi i controlli del contratto con MIDI inaccessibile. Il collaudo audio ha superato 64 verifiche complessive tra STDIO e Codex. Per ciascuno dei tre casi archiviati, i file JSON ottenuti dai tre percorsi sono identici byte per byte. Sulla stessa candidata sono passate anche le 84 verifiche musicali e le 38 verifiche STDIO sugli arrangiamenti r3 e r4.

| Artefatto locale | SHA-256 |
| --- | --- |
| EXE estratto della 1.5 | `8B43DE7178E9E9CA3B22A9D8EF5163E32D812E4F76AB6D11626533351B7B29E9` |
| EXE estratto della candidata 1.6 | `8BD07A3D53F6CDE61F2BC812C0871169EFCAE0A47C140B2D68636993B370CC86` |
| ZIP della candidata con EXE e licenza MIT | `23BD4B66B09B0913D8037B055EA434410FE5B453F597F0611B2A01E7B4984F13` |
| Rapporto `codex/sinusoid.json` | `7F09734008C35BC21DD93911721CE90D4A4AB9F7FD5CE80D26BFC2060EA956A2` |

Le evidenze locali sono in `artifacts/1.6/collaudo`. Le cartelle `codex`, `2025-11-25` e `2026-07-28` contengono i rapporti della sinusoide, del silenzio e delle frequenze incompatibili. I log delle prove richieste sono `client-codex.log`, `catalogo.log` e `xunit.trx`. Per ripetere dalla radice del repository, scegliere una nuova cartella di uscita.

```powershell
$lab = 'artifacts/1.6/ripetizione-mcp'
$baseline = 'artifacts/1.5/collaudo/estratto/CubaseMCP.exe'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
Compress-Archive -LiteralPath "$lab/native/CubaseMCP.exe", 'LICENSE' -DestinationPath "$lab/candidata.zip"
Expand-Archive -LiteralPath "$lab/candidata.zip" -DestinationPath "$lab/estratto"
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
$exe = "$lab/estratto/CubaseMCP.exe"
& $runner $exe --audio-offline $lab --codex
& $runner $exe --compare-catalog-1.5 $baseline
```

Il confronto Ring05 usa le letture archiviate di SuperVision su Stereo Out, insert 15 post-fader, tramite `mastering_compare`. L’ascolto della ripresa di r4 riguarda invece la risposta del musicista dopo due confronti A/B in Artist e il ripristino del fader. [Misure Ring05](PIANO_1.6.md#secondo-incremento--confronto-delle-acquisizioni-ring05) · [Verbale dell’ascolto in Artist](VERIFICA_1.6_ASCOLTO.md)
