# Milestone 1.3 · Analisi musicale via MCP

Il 1° dicembre 2026 la candidata estratta dallo ZIP ha analizzato la revisione 2 di `artist-phrase-17` con Cubase Artist chiuso. La finestra `[32640, 40320)` corrisponde alle misure 18–21, dura 8000 ms a 120 BPM e contiene 40 eventi distinti. I 20 gruppi di attacco sostengono Do–Fa–Sol–Do in Do maggiore dichiarato. Le quattro fondamentali derivano dalle altezze MIDI. Gli indici di ogni cambio rimandano ai gruppi e agli ID originali delle note. [Frase rivista](../tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-r2.json) · [Evidenze per misura](VERIFICA_1.3_ARMONIA.md)

| Prova sulla candidata | Risultato |
| --- | --- |
| Prima e seconda richiesta sulla stessa revisione | I–IV–V–I alle misure 18–21, V → I sull'ultimo cambio. Ritrovati tutti i 24 ID di accordi e i 16 del basso. Rapporto identico alla ripetizione su ciascun protocollo. |
| Estratto Do–Mi senza tonalità dichiarata | `chord-01` e `chord-02` ammettono più letture. Per Do maggiore manca il Sol, per La minore manca il La. [Estratto del corpus](../tests/CubaseMCP.UnitTests/Fixtures/Music/phrase-dyad.json) |
| La minore → Fa/La | Profilo `contrapuntal`, basso `bass-a` tenuto. La3–Do4–Fa4 conserva due altezze, muove Mi4 di un semitono e costa 3. La3–Fa4–Do5 costa 17. Entrambe conservano il basso. [Dettaglio delle alternative](VERIFICA_1.3_VOCI.md) |
| Input invalido | Una versione del documento sconosciuta e un profilo inesistente producono una risposta di errore che identifica il problema. |
| Mappe simboliche provate separatamente | Con il cambio a misura 20, un quarto a 90 BPM dura 2000/3 ms. Un quarto a 120 seguito da uno a 90 dura 3500/3 ms. Sulla variante in 3/4 il terzo movimento di misura 20 precede il primo di misura 21 di 480 tick. Le letture MCP campionano le note ai tick 37442 e 37922, due tick dopo i rispettivi movimenti. |

Nel quarto incremento 1.2 i timestamp WinMM misuravano 664 ms tra i due Sol nella copia a tempo variabile e 500 ms nella copia a metrica variabile a 120 BPM. Questi sono campioni acquisiti in Artist il 30 novembre. I valori nella tabella derivano dalle mappe esplicite delle varianti del documento. [Acquisizioni di tempo e metrica](VERIFICA_1.2_ESTENSIONI.md)

## Ripetere l'analisi a Cubase chiuso

Dalla radice del repository, il seguente esempio PowerShell invia una richiesta completa all'EXE estratto e legge i quattro gradi dal risultato. La cartella `artifacts/1.3/collaudo` contiene la candidata locale e le evidenze.

```powershell
$exe = 'artifacts/1.3/collaudo/estratto/CubaseMCP.exe'
$corpus = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
$meta = @{
   'io.modelcontextprotocol/protocolVersion' = '2026-07-28'
   'io.modelcontextprotocol/clientCapabilities' = @{}
}
$request = @{
   jsonrpc = '2.0'
   id = 1
   method = 'tools/call'
   params = @{
      _meta = $meta
      name = 'music_analyze_harmony'
      arguments = @{
         document = Get-Content "$corpus/phrase-r2.json" -Raw -Encoding utf8 | ConvertFrom-Json
         startTick = 32640
         endTick = 40320
      }
   }
}
$reply = ($request | ConvertTo-Json -Depth 40 -Compress | & $exe) | ConvertFrom-Json
$reply.result.structuredContent.sections[0].readings[0].progression.roman

$request.params.name = 'music_compare_voicings'
$request.params.arguments = @{
   document = Get-Content "$corpus/voice-leading-am-f.json" -Raw -Encoding utf8 | ConvertFrom-Json
   query = Get-Content "$corpus/voice-leading-am-f-query.json" -Raw -Encoding utf8 | ConvertFrom-Json
}
$reply = ($request | ConvertTo-Json -Depth 40 -Compress | & $exe) | ConvertFrom-Json
$reply.result.structuredContent.alternatives | ForEach-Object { $_.cost.total }
```

Il runner incorpora il corpus. Dopo la build Release, il comando seguente avvia il server su STDIO ed esegue soltanto le prove musicali, su entrambe le revisioni MCP.

```powershell
$runner = 'tests/CubaseMCP.Tests/bin/Release/net10.0/win-x64/CubaseMCP.Tests.exe'
& $runner $exe --music-offline
```

Per ricostruire il laboratorio da un checkout Windows x64 con la toolchain Native AOT, scegliere una cartella di uscita nuova. Dalla radice del repository:

