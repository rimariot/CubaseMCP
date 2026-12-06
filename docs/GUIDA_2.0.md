# CubaseMCP 2.0.0 per Windows x64

L’eseguibile collega Codex a Cubase Artist e include il runtime .NET e il bridge MIDI Remote. Le funzioni di composizione, revisione e anteprima si possono provare anche a Cubase chiuso. La DAW serve per incidere le note, assegnare strumenti e misurare il mix.

## Controllare il pacchetto e avviare il server

Confrontare l’impronta dello ZIP con il file `.zip.sha256` allegato. Estrarre lo ZIP in una cartella stabile. Dalla cartella estratta eseguire il controllo seguente in PowerShell. Verifica eseguibile, guida e licenza prima di avviare il server.

```powershell
foreach ($line in Get-Content -LiteralPath .\SHA256SUMS.txt) {
   $hash, $name = $line -split '  ', 2
   if ((Get-FileHash -LiteralPath $name -Algorithm SHA256).Hash -ne $hash) { throw "Impronta errata per $name" }
}
$server = (Resolve-Path .\CubaseMCP.exe).Path
codex mcp add cubase-local -- "$server"
codex mcp get cubase-local
```

Il comando `mcp add` registra il percorso nel profilo Codex scelto. Dopo aver aperto una nuova sessione, chiedere «Usa server_info di cubase-local e leggi versione, tipo di compilazione e protocolli». La candidata si identifica come `2.0.0`, `NativeAOT`. Il catalogo comprende 84 strumenti. Per disattivare la registrazione usare `codex mcp remove cubase-local`.

## Provare Neon Dreams

Nel repository, la cartella `tests/CubaseMCP.UnitTests/Fixtures/Music` contiene le partiture e i Blueprint. Dalla radice del checkout, con `$server` impostato sul percorso dell’EXE estratto, questo comando produce su STDERR l’anteprima delle quattro voci della r6.

```powershell
$music = 'tests/CubaseMCP.UnitTests/Fixtures/Music'
& $server --preview-production "$music/neon-dreams-112-r6.json" "$music/neon-dreams-112-r6-blueprint.json" 2> anteprima-r6.json
if ($LASTEXITCODE -ne 0) { throw 'Anteprima rifiutata. Consultare anteprima-r6.json.' }
```

La partitura dura 112 battute a 110 BPM. Da Codex, `production_preview` accetta i due oggetti JSON in linea. La modalità Assistant prepara l’anteprima. Co-Composer confronta un’estensione con il materiale originale. Autonomous Composer completa la forma a partire dalla r2. `production_revise_theme_b` applica la revisione r3→r4. Per confrontare r5 e r6 usare `music_compare_revisions`. Le due esportazioni di otto battute sono in `docs/ascolti` nel repository.

## Usare Artist

1. Predisporre in loopMIDI le porte separate `CubaseMCP Control In` e `CubaseMCP Control Out`. Per incidere le quattro voci servono anche `CubaseMCP Notes 1` fino a `CubaseMCP Notes 4` e il ritorno `CubaseMCP Playback`.
2. Nel profilo Windows di Artist, `& $server --install-bridge` installa il bridge personale. Se la copia installata è personalizzata, l’installer segnala il conflitto. Ricaricare gli script MIDI Remote in Artist e associare le porte di controllo.
3. Aprire una copia di lavoro. Verificare con `& $server --probe` la connessione, il mapping attivo e la versione del bridge. Il bridge 0.9.0 consente l’inventario esteso. Identificare titolo e contesto correnti, quindi rileggere gli ingressi, i canali e le destinazioni prima della presa.
4. Registrare soltanto con conferma esplicita, su intervallo libero e destinazioni univoche. Disarmare e verificare il playback sul ritorno MIDI. In Artist assegnare i preset, rileggere gli strumenti e salvare la copia. La produzione sonora collaudata ha richiesto questi passaggi assistiti.
5. Per misurare il master scegliere Stereo Out, punto della catena e finestra. Annotare revisione, unità e freschezza della lettura. Il meter di MixConsole e il modulo Loudness di SuperVision forniscono misure diverse.

Le operazioni con esito sconosciuto richiedono una rilettura prima di riprovare. Per una simulazione interrotta usare `production_run_offline` con lo stesso archivio, documento, Blueprint e identificatore di esecuzione. Per isolare i checkpoint impostare `CUBASEMCP_STATE_DIR`. Le procedure di collaudo, i risultati musicali e i limiti sono nella sezione 2.0 del README del repository. Il pacchetto è distribuito secondo la licenza MIT allegata.
