# Milestone 1.4 · Composizione via MCP

Il responsabile del progetto ha approvato questo collaudo a Cubase chiuso il 1° dicembre 2026 come perimetro di chiusura della milestone. [Decisione di chiusura](DECISIONS.md#chiusura-della-milestone-14-a-cubase-chiuso)

I tre strumenti operano in memoria su documenti musicali v1. Accettano argomenti JSON in linea. Una richiesta riuscita restituisce lo stesso oggetto in `structuredContent` e nel JSON di `content[0].text`. Le richieste musicali invalide restituiscono `isError: true`, `reason: invalid_arguments` e il dettaglio in `message`. [Schema del documento v1](schema/musical-document-v1.schema.json)

| Strumento | Argomenti | Risultato |
| --- | --- | --- |
| `music_compose_phrase` | `motif` e `variation` | Genera la revisione ritmica e assembla proposta e risposta. Restituisce il motivo in `motif`, la nuova revisione in `variant`, la frase in `document` e le origini per ID in `origins`. |
| `music_compose_phrase` | `brief` | Restituisce la frase in `document`, il brief e le trasformazioni riferite alle note del tema in `occurrences`. |
| `music_compare_revisions` | `before` e `after`, stesso `documentId` e revisione crescente | In `events` le note sono correlate per ID ordinale. Per ogni modifica, `fields` contiene i valori prima e dopo. Aggiunte e rimozioni includono l'intera nota. `documentChanges` riporta le differenze di fonte, mappe, parti e voci. L'attacco confrontato è relativo alla parte. |
| `music_preview_midi` | `document` | Restituisce ID del documento, revisione, tick per quarto e `events`. Ogni nota riporta ID di evento, parte e voce, canale, altezza, velocity, attacco assoluto `tick` e `durationTicks`. L'ordine è per attacco, poi canale, altezza e ID ordinale. |

### Collaudo del 1° dicembre 2026 a Cubase chiuso

| Prova | Risultato osservato |
| --- | --- |
| Build Release e xUnit | Zero avvisi ed errori, documentazione XML generata, 239 test superati. Il catalogo MIDI di prova rifiuta l'accesso durante le invocazioni dei tre nuovi strumenti. Coperti eventi simultanei, parti con origine diversa da zero, aggiunte e rimozioni di note, riordino per ID e cambi di contesto. |
| Native AOT estratto, STDIO | 84 verifiche musicali superate sulle revisioni MCP `2025-11-25` e `2026-07-28`. In ciascun percorso il motivo r1 e la variante generata r2 coincidono con le due partiture attese. Il confronto individua due attacchi e quattro durate su quattro eventi. |
| Client Codex | 22 verifiche superate con un profilo temporaneo isolato. Codex ha scoperto i 75 strumenti e negoziato `2025-11-25` con l'EXE Native AOT. Dalle risposte MCP ha ricostruito le otto note di ciascuna revisione, le 16 della frase e le 16 origini. |
| Seconda frase | Su entrambi i protocolli e dal client Codex, verificati forma, altezze, tempi e velocity delle 16 note di *Curva in Re*. Con il limite a MIDI 69 viene segnalato il Si3 richiesto da `bar2.n4` (MIDI 71). |
| Catalogo 1.3 → 1.4, `2025-11-25` con handshake | 72 definizioni identiche campo per campo e nello stesso ordine. Le tre nuove definizioni occupano le posizioni 73–75. |
| Catalogo 1.3 → 1.4, `2026-07-28` con metadati per richiesta | Confronto indipendente degli stessi due eseguibili. Confermate le 72 definizioni e le tre aggiunte nello stesso ordine. |

Nell'anteprima della frase di proposta e risposta, `response.m02` ha attacco assoluto 4560, durata 240, altezza 64 e velocity 76 sulla voce `lead`, canale 1. La risposta inizia a 3840 e termina a 7680 tick. Gli esiti locali sono in `artifacts/1.4/collaudo` nei file `client-codex.log`, `catalogo.log`, `xunit.trx`, `frase.json`, `confronto.json`, `anteprima-midi.json` e `curva-in-re-midi.json`.

| Artefatto locale | SHA-256 |
| --- | --- |
| EXE estratto della 1.3 | `6DA735F28FA3E657158DFD399430E8D2101DBEC1777DA811DE0FC13D6A339293` |
| EXE estratto della candidata 1.4 | `6D9C5A226C910E6BF5D06B947DFC047031A39889F244C372C0A1783113CFB4B0` |
| ZIP di collaudo con EXE e licenza MIT | `B4CB896B341E44649B7A856D928361353683A287AB69CCF9D628C727055EAD20` |

### Usare il risultato di una chiamata nella successiva

Dalla radice del repository, con la candidata estratta nel percorso indicato, questo esempio PowerShell genera la frase, confronta le revisioni e legge le 16 note dell'anteprima tramite MCP `2026-07-28`.

```powershell
$exe = 'artifacts/1.4/collaudo/estratto/CubaseMCP.exe'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
function Invoke-MusicTool($name, $arguments) {
   $meta = @{ 'io.modelcontextprotocol/protocolVersion' = '2026-07-28'; 'io.modelcontextprotocol/clientCapabilities' = @{} }
   $rpc = @{ jsonrpc = '2.0'; id = 1; method = 'tools/call'; params = @{ _meta = $meta; name = $name; arguments = $arguments } }
   $reply = ($rpc | ConvertTo-Json -Depth 60 -Compress | & $exe) | ConvertFrom-Json
   if ($reply.error) { throw $reply.error.message }
   if ($reply.result.isError) { throw $reply.result.structuredContent.message }
   $reply.result.structuredContent
}
$phrase = Invoke-MusicTool 'music_compose_phrase' @{
   motif = Get-Content "$corpus/two-bar-motif-r1.json" -Raw | ConvertFrom-Json
   variation = Get-Content "$corpus/two-bar-motif-variation.json" -Raw | ConvertFrom-Json
}
$diff = Invoke-MusicTool 'music_compare_revisions' @{ before = $phrase.motif; after = $phrase.variant }
$preview = Invoke-MusicTool 'music_preview_midi' @{ document = $phrase.document }
$diff.events | ConvertTo-Json -Depth 8
$preview.events | Format-Table eventId, voiceId, channel, pitch, velocity, tick, durationTicks
```

Il caso da brief usa lo stesso comando con `brief` valorizzato dal file di *Curva in Re*. Il runner verifica i due percorsi anche dal client Codex, registrando la candidata in un profilo temporaneo. [Brief](../tests/CubaseMCP.UnitTests/Fixtures/Music/curva-in-re-brief.json) · [Confronti sulle note rilette dai client](../tests/CubaseMCP.Tests/CompositionOffline.cs)

### Ripetere il collaudo

Servono la toolchain Windows x64 del progetto, il client Codex e l'EXE 1.3 verificato. Eseguire i comandi a Cubase chiuso, con una cartella di uscita nuova. Il primo runner effettua gli scambi su STDIO sui due protocolli e poi sul client Codex. Il secondo confronta i cataloghi degli eseguibili.

```powershell
$lab = 'artifacts/1.4/ripetizione-mcp'
$baseline = 'artifacts/1.3/collaudo/estratto/CubaseMCP.exe'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
Compress-Archive -LiteralPath "$lab/native/CubaseMCP.exe", 'LICENSE' -DestinationPath "$lab/candidata.zip"
Expand-Archive -LiteralPath "$lab/candidata.zip" -DestinationPath "$lab/estratto"
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
& $runner "$lab/estratto/CubaseMCP.exe" --music-offline --codex
& $runner "$lab/estratto/CubaseMCP.exe" --compare-catalog-1.3 $baseline
```
