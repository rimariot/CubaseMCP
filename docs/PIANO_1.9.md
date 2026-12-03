# 1.9 · Integrated Production Preview

La 1.9 parte dal commit di chiusura `9876023` della 1.8. La visione propone per *Neon Dreams* prima una frase di 8–16 battute, poi una forma di 32 e infine di 112. Per il primo incremento abbiamo scelto le battute 1–8 in modalità **Assistant**. Il musicista fornisce la partitura e il piano. L’assistente verifica la revisione, prepara gli eventi e indica quali riscontri richiedono Artist. [Caso Synthwave nella visione](VISION_2.0.md#101-produzione-synthwave) · [Chiusura della 1.8](DECISIONS.md#chiusura-della-milestone-18-nel-perimetro-offline)

## Primo incremento · Intro di Neon Dreams

La partitura r1 è in La minore naturale, 4/4 a 110 BPM. Il pad tiene per una battuta ciascuno gli accordi di La minore, Fa maggiore, Do maggiore e Sol maggiore. L’armonia si ripete nelle battute 5–8, dove il basso passa da due a quattro attacchi per battuta ed entra il lead. [Partitura con tempi, altezze e velocity](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-intro.json)

| Parte | Canale MIDI previsto | Finestra in battute | Note |
| --- | ---: | --- | ---: |
| Pad | 1 | 1–8 | 24 |
| Basso synth | 2 | 1–8 | 24 |
| Lead | 3 | 5–8 | 14 |

Il comando locale `--preview-production <documento.json> <blueprint.json>` accetta un Musical Document v1 e il relativo Production Blueprint. Il preflight verifica ID, revisione, SHA-256, parti e dipendenze. Per ogni fase `music_preview_midi` convalidata il rapporto include gli eventi delle sole parti richieste. Ogni evento conserva ID, parte, voce, canale logico, altezza, velocity, attacco e durata in tick. La durata prevista integra la mappa del tempo fra l’inizio della prima parte e la fine esclusa dell’ultima, comprese le pause. [Blueprint dell’intro](../tests/CubaseMCP.UnitTests/Fixtures/Music/neon-dreams-intro-blueprint.json)

| Risultato del rapporto | Riscontro sull’intro |
| --- | --- |
| `preview` | 62 eventi nella finestra da 0 a 15.360 tick, fine esclusa, a 480 tick per quarto. Durata prevista 17,455 s. La parte del lead inizia al tick 7.680 e la prima nota entra al tick 7.920. |
| `record` | `awaiting_authorization` nel preflight. Una presa in Artist richiede associazione della copia, verifica delle destinazioni e conferma della registrazione. |
| `verify` | `blocked_by_dependency` sulla fase `record`. Il confronto con il ritorno MIDI resta da eseguire in Artist. |
| `hostEvidence` | Routing e playback MIDI risultano `not_observed`, l’audio `not_measured`. |

## Ripetere la prova

Dalla radice del repository in PowerShell, questi comandi compilano e collaudano l’eseguibile Windows x64. Il comando di anteprima restituisce 0 quando produce il rapporto, anche se il piano contiene fasi in attesa. Se la partitura diverge dall’impronta del Blueprint restituisce 1 con `musical_document_mismatch`.

```powershell
$lab = 'artifacts/1.9/anteprima'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
& "$lab/native/CubaseMCP.exe" --preview-production "$corpus/neon-dreams-intro.json" "$corpus/neon-dreams-intro-blueprint.json" 2> "$lab/anteprima.json"
$report = Get-Content -Raw "$lab/anteprima.json" | ConvertFrom-Json
$report.previews[0].events | Group-Object voiceId, channel | Select-Object Name, Count
$report.preflight.stages | Select-Object id, preflightStatus, blockedBy
```

## Esiti del 3 dicembre 2026

La build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati **355 test xUnit**, compresi cinque casi per l’anteprima. Verificano le otto battute, gli accordi e i canali, la finestra del solo lead, il blocco di una seconda anteprima che dipende da una presa e il rifiuto di una nota modificata a parità di ID e revisione. [Test dell’anteprima](../tests/CubaseMCP.UnitTests/ProductionPreviewTests.cs)

Due processi Native AOT Windows x64 hanno prodotto rapporti identici byte per byte con STDOUT vuoto. L’EXE ha SHA-256 `570DD8A41C9BE0C621846665EBF9D74D04C7E2C3C84A5F35E0F8C32CD9CF4977`. Passando la partitura `phrase-r1.json` con il Blueprint di *Neon Dreams*, il comando è uscito con codice 1 e `musical_document_mismatch`. I rapporti, il rifiuto e il risultato xUnit sono in `artifacts/1.9/anteprima`.

Sul nuovo eseguibile sono passati i 24 controlli STDIO del workflow creativo della 1.8. Sui protocolli `2025-11-25` e `2026-07-28` il confronto con l’EXE estratto della release 1.0.0 ha verificato le 66 definizioni originarie complete e nello stesso ordine, su 82 strumenti totali.

La realizzazione in Artist, l’estensione della forma, le prove nelle modalità Co-Composer e Autonomous Composer e il collaudo di sessione lunga restano aperti per la 1.9. [Obiettivi della milestone](VISION_2.0.md#11-roadmap-incrementale-1120)
