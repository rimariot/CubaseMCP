# CubaseMCP 0.7.0 su Cubase Artist 16.0.5

Il 29 novembre 2026 il bridge ha scritto e riletto quattro automazioni, richiamato una sezione del progetto, osservato un salto della catena Arranger, modificato eventi MIDI e audio e verificato due modalità di registrazione. Le prove si sono svolte sulla copia «CubaseMCP 0.7 - Arrangement», a 120 BPM fissi, in 4/4, con il formato primario «Misure e movimenti». La finestra Progetto identificava l’edizione Artist. L’handshake ha restituito Cubase 16.0.5, bridge 0.7.0 e pagina attiva.

## Automazioni

Ogni riga comprende due passaggi. Durante il primo, il bridge ha eseguito il gesto con Read e Write accesi. A trasporto fermo è stato disattivato Write. Durante una seconda riproduzione lo strumento di lettura ha acquisito posizione, valore e display dal canale o dall’istanza VST. Le zone di scrittura erano distinte nella copia del progetto.

| Canale e destinazione | Gesto richiesto, valori normalizzati | Aggiornamenti inviati | Lettura di ritorno con Write spento |
| --- | --- | ---: | --- |
| Audio 02, volume | Lineare, 0,25 → 0,72 in 1400 ms | 14 | 14 campioni, da −19,7 a −1,58 dB |
| Audio 02, panorama | Sinusoidale, 0,25 → 0,75 in 1400 ms | 14 | 14 campioni. Centro prima dell’attacco, poi da L49 a R49 |
| Audio 01, MonoDelay, insert 1, Feedback | Esponenziale, 0,20 → 0,40 in 1300 ms | 13 | 14 campioni DirectAccess, da 20,8% a 40,0% |
| Audio 01, livello della mandata 1 al canale FX | Lineare, 0,50 → 0,30 in 1200 ms | 12 | 14 campioni, da −9,34 a −17,2 dB |

Il volume è stato riletto anche a cursore fermo in quattro posizioni. A `2.3.4.0`, `2.4.4.0`, `3.1.4.0` e `3.2.4.0` Artist indicava rispettivamente −20,3, −11,4, −5,37 e −1,57 dB. Una richiesta di scrittura del panorama con cursore fuori dalla zona autorizzata ha restituito `outside_authorized_interval`.

Nel primo tentativo su MonoDelay, alla misura 12, Artist ha bloccato il parametro durante il touch già acquisito dal bridge. Il tentativo si è interrotto dopo il primo valore al 20%. La versione corretta riconosce il lock del proprio touch fino al rilascio. Nella copia è rimasta la scrittura parziale iniziale. La prova completa del Feedback usa una zona distinta, dalla posizione `16.3.3.57` a `17.2.2.1`, e identifica l’istanza e il tag nativo 4202.

### Ripetere una curva

1. Selezionare il canale con `mixconsole_select` e acquisire `context`, `channelId`, `parameter` e `binding` correnti. Per i controlli di canale usare `mixconsole_read`. Per un VST individuare slot e istanza con `vst_slots`, poi interrogare `automation_vst_bindings`. Il bridge verifica le corrispondenze univoche dei primi otto controlli mappati dall’host.
2. Preparare in Cubase il modo Touch, senza Fill, su una zona della quale si autorizza la sostituzione. A trasporto fermo abilitare Read e Write con `automation_set`. Disattivare il ciclo e posizionare il cursore. Il limite destro deve lasciare tempo per completare il gesto.
3. Avviare la riproduzione e chiamare `automation_write_curve` con gli identificativi appena letti, `shape`, `from`, `to`, `durationMs`, `left`, `right`, `format` e `confirmed: true`. L’esito `sent` riporta inizio e fine effettivi e numero di aggiornamenti.
4. Arrestare, spegnere Write, lasciare Read acceso e tornare all’inizio del gesto. Riprodurre di nuovo e chiamare `automation_read_curve` con lo stesso binding e la durata di campionamento. Confrontare i display e le posizioni restituiti. Il campionamento descrive la riproduzione della curva. Il numero di punti archiviati nella corsia resta sconosciuto.

## Arrangiamento ed editing

| Operazione | Preparazione e riscontro letto da Artist |
| --- | --- |
| Creare e richiamare una sezione | Inserito il marker di ciclo 1 tra le misure 22 e 25. Dopo aver spostato i locatori a 3–5, il richiamo li ha riportati a 22–25 |
| Riprodurre una catena Arranger | Preparati nella finestra di Cubase gli eventi A alla misura 5 e B alla 19, entrambi di una misura. Con la catena A → B attiva, il cursore è passato da `5.3.2.98` a `19.1.1.9` durante la riproduzione |
| Richiamare un evento Arranger numerato | In questo progetto l’host dichiarava indisponibili tutti i 20 comandi. La richiesta per B ha restituito `failed / command_unavailable`. La creazione degli eventi e l’ordine della catena sono stati impostati nella DAW |
| Duplicare, spostare e dividere una parte MIDI | Su «MIDI 01» la selezione 5–11 è stata duplicata a 11–17 e spostata a 19–25. Dopo la divisione alla misura 22 il bridge ha riletto il segmento destro 22–25. Il segmento sinistro 19–22 era visibile nella finestra Progetto |
| Duplicare e dividere un evento audio | Su «Audio 01» l’evento Ring05 selezionato a 1–5 è stato duplicato a 5–9. Dopo la divisione alla misura 7 il bridge ha riletto 7–9 |

