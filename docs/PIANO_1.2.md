# Piano di sviluppo 1.2 · Deep MIDI & Audio Integration

**Piano del 30 novembre 2026.** Il musicista deve poter realizzare su una copia di progetto una frase di accordi e basso, ascoltarla, chiedere la correzione di una sola nota e ritrovare la versione corretta dopo la riapertura. La prova passa se la nota cambia come richiesto, il resto della frase conserva il contenuto atteso e per ogni operazione è indicato chi la esegue e come verificarla. Il punto di partenza è la 1.1 chiusa nel perimetro assistito, collaudata su Artist 16.0.5 al commit `53c1206`. [Decisione](DECISIONS.md#chiusura-della-milestone-11-nel-perimetro-assistito) · [Visione 2.0, § 11](VISION_2.0.md)

## Evidenze da cui partire

| Operazione | Risultato già ottenuto su Artist | Conseguenza per la 1.2 |
| --- | --- | --- |
| Riconoscere il progetto e le tracce | A e B omonimi avevano un ID di canale uguale. Cambio di attivazione, Hub e riapertura hanno invalidato l'associazione. Lo 0.8.0 espone il banco corrente. Nella prova con lo 0.9.0 sono stati letti 33 canali tracce e 34 MixConsole. | Il musicista verifica il percorso. Acquisire ricevuta, contesto e ID correnti a ogni nuova attivazione. Registrare la copertura effettiva del banco. [Discovery](VERIFICA_1.1_DISCOVERY.md) · [Inventario](VERIFICA_1.1_INVENTARIO.md) |
| Verificare note e parti | Su due parti l'Editor elenco mostrava 24 note di accordi e 16 di basso. Sul ritorno MIDI sono state verificate 40/40 note. Due parti coincidenti hanno restituito gli stessi bordi. | Usare l'editor per attribuire gli eventi a una parte e il ritorno per misurare la frase suonata. Tenere separati i bordi della parte e gli attacchi delle note. [Note e parti](VERIFICA_1.1_CHIUSURA.md#note-e-parti-midi) |
| Caricare il suono | «Basic Saw Bass» è stato caricato in Artist. MCP ha distinto le due istanze Retrologue. Su Classic House Stabs ha letto HALion Sonic caricato, con istanza e conteggio parametri nulli. | Partire da un template con routing noto. Confermare preset e destinazione in Artist, leggere lo slot e i parametri effettivamente disponibili. [Strumenti e preset](VERIFICA_1.1_CHIUSURA.md#strumenti-routing-e-preset) |
| Salvare e recuperare | La candidata ha rifiutato `project_save` con `-32602`. «File → Salva» ha conservato una parte vuota dalle misure 13 a 15. Il backup ha riaperto due WAV con le sorgenti isolate. | Usare il salvataggio nativo e verificare il contenuto riaperto. Le librerie gestite dai plug-in richiedono un controllo distinto dai file del Pool. [Salvataggio](VERIFICA_1.1_CHIUSURA.md#salvataggio-via-mcp) · [Recupero](VERIFICA_1.1_RECUPERO.md) |

## Incrementi e criteri per procedere

### 1. Verificare la frase di riferimento senza registrare

**Completato il 30 novembre 2026.** La candidata Native AOT ha verificato 40/40 note in sessione associata usando il bridge installato 0.8.0 e il playback avviato da Artist. La prova con spartito di controllo ha localizzato tutte le 16 velocity discordanti del basso. [Verbale e procedura](VERIFICA_1.2_CATTURA.md)

Preparare la candidata in una directory 1.2 con `CUBASEMCP_STATE_DIR` separata. Usare il bridge installato 0.8.0. Su una copia del progetto MIDI del collaudo, annotare percorso, attivazione, ID delle due tracce, banco registrabile completo, porte, armamento, monitor, locatori e cursore. Partire da 4/4 a 120 BPM fissi, con ingressi «CubaseMCP Notes 1» e «CubaseMCP Notes 2» e uscita «CubaseMCP Playback» sui rispettivi canali 1 e 2. La frase comincia a misura 6 e dura quattro misure. [Configurazione e spartito](VERIFICA_0.6.md)

Il primo sviluppo è un confronto ripetibile fra note attese e osservate che indichi **quale evento differisce** per canale, altezza, velocity, attacco o durata. Riusare il confronto e i limiti di dettaglio di `NoteReadback`. Conservare l'esito aggregato storico. Provare una nota mancante, una in più, una velocity errata e due voci simultanee. Sul progetto noto il confronto deve ritrovare 24 + 16 note, zero attacchi o rilasci spaiati e scarti entro la tolleranza dichiarata per quella lettura (60 ms a 120 BPM). [Confronto esistente](../src/CubaseMCP/Midi/NoteReadback.cs) · [Test del sequencer](../tests/CubaseMCP.UnitTests/ComposerTests.cs)

La 1.1 protegge la sessione associata anche dalle chiamate che muovono il trasporto. Oggi `midi_readback` posiziona il cursore, avvia e arresta Artist. Qualificare una cattura passiva con playback avviato dal musicista, verificando l'origine temporale durante il pre-roll. Interrompere se contesto, tempo, routing o origine sono incerti. Se questa via non è affidabile, consegnare il confronto locale delle acquisizioni e la verifica assistita nell'Editor elenco. Conservare il blocco delle scritture e della ripresa anche al cambio su B omonimo. [Trasporto del sequencer](../src/CubaseMCP/Midi/ComposerSession.cs) · [Contratto di protezione](VERIFICA_1.1_DISCOVERY.md)

### 2. Realizzare la frase e correggere una nota

**Completato il 30 novembre 2026.** Nella copia «Frase rivista» le due nuove parti vanno dalla misura 17 alla 23. L'Editor elenco e due riproduzioni della versione corretta, di cui una dopo la riapertura, confermano il primo Do del basso a velocity 96. Il confronto con la cattura iniziale ha verificato le altre 39 note. Anche la frase originale nella stessa copia ha superato il controllo 40/40. [Verbale e procedura](VERIFICA_1.2_REVISIONE.md)

Su una nuova zona libera della copia, il musicista identifica le due tracce e verifica lo spazio per il pre-roll e l'arresto. Realizzare la frase nel progetto, con presa MIDI solo dopo conferma esplicita sul bersaglio e sulla finestra. Nel percorso assistito sono disponibili la registrazione nativa e il Disegno nell'editor di Artist. Acquisire la prima versione e i bordi delle due parti. Per la revisione proposta cambiare solo la velocity del primo Do del basso da 104 a 96, poi rileggere la singola parte e riprodurre entrambe le voci.

**Accettazione.** Una sola differenza voluta fra le due versioni, tutte le 24 note degli accordi e le altre 15 del basso confermate. Verificare anche la posizione e la durata delle parti e un oggetto di controllo fuori dalla zona. Ripetere la selezione con parti sovrapposte su tracce diverse. Se l'oggetto è ambiguo, fermare l'editing e farlo identificare nella finestra Progetto. Un eventuale comando per creare o modificare una parte richiede una prova indipendente del bersaglio e dell'effetto. [Editing selezionato](VERIFICA_0.7.md) · [Limiti della timeline](VERIFICA_1.1_INVENTARIO.md)

### 3. Verificare routing, strumenti e audio della frase

**Completato il 30 novembre 2026.** Nella copia della frase rivista, Artist ha riprodotto gli accordi con «House Piano Chords» e il basso con «Basic Saw Bass». Il musicista ha sentito le due voci separate e insieme. I meter dei due strumenti e di Stereo Out hanno confermato il percorso. Dopo il ritorno delle parti su «MIDI 01» e «MIDI 02», la cattura ha confermato tutte le 40 note rispetto alla versione rivista prima dell'ascolto. [Verbale, progetti e procedura](VERIFICA_1.2_AUDIO.md)

Distinguere due passaggi di riproduzione. Nel primo verificare le note dalla porta MIDI di ritorno. Nel secondo il musicista collega le voci agli strumenti del template e conferma ingresso, canale, destinazione e preset nell'Inspector e nell'editor VST. Annotare i due routing. Usare Retrologue con «Basic Saw Bass» e HALion Sonic con «House Piano Chords» quando disponibili. Leggere con `vst_slots` il canale selezionato e con `vst_parameter_read` un parametro dell'istanza risolta. Cambiare selezione per verificare il rifiuto del vecchio bersaglio.

**Accettazione.** Ascoltare ciascuna voce e verificare segnale sul relativo canale e sull'uscita in MixConsole, poi riprodurre le due voci insieme. Documentare da dove proviene il nome del preset e l'eventuale indisponibilità dell'istanza. Dopo il ripristino del routing MIDI, verificare di nuovo le note. Il caricamento generico via MCP rimane un esperimento distinto dal percorso tramite template. [Prova delle istanze](VERIFICA_1.1_CHIUSURA.md#strumenti-routing-e-preset) · [Meter e riproduzione](VERIFICA_0.4.md)

### 4. Qualificare tempo, metrica e automazioni

**Completato il 30 novembre 2026.** Alla misura 20, due copie indipendenti hanno riprodotto il cambio a 90 BPM e il passaggio a 3/4. Su una terza copia sono stati verificati il richiamo del marker 18–20 e la rilettura della curva di volume di Audio 02 con il panorama al centro. Sulla quarta, il ritorno MIDI ha confermato i due pitch bend del basso e la rampa CC1 con uno scarto iniziale di un'unità. Il confronto a tempo fisso ha ritrovato 40/40 note. [Misure, limiti e procedura](VERIFICA_1.2_ESTENSIONI.md)

Usare una copia separata per ogni variazione che alteri il riferimento temporale. Partire dal caso fisso già verificato e qualificare le estensioni singolarmente.

| Esperimento | Misura e decisione |
| --- | --- |
| Cambio di tempo e di metrica | Inserire in Artist prima un cambio da 120 a 90 BPM in 4/4, poi in una prova distinta un passaggio da 4/4 a 3/4. Confrontare le posizioni prima e dopo il cambio con le tracce Tempo e Metrica e gli attacchi in riproduzione. Fino a una conversione verificata, il confronto temporale automatico resta limitato a 4/4 e tempo fisso. |
| Marker e automazione | Richiamare un marker di ciclo e confrontarne i bordi. Su un parametro con binding univoco, acquisire una breve curva autorizzata. Rileggerla in riproduzione con Write spento e Read attivo. Verificare l'intervallo e un parametro di controllo. [Prove precedenti](VERIFICA_0.7.md) |
| Espressione MIDI | Su una sola voce preparare in Artist una sequenza nota di CC1 e pitch bend. Confrontare canale, ordine, valori e posizione con la corsia MIDI. Qualificare separatamente la cattura di questi messaggi e riportare i dati che la porta rende osservabili. |

Per ciascuna estensione registrare la via utilizzabile e il limite osservato nella matrice. Se il riscontro è insufficiente, consegnare l'esito sperimentale. La prova della frase rimane ripetibile a tempo fisso.

### 5. Salvare, riaprire e decidere la chiusura

**Completato il 30 novembre 2026.** Artist ha salvato e riaperto dal percorso completo la copia «Frase verificata». Dopo una nuova associazione, la riproduzione ha confermato 40/40 note rispetto alla cattura prima del salvataggio, con il primo Do2 del basso a velocity 96. Riletti i bordi 17–23, le due assegnazioni MIDI e i preset nei rispettivi editor. Il Pool ha risolto il WAV locale e Audio 01 ha mostrato segnale in riproduzione. Il responsabile del progetto ha approvato la chiusura nel perimetro assistito verificato. [Decisione](DECISIONS.md#chiusura-della-milestone-12-nel-perimetro-assistito) · [Verbale](VERIFICA_1.2_CHIUSURA.md)

Sul percorso verificato il musicista salva la copia nominata con «File → Salva», chiude e riapre dal percorso completo. Eseguire nuova discovery e nuova associazione. Rileggere la nota corretta, gli accordi di controllo, i bordi delle parti, il routing e il preset. Riprodurre la frase e controllare il Pool per i media usati. Verificare anche l'integrità della sorgente. In caso di timeout o dialogo inatteso fermarsi e ispezionare lo stato prima di un altro invio. Un futuro binding MCP di salvataggio richiederebbe un collaudo dedicato con copia modificata, dialoghi e riapertura. Il percorso pianificato usa il bridge installato. [Prova di recupero](VERIFICA_1.1_RECUPERO.md)

## Consegna della 1.2

- **Criterio musicale.** Consegnare un verbale della frase multitraccia realizzata, rivista, ascoltata e riaperta. Affiancare atteso, osservato e fonte per ciascun passaggio. Per ogni capacità indicare percorso automatico o assistito, gesto richiesto, effetto osservabile e limite. Se una funzione essenziale manca anche per via assistita, sottoporre la riduzione del perimetro al responsabile.
- **Protezione.** Provare cambio progetto, cambio selezione, cancellazione e perdita del bridge prima e dopo l'invio. Un bersaglio ambiguo deve produrre zero comandi di modifica. Dopo un invio senza esito, conservare lo stato sconosciuto fino alla riconciliazione. Una scrittura sul controllo o una presa duplicata bloccano la chiusura. [Test di associazione](../tests/CubaseMCP.Tests/ProjectAssociationCheck.cs)
- **Compatibilità.** Sviluppare dal commit che registra la chiusura sul ramo di sviluppo. Usare copie di lavoro, stato e pacchetti sotto `artifacts/1.2/`. Confrontare il catalogo con le 66 definizioni stabili su entrambe le revisioni MCP e con le tre aggiunte 1.1. Registrare separatamente build Release con XML, xUnit, trasporto simulato, EXE Native AOT estratto, client Codex e collaudo in Artist. I riferimenti storici della 1.1 sono 101 test xUnit e 202 verifiche d'integrazione sul progetto provato. Verificare tag e digest di ZIP ed EXE 1.0.0 contro il verbale stabile. [Baseline stabile](VERIFICA_1.0.md) · [Matrice da aggiornare a ogni collaudo](CAPABILITIES.md)
