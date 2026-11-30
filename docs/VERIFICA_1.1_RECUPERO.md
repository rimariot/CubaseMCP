# Milestone 1.1 · Copia del progetto, salvataggio e recupero

Il 30 novembre 2026 Cubase Artist 16.0.5 ha riaperto e riprodotto una copia del progetto con i due WAV originariamente esterni. Al riavvio erano indisponibili sia la cartella del progetto sorgente sia la cartella d'importazione. Nella copia è ricomparso lo spostamento salvato di un evento. Nell'originale riaperto, entrambi gli eventi occupavano ancora le posizioni iniziali. Il percorso qualificato per la 1.1 usa i comandi nativi e la conferma in Artist. [Piano 1.1](PIANO_1.1.md) · [Visione 2.0](VISION_2.0.md)

## Come ripetere la prova in Artist

1. In una nuova directory di laboratorio predisporre tre cartelle sorelle, `Origine`, `Import` e `Copia`, con la destinazione vuota. Creare un progetto vuoto in `Origine`. Importare da `Import` due WAV distinguibili su tracce separate, lasciando disattivate «Copia tutti i file nella cartella di progetto» e la conversione. Annotare nella riga info nome, inizio, fine e durata di ciascun evento. Salvare l'originale e rilevare il suo SHA-256.
2. Scegliere **File → Backup del progetto…**. Artist apre il selettore della cartella e poi «Opzioni di backup del progetto». Nel collaudo la destinazione era `Copia` e il nome proposto era identico a quello della sorgente, `Origine 1-1.cpr`. Lasciare attivo «Mantieni attivo il progetto corrente». «Minimizza file audio», il processamento offline permanente e la rimozione dei file inutilizzati erano disattivati. Confermare con **OK**. Confrontare i due WAV in `Copia/Audio` con quelli in `Import` per dimensione e SHA-256.
3. Chiudere la sorgente. Dall'Hub aprire il CPR indicando il **percorso completo nella cartella Copia**. Spostare soltanto l'evento «Bersaglio» di cinque misure e controllarne la riga info. Scegliere **File → Salva**. Sul CPR già nominato il comando ha scritto nella copia senza un secondo dialogo. Rilevare di nuovo i digest dei due CPR.
4. Uscire da Artist e attendere la terminazione del processo. Rinominare temporaneamente le sole directory di laboratorio `Origine` e `Import`, lasciando `Copia` al suo posto. Avviare Artist dal percorso completo del CPR di `Copia`. In caso di richiesta di ricerca dei media, annotarla prima di qualsiasi ricollegamento. In questa prova Artist ha aperto il progetto direttamente.
5. Aprire **Media → Apri la finestra del Pool** ed espandere «Audio». Controllare i due percorsi, gli utilizzi e il numero di file esterni. In Progetto selezionare un evento alla volta e rileggere i bordi. Avviare la riproduzione, osservare il canale di ciascuna traccia e «Stereo Out» nei due intervalli separati, quindi fermare il trasporto.
6. Chiudere la copia e ripristinare i nomi delle directory di laboratorio, anche se la prova si interrompe. Riaprire il CPR dal percorso completo di `Origine`, confrontare Pool e riga info, chiudere Artist e rileggere i digest. Se un percorso, una risorsa o un bordo differisce dall'atteso, conservare le due versioni per l'ispezione prima di ripetere un salvataggio.

## Riscontri su Artist

La riga info usava «Misure e movimenti» in 4/4 a 120 BPM. Le posizioni sono gli estremi visualizzati dall'host. Il guadagno dei due eventi era 0,00 dB.

| Evento | Originale prima del backup | Copia riaperta con le sorgenti isolate | Originale riaperto dopo il ripristino |
| --- | --- | --- | --- |
| Bersaglio | `1.1.1.0` → `5.1.1.0` | `6.1.1.0` → `10.1.1.0`, durata `4.0.0.0` | `1.1.1.0` → `5.1.1.0` |
| Controllo | `1.1.1.0` → `3.1.1.0` | `1.1.1.0` → `3.1.1.0`, durata `2.0.0.0` | `1.1.1.0` → `3.1.1.0` |

Il Pool della copia indicava **2 file audio in uso, 0 esterni**. Nella colonna «Percorso» entrambe le righe puntavano a `Copia/Audio`. In riproduzione la MixConsole ha mostrato segnale prima su «Controllo», poi su «Bersaglio», e sull'uscita stereo in entrambi i passaggi. Nell'originale riaperto il Pool riportava **2 in uso, 2 esterni**, con i percorsi `Import/Bersaglio.wav` e `Import/Controllo.wav`.

