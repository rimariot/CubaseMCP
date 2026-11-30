# Milestone 1.1 · Inventario delle tracce e limiti della timeline

Il secondo incremento aggiunge `project_track_inventory`. Su Cubase Artist 16.0.5 ha osservato 33 canali nella zona tracce e 34 nella zona MixConsole della copia «Symphonic Orchestra». Entrambe le letture hanno attraversato cinque pagine durante un'associazione protetta. Per la timeline è qualificata la misura assistita dell'estensione selezionata. L'identificazione automatica delle singole parti resta fuori dal perimetro verificato. [Piano 1.1](PIANO_1.1.md) · [Associazione assistita](VERIFICA_1.1_DISCOVERY.md)

## Contratto e copertura

Invocare lo strumento con `{"view":"tracks"}` oppure `{"view":"mixconsole"}`. È possibile includere il `context` restituito da `project_discover` per vincolare la lettura all'attivazione osservata. L'operazione è di sola lettura, anche dopo `project_associate`. [Implementazione C#](../src/CubaseMCP/Cubase/TrackInventory.cs)

| Campo o esito | Interpretazione |
| --- | --- |
| `currentBank` | Banco operativo di otto slot letto all'ingresso. Contiene la selezione corrente del canale, anche quando si trova fuori dal banco. Gli slot in questo campo sono relativi al banco. |
| `source`, `scope`, `screenVisibility` | La fonte multibanco è una zona fissa MIDI Remote. La vista tracce include audio, MIDI, strumenti, sampler, gruppi ed FX. MixConsole aggiunge VCA, ingressi e uscite esposti dall'host. La visibilità sullo schermo è indisponibile. |
| `pages`, `observedCount` | Ogni pagina espone l'offset a base zero e fino a otto righe. Lo slot è assoluto nella zona fissa. Il titolo può essere nullo. L'ID distingue i canali durante l'osservazione. Il conteggio comprende soltanto pagine validate integralmente. |
| `verified`, `complete=true` | Tutti gli slot con ID osservabili nella zona richiesta sono stati acquisiti. Il sessantacinquesimo slot era libero. Una zona effettivamente vuota produce una pagina vuota e conteggio zero. |
| `partial`, `complete=false` | Un ID nel sessantacinquesimo slot produce `channel_limit`. Un cambio osservato durante la scansione produce un risultato parziale con motivo e pagine già validate. Per ottenere una fotografia corrente occorre una nuova lettura. |
| Bridge 0.8.0 o host irraggiungibile | Con il bridge stabile si ottengono il solo banco corrente, il suo conteggio e `partial/current_bank_only`. A bridge irraggiungibile lo stato è `unavailable` con banco, pagine e conteggio nulli. |

Il bridge di sviluppo 0.9.0 usa il protocollo wire 1. Le due zone osservative sono separate dai banchi navigabili storici e prive di controlli di scrittura. Ogni risposta SysEx contiene al massimo otto righe. A ogni richiesta il bridge confronta ID, posizioni, titoli osservati, sentinella, selezione e banco operativo con il campione precedente. Il server verifica attivazione, revisione e unicità degli ID prima di accettare la pagina, poi rilegge il banco operativo. La scansione non richiede spostamento o ripristino. La continuità descrive i campioni ricevuti e conserva i limiti di identità del primo incremento. [Bridge ES5](../src/CubaseMCP/Resources/CubaseMCP_Bridge.js)

## Confronto in Artist del 30 novembre 2026

Sono state aperte due copie chiamate `Inventario.cpr` nelle cartelle locali `artifacts/1.1/inventario/A` e `Orchestra`. L'Hub identificava l'edizione Artist e l'handshake riportava Cubase 16.0.5. Le copie provenivano dai template installati «Classic House» e «Symphonic Orchestra». Il riscontro indipendente è stato acquisito dalle finestre Progetto e MixConsole. Il trasporto era fermo.

| Esperimento su Orchestra | Risultato |
| --- | --- |
| Banco tracce | Dalla seconda pagina operativa, con «Celli» nel primo slot, l'inventario è partito da «Reverb» e ha raggiunto «Tubular Bells». Pagine da 8, 8, 8, 8 e 1. Tutte le 33 coppie ID e titolo corrispondevano alla navigazione di controllo. Il successivo avanzamento dal banco finale ha restituito `bank_unchanged`. |
| MixConsole | Pagine da 8, 8, 8, 8 e 2, inclusa «Stereo Out». La navigazione di controllo ha mostrato le stesse cinque pagine. Un ulteriore avanzamento ha esposto ancora l'ID dell'ultimo canale con titolo nullo. L'inventario usa gli slot della zona fissa e la sentinella per determinare la fine. |
| Visibilità | Oscurando «Viola» nella MixConsole, la striscia è scomparsa. Nascondendola separatamente nel Progetto, il contatore è sceso da 43/43 a 42/43. Entrambe le zone hanno continuato a restituire lo stesso ID di «Viola», con totali 33 e 34. In Progetto erano presenti anche Metrica, Tempo e cartelle. Le due visibilità sono state ripristinate. |
| Omonimia e rinomina | Assegnato a «Violins 2» il nome di «Violins 1». I due canali omonimi sono comparsi agli slot 5 e 6 con ID distinti. Ripristinando il titolo originale durante la scansione, il server ha restituito `partial/inventory_changed` dopo 16 canali. La lettura successiva ne ha verificati 33. |
| Intervento sulla selezione | Selezionando «Celli» e poi i primi violini, due scansioni in corso si sono fermate dopo 24 e 16 canali. La selezione scelta dall'operatore è stata osservata alla lettura successiva. In sessione protetta sono stati confrontati anche il banco iniziale e finale, il cursore, i locatori e gli stati di arresto e registrazione. |

## Cosa identifica la timeline

Le prove su Classic House hanno usato la finestra Progetto, lo strumento Selezione oggetto, la riga info e il comando storico `editing_selection` in una sessione di laboratorio. Questo comando aziona «Locators to Selection» e può spostare i locatori. Il canale selezionato era «Drums». L'inventario non invoca questo comando. [Implementazione e comando Steinberg](../src/CubaseMCP/Resources/CubaseMCP_Bridge.js) · [Collaudo editing 0.7](VERIFICA_0.7.md)

| Selezione verificata in Progetto | Risposta letta dal bridge |
| --- | --- |
| Nessun oggetto selezionato, come indicato dalla riga info | `failed/command_unavailable`. Nessun intervallo di parte acquisito. Questo esito da solo non misura il numero di eventi nel progetto. |
| Un evento audio su «Bongos» | La riga info indicava inizio `1.1.1.0` e fine `8.4.1.0`. I due locatori coincidevano. L'ID selezionato continuava a riferirsi a «Drums». |
| Rettangolo di selezione su pattern di batteria, evento audio e «Riser» | Bordi complessivi `1.1.1.0` e `9.1.1.0`. La risposta espone una sola coppia di locatori. |
| Due parti MIDI disegnate su «Classic House Stabs» e «Bass» con gli stessi bordi | Entrambe le righe info indicavano `11.1.1.0` e `12.1.1.0`, durata una misura. Selezionando una parte alla volta e poi entrambe, tutti e tre i risultati hanno restituito gli stessi bordi e lo stesso ID di «Drums». |

Per ripetere la misura, annotare in Artist progetto attivo, selezione, cursore e locatori. Selezionare l'oggetto desiderato, verificarne traccia, tipo e nome nella finestra Progetto e confrontare i bordi con la riga info. Per il ritorno ai locatori iniziali controllare ancora progetto, attivazione, trasporto e valori correnti. Su A sono stati riletti, dopo il ripristino, cursore `1.1.1.0`, sinistro `1.1.1.0`, destro `9.1.1.0`.

Il formato primario era «Misure e movimenti». Le quattro componenti sono misura, movimento, sedicesimo e tick. Il percorso di editing confronta questi valori su griglia 4/4 a 480 tick per quarto. Sono riportati gli estremi mostrati dall'host, senza conversione in secondi, campioni o intervalli semiaperti. Nome, tipo, traccia di appartenenza, cardinalità, ID dell'evento ed elenco delle note di una parte non sono stati ricavati da questa lettura. Rimane qualificata la selezione assistita del musicista per misurare un'estensione.

## Regressioni e riproduzione

- Build Release con XML generato, zero avvisi e zero errori. 101 test xUnit superati. Il trasporto simulato copre pagina vuota, 8, 11, 64 e 65 canali, ID duplicati, nomi mancanti, lettura finale incoerente, timeout, cambio contesto, cancellazione e fallback 0.8.0. [Test](../tests/CubaseMCP.UnitTests/TrackInventoryTests.cs)
- Con Artist, il bridge 0.9.0 e l'EXE Native AOT di collaudo estratto (SHA-256 `5D940423598C8222F43B226F2044F9DF5332EB70B076C41CB713B451A28A1B04`), il runner STDIO e Codex hanno superato 196 verifiche, inclusa una chiamata valida a `project_track_inventory`. Il runner dedicato ha verificato separatamente le due viste in modalità protetta. [Runner di laboratorio](../tests/CubaseMCP.Tests/ProjectAssociationCheck.cs)
- Lo script 0.8.0 installato è stato copiato prima del collaudo e ripristinato dal backup. SHA-256 prima e dopo `A7AA8E8017861A272AF17D4D6073BC2370504129F31BC652AA1BAA81555E40F1`. Riaperta la copia A, l'handshake ha confermato 0.8.0. Nella sessione protetta entrambe le viste hanno restituito `current_bank_only`, rispettivamente 5 e 6 canali. Tag, ZIP ed EXE storici sono stati ricontrollati contro il verbale stabile. [Baseline](VERIFICA_1.1_DISCOVERY.md)
- Per il pacchetto finale è stato aggiunto all'installer il digest del bridge ufficiale 0.8.0. Nella cartella di laboratorio l'installer ha sostituito una copia di quel file con la risorsa incorporata 0.9.0 (SHA-256 `2223BBA302581E3E7C77AD89A3889814243B272515383DD69DF6F9BBA22D1DAD`). SHA-256 dell'EXE finale estratto `7BB11438147C4EA11C3C9F6527E0DCA4CCE754520313FEABBC8B6637D8CAA674`, ZIP `C175A792B90386401FF96F97CA6827EEFC0E68F71369A3D7316F5672DFBE8199`. Il catalogo contiene 69 strumenti. Le prime 66 definizioni coincidono con quelle dell'EXE stabile, in ogni campo e nell'ordine, per le revisioni MCP `2025-11-25` e `2026-07-28`.

Con i progetti chiusi il pacchetto finale ha superato 179 verifiche attraverso STDIO e Codex. Una chiamata valida a DAW chiusa ha restituito `unavailable/timeout` con banco, pagine e conteggio nulli.

Per ripetere il collaudo usare la procedura di pubblicazione isolata del primo incremento. Con la copia orchestrale attiva e il trasporto fermo, impostare `CUBASEMCP_STATE_DIR` su una cartella del laboratorio ed eseguire i tre comandi dalla radice del repository.

```powershell
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$candidate" --inventory-lab
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$candidate" --compare-catalog "$stable"
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$candidate" --expect-aot --require-bridge --codex
```
