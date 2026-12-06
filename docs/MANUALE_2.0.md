# Manuale d’uso di CubaseMCP 2.0.0

Con CubaseMCP puoi chiedere a Codex di sviluppare una partitura, confrontarne due revisioni e controllare la presa in Cubase Artist. Questo manuale segue *Neon Dreams*, un brano synthwave in La minore, in 4/4 a 110 BPM. Puoi provare la composizione e ascoltare i due estratti anche a Cubase chiuso. Per incidere le parti e sentire i tuoi strumenti serve Artist.

| Cosa vuoi fare | Da dove iniziare |
| --- | --- |
| Collegare il server a Codex | [Installare e riconoscere la versione](#installare-e-riconoscere-la-versione) |
| Provare subito la partitura completa | [Leggere la r6 a Cubase chiuso](#leggere-la-r6-a-cubase-chiuso) |
| Comporre o rivedere una frase | [Dalle otto battute al brano completo](#dalle-otto-battute-al-brano-completo) |
| Recuperare una simulazione interrotta | [Ripartire dal checkpoint](#ripartire-dal-checkpoint) |
| Registrare e scegliere i suoni | [Portare le quattro voci in Artist](#portare-le-quattro-voci-in-artist) |
| Confrontare le versioni e leggere il livello del mix | [Ascoltare il tema B e misurare Stereo Out](#ascoltare-il-tema-b-e-misurare-stereo-out) |

## Installare e riconoscere la versione

Su Windows x64 scarica dagli allegati della release `CubaseMCP-2.0.0-win-x64.zip` e `CubaseMCP-2.0.0-win-x64.zip.sha256` nella stessa cartella. Lo ZIP contiene il server Native AOT con il runtime e il bridge incorporati, la guida rapida, il manifesto delle impronte e la licenza. Il manuale è disponibile anche come allegato separato. Per seguire gli esercizi scarica anche **Source code (zip)** ed estrailo. Lì trovi partiture, Blueprint e ascolti. [Release e download](https://github.com/rimariot/CubaseMCP/releases/tag/v2.0.0)

Apri PowerShell 7 nella cartella dei download. Scegli per l’estrazione una cartella stabile e libera. Il confronto con il checksum deve riuscire prima dell’estrazione.

```powershell
$zip = Get-Item -LiteralPath '.\CubaseMCP-2.0.0-win-x64.zip'
$atteso = ((Get-Content -Raw -LiteralPath "$($zip.FullName).sha256").Trim() -split '\s+')[0]
if ((Get-FileHash -LiteralPath $zip.FullName -Algorithm SHA256).Hash -ne $atteso) {
   throw 'Impronta dello ZIP errata. Riscarica i due allegati.'
}
$cartella = Join-Path $PWD 'CubaseMCP-server-2.0.0'
Expand-Archive -LiteralPath $zip.FullName -DestinationPath $cartella
$server = (Resolve-Path (Join-Path $cartella 'CubaseMCP.exe')).Path
```

Il primo comando seguente registra nel profilo Codex il percorso assoluto dell’eseguibile. Se hai già configurato `cubase-local`, controlla con il secondo comando quale EXE viene avviato.

```powershell
codex mcp add cubase-local -- "$server"
codex mcp get cubase-local
```

Apri una nuova chat Codex e chiedi «Usa `server_info` di cubase-local. Riportami versione e tipo di compilazione». Devi leggere **2.0.0** e **NativeAOT**. Il catalogo conta 84 strumenti sui protocolli `2025-11-25` e `2026-07-28`. Se Codex legge ancora una versione precedente, verifica il percorso registrato e riapri la chat dopo averlo aggiornato. [Catalogo degli strumenti](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/README.md#strumenti)

## Leggere la r6 a Cubase chiuso

Nella stessa sessione PowerShell spostati nella radice dei sorgenti estratti, dove si trova `CubaseMCP.slnx`. Mantieni `$server` impostato sull’EXE verificato. La **partitura** descrive le note. Il **Blueprint** identifica le operazioni previste per quella revisione. Passali insieme. Questo esempio cattura il rapporto JSON che l’eseguibile scrive su STDERR.

```powershell
$music = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
$rapporto = Join-Path $env:TEMP ("cubasemcp-r6-" + [guid]::NewGuid().ToString('N') + ".json")
& $server --preview-production "$music/neon-dreams-112-r6.json" "$music/neon-dreams-112-r6-blueprint.json" 2> $rapporto
if ($LASTEXITCODE -ne 0) { throw "Anteprima rifiutata. Leggi $rapporto" }
$r6 = Get-Content -Raw -LiteralPath $rapporto | ConvertFrom-Json
$r6.previews[0].events.Count
$r6.previews[0].endTickExclusive
$r6.hostEvidence
```

Devi ottenere **1.462 note** e **215.040 tick** come fine esclusa. A 480 tick per quarto sono 112 battute di 4/4. In `hostEvidence`, `trackRouting` e `midiPlayback` valgono `not_observed`, mentre `audio` vale `not_measured`. Sono i tre riscontri da raccogliere passando dalla partitura alla DAW.

Da una chat aperta sui sorgenti puoi chiedere «Leggi i file `neon-dreams-112-r6.json` e `neon-dreams-112-r6-blueprint.json` dalla cartella delle partiture. Usa `production_preview` in modalità `assistant`, con il contenuto dei file in `document` e `blueprint`. Quante note ci sono e quali verifiche richiedono Artist?». Gli strumenti MCP ricevono oggetti JSON. [Partiture e Blueprint della release](https://github.com/rimariot/CubaseMCP/tree/v2.0.0/tests/CubaseMCP.UnitTests/Fixtures/Music)

## Dalle otto battute al brano completo

Per seguire la costruzione del pezzo, chiedi a Codex di usare `production_preview` con i file della stessa cartella. In tutti i casi usa il Blueprint corrispondente al documento di partenza.

| Modalità | Materiale da passare | Cosa controllare prima di proseguire |
| --- | --- | --- |
| `assistant` | `neon-dreams-intro.json` e `neon-dreams-intro-blueprint.json` | La r1 contiene 62 note nelle otto battute dell’intro. |
| `co_composer` | `neon-dreams-32-r2.json` e il suo Blueprint. In `original` passa l’intro r1 | La proposta r2 arriva a 32 battute e 366 note. I 62 eventi dell’intro coincidono con l’originale. |
| `autonomous_composer` | La stessa r2 e il suo Blueprint | La r3 arriva a 112 battute in otto sezioni. I primi 366 eventi coincidono con la r2. Conserva `document` e `blueprint` della risposta per la revisione. |

Per individuare le note interessate da un cambio di registro, chiedi «Passa la r3 e il suo Blueprint a `production_revise_theme_b`. Confronta r3 e r4 con `music_compare_revisions`, usando r3 in `before` e r4 in `after`. Mostrami cosa cambia nel lead e verifica l’intero basso». Nella r4 cambiano 48 note del lead fra le battute 25 e 40. La risposta nelle battute 33–40 sale di un’ottava. Le altre 1.414 note coincidono con la r3, incluse tutte le 366 del basso.

Le revisioni successive nascono dall’ascolto. Nella **r5** il basso è scritto un’ottava sopra, con trasposizione della parte a zero. Nella **r6** si interviene sul pad e sul lead delle sole battute 25–32. Per ripetere questo confronto usa i documenti r5 e r6 del corpus in `music_compare_revisions`. Delle 48 note affidate alla nuova presa, 24 del lead e 19 del pad cambiano. Cinque del pad conservano i valori. Tutte le 366 note del basso restano quelle della r5. [Prove delle revisioni](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/PIANO_2.0.md)

Per esercitarti sull’armonia di un altro brano, chiedi «Su *Curva in Re*, usa `music_harmonize_brief` con `curva-in-re-brief.json` in `melody` e `curva-in-re-harmony.json` in `harmony`. Passa le proposte a `music_revise_harmony` con `curva-in-re-harmony-edit.json` in `edit`. Confronta “tonica” r1 e “aperta” r2 con `music_compare_harmonizations`». La rubrica valuta le note e la conduzione delle voci. Puoi scegliere quale armonizzazione tenere dopo averle ascoltate. [Esercizio e rubrica](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/PIANO_1.8.md)

## Ripartire dal checkpoint

Quando vuoi provare un piano prima di aprire Artist, `production_validate` controlla la coppia `document` e `blueprint`. `production_run_offline` simula le fasi e conserva una ricevuta per ciascuna di quelle completate.

1. Chiedi a Codex di validare la coppia e mostrarti l’ordine delle fasi, `blueprintSha256` e le approvazioni mancanti. Per consentire una fase simulata, usa in `approval` l’impronta del piano e i soli `stageIds` autorizzati.
2. Scegli un `runId` di 32 cifre esadecimali, per esempio con `[guid]::NewGuid().ToString('N')`, e conservalo. Chiama `production_run_offline` con `action` uguale a `start`. Con `maxStages` uguale a 1 puoi esaminare la prima ricevuta prima di continuare.
3. Dopo una pausa o una disconnessione chiedi `resume` con lo stesso ID, archivio, documento e piano. Leggi `executedStages` per sapere cosa è stato eseguito in questa chiamata. `checkpoint.completedStages` contiene la storia cumulativa. Se il piano è in conflitto, recupera i dati della corsa originale prima di riprendere.

Nel caso collaudato dell’arrangiamento r4 a 42 note, dopo `preview` e `record` la ripresa esegue solo `verify`. Una successiva ripresa sul piano completato restituisce zero nuove fasi. Le ricevute descrivono l’esecuzione offline. Per verificare una presa fisica usa il ritorno MIDI di Artist. [Caso completo di ripresa](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/PIANO_1.7.md)

## Portare le quattro voci in Artist

1. **Collega il bridge.** In loopMIDI prepara le porte `CubaseMCP Control In` e `CubaseMCP Control Out`. Installa il bridge personale con `& $server --install-bridge`, ricarica gli script MIDI Remote in Artist e associa le porte di controllo. Verifica la connessione con `& $server --probe`. Se compare «Porte mancanti», controlla in Artist a cosa è associata ogni porta. `midi_list_devices` mostra ciò che vede Windows.
2. **Identifica la copia.** A trasporto fermo confronta il titolo della finestra Progetto con il nome della copia di lavoro. Chiedi a Codex di rileggere `project_discover`, `transport_state`, `project_track_inventory` e `midi_record_targets`. Conserva il `context` appena osservato. Verifica 110 BPM, destinazioni e intervallo libero. Nel progetto di prova la battuta 1 della partitura cade alla battuta 2 di Artist.
3. **Verifica una destinazione per voce.** Prepara quattro porte distinte per le note e la porta di ritorno `CubaseMCP Playback`. Controlla in Inspector nome della traccia, ingresso, canale e uscita. Se un ingresso manca o corrisponde a più tracce, la preparazione si ferma. Correggi il routing sulla copia e rileggilo prima di autorizzare la presa.

| Voce | Ingresso della presa | Canale | Note attese nella r4 | Preset Retrologue usato per l’ascolto |
| --- | --- | ---: | ---: | --- |
| Pad | `CubaseMCP Notes 1` | 1 | 336 | Breezy Flange Pad |
| Basso | `CubaseMCP Notes 2` | 2 | 366 | Basic Saw Bass |
| Lead | `CubaseMCP Notes 3` | 3 | 312 | Brassy Lead |
| Arpeggiatore | `CubaseMCP Notes 4` | 4 | 448 | Bell Foundry |

4. **Incidi e rileggi.** Autorizza esplicitamente la registrazione indicando copia, quattro voci e intervallo. Al termine ferma il trasporto, disarma le tracce e riproduci le parti sul ritorno dedicato. Con `midi_capture_playback` confronta conteggio, attacco e durata per canale. Nel collaudo r4 una durata dell’arpeggio ha richiesto una correzione. Il controllo successivo ha verificato 1.462 note su 1.462 entro la tolleranza di 60 ms.
5. **Prepara l’ascolto.** Nel browser Media di Artist carica i quattro preset e trasferisci ogni parte sulla rispettiva traccia strumento conservandone l’inizio. Rileggi le istanze con `vst_slots`, controlla Stereo Out durante Play e salva la copia. La selezione dei preset e il montaggio sulle tracce strumento sono passaggi assistiti. Se una scrittura ha esito sconosciuto, ferma il trasporto e rileggi progetto, parti e armamento prima di decidere se ripeterla. [Presa, confronto MIDI e timbri](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/PIANO_2.0.md)

## Ascoltare il tema B e misurare Stereo Out

Riproduci **A (r5)**, poi **B (r6)** allo stesso volume. Entrambi gli estratti durano 17,455 s e coprono le battute 25–32 della partitura, cioè 26–33 nella copia Artist. Alla battuta 29 della r6 il lead riprende il motivo Mi–La–Sol dopo una pausa di croma. Segui prima il lead, poi riascolta concentrandoti sul rapporto fra pad e basso. Nel confronto di rilascio l’ascoltatore ha indicato «Nessuna preferenza». [Ascolta A · r5](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/ascolti/neon-dreams-tema-b-r5.wav?raw=true) · [Ascolta B · r6](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/ascolti/neon-dreams-tema-b-r6.wav?raw=true)

Per misurare l’intera r6 in Artist, seleziona **Stereo Out** nel mixdown e imposta i locatori da `2.1.1.0` a `116.1.1.0` escluso. Esporta il WAV stereo interlacciato float 32 bit a 44,1 kHz. Questa finestra comprende 112 battute di musica e due di coda. Sul file esportato di 248,727 s sono stati misurati **−16,09 LUFS integrati** e **−3,24 dBTP** di true peak massimo stimato. Per questo ascolto era stata richiesta la sola misura. [Procedura, metodo e limiti della misura](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/VERIFICA_2.0.md#misura-di-stereo-out-sulla-r6)

Per confrontare due letture in Artist, annota per entrambe sorgente, unità, finestra, punto della catena e freschezza. Nell’esempio *Ring05* la sorgente era SuperVision su Stereo Out, insert 15 post-fader. Con la stessa finestra e il display aggiornato, passando da −25,4 a −28,9 LUFS e da −8,24 a −11,84 dBTP, la differenza **B − A** vale **−3,5 LU** e **−3,60 dB**. Una finestra diversa o un display fermo impediscono il confronto. Se un valore è indisponibile, riporta il motivo e lascia vuota la misura. [Misure e condizioni del confronto](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/PIANO_1.6.md)

Per approfondire mixer, automazione e ripristino degli snapshot consulta la matrice delle capacità. Per ogni funzione riporta il tipo di accesso e la prova eseguita. Gli esercizi storici spiegano anche come costruire, registrare e riascoltare una parte a partire da un pattern. [Matrice delle capacità](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/CAPABILITIES.md) · [Esercizi di composizione e registrazione della 1.0](https://github.com/rimariot/CubaseMCP/blob/v2.0.0/docs/MANUALE_1.0.md)