```powershell
$lab = 'artifacts/1.3/ripetizione'
dotnet build CubaseMCP.slnx -c Release -m:1
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-build
dotnet publish src/CubaseMCP/CubaseMCP.csproj -c Release -r win-x64 -o "$lab/native"
Compress-Archive -LiteralPath "$lab/native/CubaseMCP.exe", 'LICENSE' -DestinationPath "$lab/candidata.zip"
Expand-Archive -LiteralPath "$lab/candidata.zip" -DestinationPath "$lab/estratto"
& $runner "$lab/estratto/CubaseMCP.exe" --music-offline
```

## Compilazione e compatibilità

- **Build Release.** Soluzione compilata con zero avvisi ed errori e documentazione XML generata. Superati 213 test xUnit, inclusi i due test che rifiutano qualsiasi accesso al catalogo MIDI durante l'analisi.
- **Native AOT win-x64.** 46 verifiche musicali passate sull'EXE estratto. Sullo stesso binario, confronto campo per campo e in ordine delle prime 66 definizioni con la 1.0 e delle prime 70 con la 1.2, sia con handshake `2025-11-25` sia con metadati `2026-07-28`. I due nuovi strumenti portano il catalogo a 72.
- **Client Codex.** Regressione con Artist chiuso e profilo temporaneo isolato. Superate 110 verifiche STDIO e 78 della fase client. Codex ha scoperto i 72 nomi e ha ricevuto entrambi i rapporti con argomenti completi. Il primo tentativo nel sandbox si era fermato alla discovery. Il log completo è `artifacts/1.3/collaudo/client-codex.log`.
- **Integrità.** SHA-256 della candidata estratta `6DA735F28FA3E657158DFD399430E8D2101DBEC1777DA811DE0FC13D6A339293`, dello ZIP di prova `57CF1ECF0F8234B0D77E80C294D08FDDB51D0717270CEB0F1802FD8CF18533E8`. Verificati tag `v1.0.0` al commit `b382634` e digest di ZIP ed EXE stabili rispetto al [verbale 1.1](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali).

## Confronto in Cubase Artist 16.0.5

La finestra di apertura ha mostrato il percorso completo della copia `artifacts/1.3/collaudo/Progetto/Frase verificata.cpr` e ha permesso di confermare la nuova cartella di lavoro. La copia contiene anche `Audio/Ring05.wav`. Nel processo della candidata estratta, `project_discover` seguito da `project_associate` ha verificato l'attivazione del bridge 0.8.0 e stabilito una nuova sessione di sola osservazione. L'identificazione del percorso è assistita.

Il trasporto era fermo a 17.1.1.0, con locatori 17–23, ciclo spento, 120 BPM e tracce disarmate. Avviato Play dalla finestra del progetto, la cattura passiva ha raccolto dieci campioni di pre-roll e 40 note complete sulla porta di ritorno. Il primo Do2 del basso sul canale 2 ha velocity 96. La raccolta si è conclusa con le stesse assegnazioni di porte e gli stessi locatori. Dopo Stop il cursore è stato riportato a misura 17.

| Confronto | Riscontro |
| --- | --- |
| Cattura corrente e documento v1, revisione 2 | Una corrispondenza distinta per ognuno dei 40 ID, con stesso canale, altezza e velocity. Scarti massimi assoluti di 2,33 ms per l'attacco e 4,04 ms per la durata, entro i 60 ms del riferimento. Zero attacchi e rilasci spaiati. |
| Cattura corrente e cattura della copia riaperta nella 1.2 | 40/40 corrispondenze. Scarti massimi di 3,48 ms sull'attacco e 3,00 ms sulla durata. Lo spartito precedente alla revisione produce la differenza attesa sul solo primo Do2. |
| Riga info delle due parti | Selezionate singolarmente, MIDI 01 e MIDI 02 mostrano entrambe inizio 17.1.1.0, fine 23.1.1.0 e durata 6.0.0.0. |
| Editor elenco di MIDI 01 | 24 note sul canale 1. Le triadi nelle misure 18–21 sono Do3–Mi3–Sol3, Fa3–La3–Do4, Sol3–Si3–Re4, Do3–Mi3–Sol3. In ogni misura gli attacchi sul primo e terzo movimento hanno velocity 90 e 78. In Do maggiore corrispondono alla progressione restituita da MCP. |
| Regressione con bridge attivo | Sulla candidata estratta superate 125 verifiche STDIO e 80 nella fase client Codex. Il log è `artist-client-codex.log`. |

Il CPR sorgente della 1.2 e la copia di collaudo hanno SHA-256 `3D15288484410B7B08E560B840B02741E01AFE13C887FF84BAE713DF6A4190F2` prima e dopo la prova. Nel laboratorio sono conservati `artist-playback.log`, il confronto per ID in `eventi-artist.json` e le immagini `percorso-artist.png`, `bordi-accordi.png`, `bordi-basso.png` ed `elenco-accordi.png`. Per ripetere la cattura usare il runner con `--routing-lab 18 artifacts/1.2/chiusura/riaperta.log` a partire dalla misura 17. [Riferimento indipendente 1.2](VERIFICA_1.2_CHIUSURA.md)