| File e momento del rilievo | Byte | SHA-256 |
| --- | ---: | --- |
| `Bersaglio.wav`, importazione e copia | 1.132.740 | `5CCD70CC38F07D3565258F30045F8D09C518B7D07186217615BA9F1BF9D92868` |
| `Controllo.wav`, importazione e copia | 728.396 | `02CA96A53E92DCC33861D59FDEA656CF52AFD0C57C0287843CB6315DAFD71C17` |
| CPR originale, prima del backup e alla chiusura finale | 135.057 | `34609FA29EBB072A0454DCDAF2BDBD1182E581E1421E52E0365678D6BA671F50` |
| CPR della copia, prima dello spostamento | 135.063 | `4FED4EEDFA20F9F2BF3366C13CBF6054CAA8FA0067C410ABB96A4B99DA95D024` |
| CPR della copia, dopo «Salva» e alla chiusura finale | 135.275 | `CD3AD837B37AA2D2F41332915D8D27DBAD69B79571DEAEE0740E6BD279DAAEEC` |

I digest riguardano file interi. Per riprodurre le stesse impronte audio sono stati usati i file locali di Windows `Media/Ring05.wav` e `Media/Alarm05.wav`, copiati nel laboratorio rispettivamente come `Bersaglio.wav` e `Controllo.wav`. I CPR creati da Artist possono avere impronte diverse in un'altra esecuzione. Conta il confronto fra fasi della stessa prova. Progetti, media e schermate del Pool, della riga info e della riproduzione sono conservati localmente in `artifacts/1.1/recupero`.

## Accesso MCP, limiti e regressioni

La dichiarazione MIDI Remote v1 installata espone `makeCommandBinding`. Il bridge del progetto usa binding per operazioni come «Locators to Selection». Il catalogo corrente non espone strumenti di backup e salvataggio. La scelta della cartella, la conferma delle opzioni, il salvataggio e la riapertura di questa prova sono avvenuti nell'interfaccia di Artist. La copertura riguarda i due WAV usati nel Pool. Video, librerie di strumenti e risorse esterne gestite dai plug-in richiedono prove distinte. [Bridge](../src/CubaseMCP/Resources/CubaseMCP_Bridge.js) · [Matrice delle capacità](CAPABILITIES.md)

Sul client Codex, una lettura `tracks_list` dopo l'avvio a freddo della copia ha restituito `failed/timeout`. Nessun comando di modifica è seguito al timeout. Sull'originale riaperto, `cubase_status` ha confermato host 16.0.5, bridge 0.8.0, wire 1 e `activeProject: null`. Una successiva `tracks_list` ha restituito «Bersaglio» e «Controllo». Queste letture descrivono il banco. Per riprendere una sessione protetta, verificare il percorso in Artist e ripetere discovery e associazione assistita. [Contratto di associazione](VERIFICA_1.1_DISCOVERY.md)

La suite Release ha superato 101 test xUnit. Il confronto STDIO fra gli eseguibili Native AOT estratti ha verificato le 66 definizioni stabili, inclusi schemi e ordine, nel catalogo candidato di 69 strumenti per le revisioni MCP `2025-11-25` e `2026-07-28`. Il tag `v1.0.0` punta a `b3826345f8ad867cc230dec014a4d0f1f7c103a4`. ZIP ed EXE stabili corrispondono ai digest del verbale 1.0. Il bridge installato conserva il digest del bridge 0.8.0. [Baseline stabile](VERIFICA_1.0.md) · [Digest della candidata e del bridge](VERIFICA_1.1_INVENTARIO.md)

Per ripetere le regressioni dalla radice del repository con i due pacchetti estratti nel laboratorio locale, usare il runner Release del branch.

```powershell
dotnet test --project tests/CubaseMCP.UnitTests/CubaseMCP.UnitTests.csproj -c Release --no-restore --no-progress
$candidate = (Resolve-Path 'artifacts/1.1/inventario/pacchetto/estratto/CubaseMCP.exe').Path
$stable = (Resolve-Path 'artifacts/1.0.0/estratto/CubaseMCP.exe').Path
$env:CUBASEMCP_STATE_DIR = Join-Path (Resolve-Path 'artifacts/1.1/recupero') 'stato-catalogo'
dotnet run --project tests/CubaseMCP.Tests -c Release --no-restore -- "$candidate" --compare-catalog "$stable"
```