Per l’editing occorre rendere attiva la finestra Progetto e selezionare esattamente gli eventi interessati. `editing_selection` misura l’estensione tramite i locatori e li sposta. `editing_apply` richiede conferma, ID del canale, bordi, cursore e formato correnti. Confronta l’estensione restituita da Cubase dopo il comando con quella attesa. Più eventi selezionati vengono trattati come una selezione complessiva. L’API usata non espone un ID persistente per ogni evento.

## Recording Assistant

| Prova | Riscontro |
| --- | --- |
| Preparazione | Su «MIDI 01» armamento e monitor sono stati attivati e disattivati con rilettura. Con la sola «MIDI 01» armata, il tentativo di registrare su «MIDI 02» è stato respinto con `armed_tracks_changed` prima dell’avvio |
| Registrazione in ciclo | Sulla sola «MIDI 01», ciclo 29–30. Artist ha mantenuto la registrazione attiva alle posizioni successive `29.3.2.43`, `29.1.3.44`, `29.3.4.83`, `29.2.1.49`. Arresto confermato |
| Registrazione simultanea | Lasciata selezionata e disarmata «Audio 01», il bridge ha armato «MIDI 01» e «MIDI 02» per ID. Il banco ha restituito i due ingressi dedicati CubaseMCP Notes 1 e 2. Registrazione avviata a `32.1.1.0`, ancora attiva a `32.3.1.34`, poi arrestata. La prova verifica lo stato della presa su entrambi i destinatari. La verifica musicale delle note è descritta nel [collaudo 0.6](VERIFICA_0.6.md) |
| Posizioni di punch | A trasporto fermo i comandi di localizzazione hanno riportato il cursore a `29.1.1.0` per Punch In e a `30.1.1.0` per Punch Out |
| Meter e clip | Durante la riproduzione di Ring05, «Audio 01» ha restituito −∞, −11,9 e −20,6 dB. Il flag Clip valeva zero in tutte e tre le osservazioni. Ogni risposta comprende l’istante dell’ultimo aggiornamento ricevuto |

Prima di una presa, `recording_state` permette di rileggere l’intero banco registrabile, fino a 16 tracce incluse quelle nascoste. `recording_start` richiede l’elenco esatto degli ID armati, la posizione di avvio, i locatori, lo stato del ciclo, il formato temporale e la conferma esplicita. `transport_stop` arresta la presa. La 0.7 localizza i punti di punch. L’abilitazione del punch automatico, la scelta delle take, il comping, la scrittura simultanea di curve su più canali e l’editing dei singoli punti di automazione restano fuori dal perimetro verificato.

## Consegna e stato finale

La copia del progetto è stata salvata con la modalità Arranger disattivata, il trasporto fermo, il ciclo spento, il cursore a `1.1.1.0` e i locatori a 22–25. Tutte e cinque le tracce registrabili risultavano disarmate e con monitor spento. Sui due canali di prova Read era acceso e Write spento.

La suite ha superato 61 test xUnit e 166 controlli di integrazione con l’eseguibile Native AOT, bridge attivo e client Codex. Il catalogo contiene 49 strumenti MCP. Il client ha negoziato la revisione 2025-11-25. [Comandi per riprodurre il collaudo](../README.md#riprodurre-il-collaudo)

| Artefatto locale | Dato di verifica |
| --- | --- |
| `artifacts/0.7.0/win-x64/CubaseMCP.exe` | 2.478.592 byte, SHA-256 `0471BD585CBA4AF6D7DDFC40E6080DBCB553F7C3B400E3B13514C5B1D1AE07E4` |
| `CubaseMCP_Bridge.js`, sorgente e copia installata | SHA-256 `3823CF09D24106F1C2A2B626BD0F4A04B3994B9CCF693535944D6DF846EE473B` |
| `artifacts/0.7.0/letture-artist.json` | Risposte bridge per le quattro curve, marker, catena, editing, registrazione e meter |
| `artifacts/CubaseMCP-0.2-session/CubaseMCP 0.7 - Arrangement.cpr` | Copia salvata nel progetto di collaudo accanto ai media audio necessari |

Il bridge usa i binding e i comandi nativi di Steinberg. La disponibilità di un comando viene interrogata nel progetto attivo. [API MIDI Remote](https://steinbergmedia.github.io/midiremote_api_doc/codedoc_api_reference/) · [Command binding](https://steinbergmedia.github.io/midiremote_api_doc/examples/commandbindings/)
