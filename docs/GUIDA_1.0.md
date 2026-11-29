# CubaseMCP 1.0 per Windows x64

CubaseMCP collega un client MCP locale a Cubase Artist. La DAW registra le parti, riproduce gli eventi, applica gli effetti e misura il segnale. Il pacchetto contiene l’eseguibile Native AOT, questa guida, la licenza MIT e il manifesto SHA-256. Ambiente di collaudo: Cubase Artist 16.0.5 su Windows 11 x64, con loopMIDI e bridge MIDI Remote 0.8.0.

## Installazione e collegamento

1. Confrontare l’hash dello ZIP con il file `.zip.sha256` fornito accanto alla distribuzione. Estrarre il pacchetto in una cartella stabile. Dalla cartella estratta, `Get-FileHash .\CubaseMCP.exe -Algorithm SHA256` deve corrispondere alla voce in `SHA256SUMS.txt`. L’eseguibile include il runtime e lo script del bridge.
2. Predisporre due porte MIDI virtuali distinte e attive, denominate esattamente **CubaseMCP Control In** e **CubaseMCP Control Out**. Su questa workstation le fornisce loopMIDI. L’installazione del driver virtuale è un’operazione separata. Per la composizione si aggiunge una porta **CubaseMCP Notes N** per ciascun canale utilizzato e una porta **CubaseMCP Playback** per il ritorno. Escludere le porte di controllo da All MIDI Inputs e usarle soltanto per il bridge.
3. Eseguire `.\CubaseMCP.exe --install-bridge` per estrarre il driver personale. Il comando stampa il percorso. Riconosce il driver già installato e conserva un file personalizzato segnalando un conflitto. Chi usa già il bridge 0.8.0 può passare alla sonda. In Cubase aprire un progetto, ricaricare gli script MIDI Remote o riavviare Cubase e verificare l’associazione della superficie CubaseMCP alle due porte omonime.
4. Eseguire `.\CubaseMCP.exe --probe`. Attendere `connectionVerified = true`, host Cubase, bridge `0.8.0` e `capabilities.mappingActive = true`. Il codice di uscita 2 segnala una connessione da verificare. Controllare porte, mapping attivo e progetto aperto.
5. Per registrare il server nel profilo Codex scelto, dalla cartella estratta eseguire i comandi seguenti. Aprire una nuova sessione e chiedere «Interroga cubase_status e mostrami canale selezionato e trasporto». L’avvio senza argomenti è il server STDIO: il client invia JSON-RPC su STDIN e riceve le risposte su STDOUT. La diagnostica va su STDERR.

```powershell
$server = (Resolve-Path .\CubaseMCP.exe).Path
codex mcp add cubase-local -- "$server"
codex mcp get cubase-local
```

Per rimuovere la registrazione usare `codex mcp remove cubase-local`. Il percorso dell’eseguibile deve rimanere valido. Per un aggiornamento chiudere le sessioni che lo usano, estrarre la nuova distribuzione e verificare di nuovo la sonda. Gli snapshot e i giornali usano `%LOCALAPPDATA%\CubaseMCP\studio`. Impostare `CUBASEMCP_STATE_DIR` per usare un archivio separato. Conservare l’archivio per recuperare piani interrotti.

## Workflow in studio

| Passaggio | Strumenti e controlli |
| --- | --- |
| Identificare il progetto | `cubase_status`, `transport_state`, `tracks_list`, `mixconsole_channels`. Rileggere il contesto dopo una riattivazione della mappatura e usare gli ID correnti. Gli schemi dei 66 strumenti sono accessibili con `tools/list`. |
| Comporre e registrare | Preparare una copia del progetto in 4/4 a tempo fisso con formato misure e movimenti. `midi_compose` accetta scala, progressione, voci e pattern di sedicesimi. Controllare routing e armamento in `midi_record_targets`: ingressi Notes N, uscita Playback, canale N. Scegliere battute libere, incluso il preroll di una misura. Confermare `midi_record_composition` solo per gli ID previsti. |
| Rileggere le parti | Disarmare le tracce interessate, spegnerne il monitor e chiamare `midi_readback` con spartito, ID e battuta della presa. Confrontare conteggi, note senza coppia ed errori di attacco e durata. `sent` da solo descrive l’invio delle note. |
| Registrare, navigare e modificare | `recording_state`, `recording_set`, `recording_start` e `transport_stop` gestiscono una presa autorizzata. `project_locate` e `arrangement_section_recall` impostano posizioni e locatori. Per `editing_selection` e `editing_apply` serve la selezione nella finestra Progetto. La misura della selezione modifica i locatori. |
| Automazioni | Leggere binding e stato Read/Write. Per scrivere una curva usare una zona autorizzata, Touch, Read e Write corretti. Dopo il gesto spegnere Write e usare `automation_read_curve` durante una nuova riproduzione. Controllare posizione e valori effettivi. |
| Mix e plugin | Identificare EQ, strip, send, volumi, panorama e meter con `mixconsole_read` e `mixconsole_meters`. `vst_slots` e `vst_parameters` enumerano istanze e parametri a pagine. Usare solo binding osservati. `mixing_analyze` campiona il canale selezionato durante la riproduzione. |
| Salvare e ripristinare | `snapshot_capture` salva i controlli scelti. `mixing_balance_plan` o `workflow_plan` prepara modifiche reversibili. Validare con `workflow_validate`, eseguire con conferma tramite `workflow_run`, verificare il giornale e confrontare due snapshot. `snapshot_restore` accetta anche un sottoinsieme di chiavi. |
| Mastering | Su un insert post-fader del bus selezionato aprire SuperVision con Loudness in LUFS. Abilitare reset all’avvio e mantenimento allo stop. A trasporto fermo e ciclo spento, `mastering_capture` gestisce riproduzione, misura e arresto. Dopo il piano sul bus, ripetere dallo stesso cursore, con stessa durata e ambito, e usare `mastering_compare`. |

## Esiti e recupero

Una scrittura con esito `verified` ha un riscontro nel dominio indicato dallo strumento. In caso di `unknown`, rileggere prima di decidere se ritentare. Con `daw_operation_busy` un’altra invocazione 1.0 sta modificando la DAW nella stessa sessione Windows. Attendere la conclusione o cancellare dal client; lo stop rimane richiedibile. Le letture possono comunque incontrare una porta MIDI occupata. I controlli manuali della DAW e gli altri controller rimangono attivi.

Per un workflow parziale conservare l’ID, richiamare `workflow_status`, esaminare i passi e risolvere eventuali precondizioni cambiate. `workflow_recover` con `resume` o `rollback` verifica i valori attuali prima di proseguire. Per una porta assente, ricontrollare il nome esatto e la sonda. Per `stale_context` ripetere la lettura di contesto, canale e binding. Una nuova registrazione o una modifica massiva richiedono conferma.

Una lettura singola da SuperVision può restituire il valore trattenuto. Se la cattura non osserva variazioni, controllare editor, segnale nella finestra riprodotta e impostazioni del modulo. Il polling via MIDI e Windows misura finestre temporali con la risoluzione osservata nel progetto. Il numero di punti di automazione, la correlazione numerica e i dati spettrali continui richiedono capacità ulteriori. La 1.0 distribuisce un solo eseguibile di runtime. Licenza e condizioni sono in `LICENSE`.
