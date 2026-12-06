# Matrice delle capacità

Il livello di prova distingue **Documentata**, **Implementata** e **Collaudata**, indicando il contesto della prova. Le vie di accesso sono **Implementabile tramite API native**, **Implementabile tramite comandi**, **Implementabile tramite MIDI** e **Implementabile tramite UI Automation**. **Sperimentale** indica un'ipotesi da collaudare. **Non supportata** indica una funzione esclusa nel perimetro specificato.

| Capacità | Via o stato | Risultato e limite della verifica |
| --- | --- | --- |
| Distribuzione e sessione di produzione 1.0 | Native AOT Windows x64, MCP STDIO, WinMM e Cubase Artist 16.0.5 | Binario estratto dallo ZIP, presa e ritorno MIDI, editing reversibile, automazione, conflitto e recupero del workflow, confronto di mastering, interruzioni del client e prova di carico. [Misure e perimetro](VERIFICA_1.0.md) |
| server_info | Implementata, collaudata in Codex | Identità e versione, architettura x64, NativeAOT e revisione MCP della richiesta |
| system_info | Implementata, collaudata in Codex | 24 processori logici visibili. CPUID espone SSE4.2, AVX2 e AVX-512F. Il profilo di compilazione AOT espone SSE4.2 al codice gestito |
| diagnostics | Implementata, collaudata in Codex | Scansione WinMM e handshake. La scansione parziale è coperta da test controllato |
| midi_list_devices | API native, collaudata in Codex | Nel collaudo 0.6 Windows ha esposto 9 ingressi e 10 uscite, comprese le due porte del bridge e le tre porte musicali. Conteggi verificati da un secondo processo |
| cubase_status | Implementata, collaudata da Codex su Artist 16.0.5 | Identità dell’host e capacità aggiornate a ogni sonda. Identità del progetto sconosciuta |
| MIDI Remote ES5 e disponibilità delle API | API native, collaudata su Artist 16.0.5 | Pagina Bridge attiva. Oggetti di trasporto e MixConsole, metodi per i command binding e DirectAccess presenti |
| DirectAccess sul canale selezionato | API native, collaudata su Artist 16.0.5 | Nel progetto vuoto la radice risulta illeggibile. Con Audio 01 selezionata riescono lettura della radice e query sul conteggio dei parametri |
| Handshake SysEx e recupero | MIDI, collaudata su Artist 16.0.5 | Due porte, sfida correlata, versione wire e host. La chiusura del progetto causa timeout. La riapertura ripristina la verifica nella stessa sessione MCP |
| Heartbeat periodico e frammentazione | Da valutare per messaggi futuri | La 0.2 usa sonde su richiesta e un frame per direzione |
| Play, stop e registrazione | Binding dei valori di trasporto, collaudati su Artist 16.0.5 | Confermati riproduzione, avanzamento del cursore, registrazione su «MIDI 01» e arresto |
| Ciclo, metronomo e BPM | Valori del trasporto e display del tempo, collaudati su Artist 16.0.5 | Ciclo e metronomo attivati e disattivati. Tempo fisso riletto a 124 e 120 BPM. Il server accetta 20–360 BPM |
| Cursore e locatori | Display temporale primario, collaudato su Artist 16.0.5 | Tre posizioni impostate e rilette a trasporto fermo nel formato «Misure e movimenti» |
| Elenco, navigazione e selezione tracce | Banco MixConsole e selezione canale, collaudati su Artist 16.0.5 | Finestra di otto canali visibili. Selezione per ID, cambio e ripristino del banco con controllo degli ID |
| Creazione MIDI e audio mono | Command binding e rilettura del banco, collaudati su Artist 16.0.5 | «Audio 02» verificata direttamente. «MIDI 02» verificata con ricevuta dopo conferma nel dialogo nativo. Richiede uno slot libero |
| Abilitazione automatica di punch, tempo track e metrica | Binding o comandi candidati | La 0.7 verifica le posizioni di punch e i marker di ciclo. La 1.2 verifica su copie distinte i cambi di tempo e metrica inseriti in Artist. L'abilitazione automatica resta da qualificare. [Mappe verificate](VERIFICA_1.2_ESTENSIONI.md#tempo-e-metrica) |
| Identità persistente del progetto, colori, cartelle, routing, template e salvataggio via MCP | Sperimentale, comandi e oggetti host | La 0.3 identifica l’attivazione della pagina MIDI Remote e il canale selezionato. L’identità persistente del progetto resta sconosciuta |
| Banco MixConsole | Banco MIDI Remote, collaudato su Artist 16.0.5 | Sette canali osservati. Selezione riletta per tracce, canale FX, Stereo In e Stereo Out |
| Fader, pan, mute, solo ed EQ | Binding del canale selezionato, collaudati su Artist 16.0.5 | Quattro bande EQ con attivazione, tipo, guadagno, frequenza e Q. Scrittura e lettura dal canale audio |
| Channel strip | Slot nativi e banchi parametri, collaudati su Artist 16.0.5 | Controlli dei processori caricati in gate, compressor, tools, saturator e limiter. Nomi e valori dipendono dal modulo |
| Send FX | Slot di mandata MIDI Remote, collaudati su Artist 16.0.5 | Attivazione, livello e pre/post verificati sulla mandata 1 verso il canale FX. Destinazione configurata in Cubase |
| Meter canale | Callback MIDI Remote, collaudati su Artist 16.0.5 | Valori normalizzati, testo della DAW e tempo di campionamento. Osservati silenzio, segnale e clip disattivato. [Misure e limiti](VERIFICA_0.4.md) |
| Armamento e monitor | Banco MIDI Remote, collaudato su Artist 16.0.5 | Il Recording Assistant modifica i flag per ID a trasporto fermo e rilegge il banco. Verificato con due tracce MIDI mentre era selezionato un canale audio |
| Identità dei plugin | MIDI Remote e DirectAccess, collaudati su Artist 16.0.5 | MonoDelay in insert, cinque istanze strip e HALion Sonic nello slot strumento. Distinzione tra posizione vuota e indisponibile |
| Parametri VST | DirectAccess, collaudata su Artist 16.0.5 | Paginazione, valori normalizzati e formattati, modifica e ripristino. Riletti Mix, Threshold e S1 Pan. [Misure e limiti](VERIFICA_0.5.md) |
| Note e composizione multitraccia | WinMM e trasporto MIDI Remote, collaudati su Artist 16.0.5 | Due parti registrate simultaneamente. La riproduzione a tracce disarmate ha restituito tutte le 40 note attese. [Misure e limiti](VERIFICA_0.6.md) |
| Scale, progressioni e pattern | Sequencer C# | Quattro scale diatoniche, triadi per grado, basso, arpeggio, melodia e batteria su griglia di sedicesimi. Accordi e basso collaudati in Artist |
| Routing e armamento delle tracce MIDI | Banco MIDI Remote e DirectAccess, collaudati su Artist 16.0.5 | Riletti i due ingressi, l’uscita comune, i canali 1 e 2 e lo stato di armamento. Impostazione individuale del routing sulla traccia selezionata |
| CC, pitch bend e voice leading | Da valutare | Il formato dello spartito 0.6 descrive eventi di nota |
| Lettura/modifica note esistenti, punti di automazione e timeline | Sperimentale | Nessuna garanzia di accesso arbitrario ai dati delle parti |
| Chord Track/Pads, Scale Assistant, elaborazione audio, selezione delle take e comping | Sperimentale, comandi candidati | Richiedono verifica della singola funzione e del relativo riscontro in Artist |
| Automation Read/Write e curve | Binding MIDI Remote, touch, feedback e DirectAccess | Volume, panorama, livello di una mandata FX e Feedback di MonoDelay collaudati su Artist 16.0.5. Le curve richiedono conferma, canale, binding e intervallo musicale. La successiva riproduzione legge i valori con Write spento |
| Sezioni e catena Arranger | Marker di ciclo, comandi nativi e cursore | Inserimento del marker e richiamo indipendente della sezione. Osservato il salto della catena A → B. Nel progetto di collaudo il comando MIDI Remote di trigger numerato risultava indisponibile |
| Editing degli eventi selezionati | Comandi Edit e locatori di Cubase | Duplicazione, spostamento al cursore e divisione. Riletti i bordi dell’oggetto risultante, con la finestra Progetto attiva |
| Recording Assistant | Banco MIDI Remote e trasporto, collaudati su Artist 16.0.5 | Armamento, monitor, stato dei meter, controllo degli ID della presa, registrazione in ciclo e localizzazione dei punti di punch. [Risultati e limiti](VERIFICA_0.7.md) |
| Snapshot selettivi e confronto A/B | Server C#, MIDI Remote e DirectAccess, collaudati su Artist 16.0.5 | Dodici valori su quattro tracce. Fader, pan, mute, solo, EQ, strip, mandata, parametro VST, routing MIDI, armamento e monitor. Ripristino per chiavi o dell’intera selezione acquisita |
| Pianificazione, esecuzione e recupero | Giornale locale, comandi condizionali e verifica indipendente | Un conflitto al secondo passo ha bloccato l’esecuzione. Il rollback ha ripristinato il primo parametro e conservato la modifica esterna al secondo. [Misure e limiti](VERIFICA_0.8.md) |
| Gain staging e bilanciamento | Callback MixConsole e workflow reversibili | Livelli campionati, stato clip e rilettura dei fader su Artist 16.0.5 |
| Mastering, loudness e true peak | DirectAccess sul modulo Loudness di SuperVision | Integrated in LUFS, True Peak in dBTP, Short-Term, Momentary e Range secondo unità e disponibilità. Acquisizioni A/B e pianificazione sul bus. [Prove e limiti](VERIFICA_0.9.md) |
| FFT, correlazione numerica e telemetria audio sincronizzata ai campioni | Da qualificare | Il preset verificato espone il modulo Correlation e la sua impostazione di smoothing. Per un flusso continuo di misure ulteriori resta aperta la valutazione di Audio Probe |
| UI Automation | Ultima via da valutare | Nessuna azione qualificata per questa via nella 0.1 |
| Accesso CPR, audio offline, esportazione MIDI intermedia | Non supportata | Esclusioni del progetto |

I verbali riportano ambiente, operazioni e osservazioni lette dalla DAW. [Collaudo 0.3](VERIFICA_0.3.md) · [Collaudo 0.2](CUBASE_INTEGRATION.md) · [Command binding](https://steinbergmedia.github.io/midiremote_api_doc/examples/commandbindings/) · [DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/) · [WinMM input](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midiingetdevcapsw) · [WinMM output](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midioutgetdevcapsw)

## Sviluppo 1.1 · Discovery e associazione · 30 novembre 2026

| Capacità | Via e livello di prova | Riscontro e copertura |
| --- | --- | --- |
| `project_discover` | Implementata e collaudata con l'EXE Native AOT e Artist 16.0.5. Handshake MIDI Remote e lettura di `transport_state` con bridge 0.8.0. | Host, versione, capacità e contesto letti nelle due copie. Con l'hub aperto e i progetti chiusi, timeout con campi indisponibili. L'edizione è stata osservata nella finestra di Cubase. [Verbale](VERIFICA_1.1_DISCOVERY.md) |
| `project_associate` e protezione della ripresa | Implementate nel server e collaudate nella stessa sessione STDIO con ricevuta, conferma assistita e riserva DAW. | A associato, attivazione di B con nome e ID di traccia uguali, associazione invalidata, `workflow_recover` rifiutato. A riaperto richiede conferma. Dopo ricarica dello script Artist la vecchia ricevuta è stata rifiutata. Zero comandi di modifica nella prova con trasporto simulato. [Verbale](VERIFICA_1.1_DISCOVERY.md) |
| Identità persistente del progetto | Non supportata dal percorso qualificato. Fonti esaminate: dichiarazioni MIDI Remote installate, handshake e risposta del bridge in Artist. | Le attivazioni distinguono i passaggi osservati in questa prova. Il client che richiede un'identità persistente rimane in osservazione, con ripresa automatica bloccata. [Piano e fonti](PIANO_1.1.md) |

## Sviluppo 1.1 · Inventario e timeline · 30 novembre 2026

| Capacità | Fonte e accesso | Prova e limite |
| --- | --- | --- |
| Inventario multibanco | Implementato con zone fisse MIDI Remote del bridge 0.9.0. ID da `getUniqueIDString` e titoli da `mOnTitleChange`. | Su Artist 16.0.5, 33 canali tracce e 34 MixConsole su cinque pagine per vista. Verificati omonimi, selezione e banco corrente conservati, interruzioni per rinomina o selezione cambiata. Limite di 64 con sentinella. [Verbale](VERIFICA_1.1_INVENTARIO.md) |
| Visibilità e copertura 0.8.0 | Confronto fra zone MIDI Remote, pannelli Visibilità del Progetto e della MixConsole e letture storiche del banco corrente. | «Viola» è rimasta esposta anche quando nascosta sullo schermo. Il bridge stabile consente il solo banco corrente e dà esito parziale. [Prove in Artist](VERIFICA_1.1_INVENTARIO.md) |
| Bordi di parti ed eventi selezionati | Percorso assistito collaudato con riga info, command binding «Locators to Selection» e display primario dei locatori. | Evento audio singolo, selezione vuota, estensione aggregata e due parti MIDI coincidenti su tracce diverse. L'ID osservato indica il canale selezionato. Enumerazione, identità della parte, traccia di appartenenza e note interne restano indisponibili per questa via. [Verbale timeline](VERIFICA_1.1_INVENTARIO.md) |

## Sviluppo 1.1 · Copia, salvataggio e recupero · 30 novembre 2026

| Capacità | Fonte e accesso | Prova e limite |
| --- | --- | --- |
| Copia con le risorse audio | «File → Backup del progetto…» in Artist 16.0.5. Scelta della cartella e conferma delle opzioni in dialoghi nativi. | Due WAV esterni sono stati inclusi interi, con SHA-256 uguali alle sorgenti. Alla riapertura isolata il Pool riportava due file in uso e zero esterni. Copertura verificata per audio su file. [Verbale e percorsi](VERIFICA_1.1_RECUPERO.md) |
| Salvataggio della copia | «File → Salva» sul CPR già nominato. Confronto indipendente della riga info dopo il riavvio di Artist. | Bersaglio spostato dalla misura 1 alla 6, controllo alla misura 1 e durate confermate. Il catalogo MCP corrente non espone il salvataggio. [Procedura assistita](VERIFICA_1.1_RECUPERO.md) |
| Recupero dopo la riapertura | Apertura per percorso completo, Pool, riga info e meter della MixConsole. | La copia ha riprodotto i due eventi con le sorgenti isolate. Riaperto l'originale, sono stati riletti entrambi gli intervalli iniziali e verificato il digest del CPR. La ripresa di un workflow resta soggetta alla nuova associazione. [Prova di recupero](VERIFICA_1.1_RECUPERO.md) · [Associazione](VERIFICA_1.1_DISCOVERY.md) |

## Sviluppo 1.1 · Verifica di chiusura e rischi 1.2 · 30 novembre 2026

| Capacità | Fonte e accesso | Esito su Artist 16.0.5 con bridge installato 0.8.0 |
| --- | --- | --- |
| Protezione della ripresa | Due copie omonime, giornale 1.0, discovery e associazione nella stessa connessione STDIO. | Il runner verifica esplicitamente la perdita dell'identità dichiarata su B, all'Hub e su A riaperto. Entrambe le riprese sono state rifiutate. Digest dei CPR e del giornale verificati. [Prova di chiusura](VERIFICA_1.1_CHIUSURA.md#due-copie-con-lo-stesso-nome) |
| Lettura delle note | Editor elenco per singola parte e ritorno MIDI tramite `midi_readback`. | 24 note di accordi e 16 di basso, 40/40 riprodotte e confrontate. L'attribuzione a una parte richiede la selezione in Artist. [Confronto MIDI](VERIFICA_1.1_CHIUSURA.md#note-e-parti-midi) |
| Creazione di una parte | Strumento Disegno, riga info e `editing_selection`. | Parte vuota creata su «MIDI 01» dalle misure 13 a 15, bordi confermati dopo la riapertura. Creazione e selezione assistite, accesso MCP alle singole parti indisponibile. [Prova della parte](VERIFICA_1.1_CHIUSURA.md#note-e-parti-midi) |
| Strumento, routing e preset | Inspector, rack Media, editor VST, `vst_slots` e `vst_parameter_read`. | HALion Sonic caricato con istanza indisponibile. Due istanze Retrologue distinte e leggibili. Caricamento assistito di «Basic Saw Bass» su nuova traccia e conferma del preset nell'editor. Caricamento generico via MCP da dimostrare. [Prove con i due strumenti](VERIFICA_1.1_CHIUSURA.md#strumenti-routing-e-preset) |
| Salvataggio via MCP | Catalogo e richiesta `project_save` all'EXE Native AOT con la copia modificata. | Strumento sconosciuto (`-32602`), digest invariato. «File → Salva» in Artist e riapertura hanno verificato la persistenza della parte. Il binding per il salvataggio resta da provare. [Prova del salvataggio](VERIFICA_1.1_CHIUSURA.md#salvataggio-via-mcp) |

## Sviluppo 1.2 · Cattura passiva · 30 novembre 2026

| Capacità | Fonte e accesso | Prova e limite |
| --- | --- | --- |
| Cattura MIDI con Play e Stop in Artist | `midi_capture_playback`, ingresso WinMM «CubaseMCP Playback», posizione e routing letti dal bridge installato 0.8.0. | In sessione associata su Artist 16.0.5, 40/40 note verificate a 120 BPM in 4/4. Origine osservata nel pre-roll e trasporto lasciato all'operatore. L'identità della parte richiede l'editor. [Verbale](VERIFICA_1.2_CATTURA.md) |
| Confronto nota per nota | Spartito in tick e coppie Note On/Off temporizzate dal driver. Diagnostica condivisa con `midi_readback`. | Alterando solo l'atteso, individuate le 16 velocity del basso e confermate le 24 note di accordi. Casi ambigui e messaggi spaiati coperti da xUnit. [Contratto del confronto](VERIFICA_1.2_CATTURA.md#come-leggere-il-confronto) |

## Sviluppo 1.2 · Revisione di una nota · 30 novembre 2026

| Capacità | Fonte e accesso | Prova su Artist 16.0.5 |
| --- | --- | --- |
| Realizzare due parti e identificare il basso | Copia e incolla nella finestra Progetto, selezione per traccia e riga info. | Entrambe le parti hanno bordi 17–23. Dopo aver annullato la selezione multipla, l'Editor elenco di «MIDI 02» ha mostrato le sole 16 note di basso sul canale 2. Controllati anche i bordi della parte esterna 13–15. [Selezione e revisione](VERIFICA_1.2_REVISIONE.md#realizzazione-in-artist) |
| Correggere una velocity e verificare il resto della frase | Editing assistito nell'Editor elenco. Cattura passiva su «CubaseMCP Playback» con il bridge installato 0.8.0. | Do2 a `18.1.1.2` da 104 a 96, altre 39 note confermate. La riproduzione dopo il salvataggio e la riapertura ha confermato la correzione. La frase originale alle misure 6–9 ha conservato il primo Do a 104. [Quattro riproduzioni misurate](VERIFICA_1.2_REVISIONE.md#risultati-delle-catture) |

## Sviluppo 1.2 · Routing e ascolto della frase rivista · 30 novembre 2026

| Capacità | Fonte e accesso | Riscontro su Artist 16.0.5 |
| --- | --- | --- |
| Assegnare le voci a strumenti con preset | Media, tracce strumento, Inspector ed editor VST in Artist. Letture MCP con `vst_slots` e `vst_parameter_read`. | «House Piano Chords» nello slot 1 di HALion Sonic e «Basic Saw Bass» in Retrologue. Su queste due istanze risolti 3.537 e 420 parametri. Dopo il cambio di canale il precedente bersaglio è stato rifiutato. [Routing e istanze](VERIFICA_1.2_AUDIO.md#routing-e-preset) |
| Verificare l'audio delle voci separate e insieme | Mute e meter dei due strumenti in MixConsole, `mixconsole_meters` su Stereo Out e ascolto del musicista. | Segnale sul canale della voce attiva e sull'uscita in entrambi i passaggi isolati. Entrambi i canali attivi nel passaggio congiunto, picco trattenuto di −1,7 su Stereo Out. Il musicista ha confermato tutti e tre gli ascolti. [Misure](VERIFICA_1.2_AUDIO.md#tre-riproduzioni-in-mixconsole) |
| Ripristinare e verificare il percorso MIDI | Riassegnazione delle parti alle due tracce MIDI nella finestra Progetto. Catture passive prima e dopo dal ritorno «CubaseMCP Playback». | 24 note di accordi sul canale 1 e 16 di basso sul 2, velocity esatte. Scarti massimi tra le due riproduzioni di 4,43 ms sull'attacco e 3 ms sulla durata. [Confronto diretto](VERIFICA_1.2_AUDIO.md#ritorno-midi) |

## Sviluppo 1.2 · Cambi di tempo, metrica e automazioni · 30 novembre 2026

| Capacità | Fonte e accesso | Riscontro su Artist 16.0.5 |
| --- | --- | --- |
| Cambio a gradino da 120 a 90 BPM in 4/4 | Traccia Tempo in Artist, BPM e cursore da MIDI Remote, attacchi WinMM | Cambio alla misura 20 e primo quarto successivo di 664 ms. 40 attacchi e 40 rilasci. [Posizioni e tempi](VERIFICA_1.2_ESTENSIONI.md#tempo-e-metrica) |
| Cambio da 4/4 a 3/4 a 120 BPM | Traccia Metrica in Artist, cursore da MIDI Remote e attacchi WinMM | Cambio alla misura 20, quarto di 500 ms e Do2 successivo a 21.2. Confronto assistito con la mappa. [Posizioni e tempi](VERIFICA_1.2_ESTENSIONI.md#tempo-e-metrica) |
| Marker e automazione di volume | Marker di ciclo nativo, binding di volume e panorama di Audio 02, riproduzioni con Read attivo e Write spento | Richiamo 13–15 → 18–20. Dodici aggiornamenti di volume entro l'intervallo. Quattordici campioni di rilettura per parametro, panorama sempre al centro. [Curva e controllo](VERIFICA_1.2_ESTENSIONI.md#marker-e-curva-di-volume) |
| Espressione MIDI in riproduzione | Editor dei tasti ed Editor elenco per la parte, WinMM su «CubaseMCP Playback» per canale, ordine, valori e tempi relativi | Solo sul canale 2, due pitch bend a +2048 e 0 e 23 messaggi CC1 nella frase. Rampa osservata da 31 a 97 per due punti di corsia a 32 e 97. La cattura dei messaggi è qualificata nel client di collaudo. [Confronto con la corsia](VERIFICA_1.2_ESTENSIONI.md#espressione-midi) |

## Sviluppo 1.2 · Frase rivista dopo la riapertura · 30 novembre 2026

Il responsabile del progetto ha approvato la chiusura della 1.2 nel perimetro assistito descritto dalle prove su Artist. [Decisione e limiti](DECISIONS.md#chiusura-della-milestone-12-nel-perimetro-assistito)

| Capacità | Fonte e accesso | Riscontro su Artist 16.0.5 |
| --- | --- | --- |
| Recuperare la frase dopo il salvataggio | Backup e «File → Salva» in Artist, apertura dal percorso completo, nuova discovery e associazione, cattura passiva a 120 BPM | Locatori 17–23 ripristinati. Le due parti selezionate separatamente hanno gli stessi bordi di sei misure. Confronto prima/dopo di 40/40 note, primo Do2 a 96, zero attacchi o rilasci spaiati. [Progetto e catture](VERIFICA_1.2_CHIUSURA.md#salvataggio-identità-e-prove-ripetibili) |
| Recuperare routing, preset e media sulla workstation | Banco MIDI Remote e DirectAccess, Inspector ed editor VST per i nomi dei preset, Pool e meter per il WAV | Confermati i canali MIDI 1 e 2 sul ritorno, «House Piano Chords» e «Basic Saw Bass» nelle due istanze. Ring05.wav in uso dalla cartella Audio della copia, zero esterni e segnale su Audio 01. [Riscontri dopo la riapertura](VERIFICA_1.2_CHIUSURA.md#confronto-dopo-la-riapertura) |

## Sviluppo 1.3 · Documento musicale · 30 novembre 2026

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Leggere, scrivere e validare una revisione musicale | Schema JSON v1, metadati generati .NET, comando locale Native AOT per la lettura | Round-trip di entrambe le revisioni. Verificati identità, mappe, riferimenti, intervalli semiaperti e rifiuto della versione sconosciuta. [Contratto e test](VERIFICA_1.3_DOCUMENTO.md#contratto-della-versione-1) |
| Confrontare la frase rivista nota per nota | Spartito 0.6, righe degli editor e bordi delle parti in Artist, due catture passive 1.2 incorporate nel corpus xUnit | Due parti 17–23, 24 note di accordi e 16 di basso in entrambe le revisioni. Un solo campo diverso, velocity di `bass-01` da 104 a 96. [Fonti e misure](VERIFICA_1.3_DOCUMENTO.md#come-si-ricostruiscono-le-revisioni) |

## Sviluppo 1.3 · Intervalli, scale e accordi · 1° dicembre 2026

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Misurare intervalli e trasporre preservando lo spelling | Lettera, alterazione e ottava nel dominio C#. Comando locale Native AOT con tonica di arrivo facoltativa | Tutte le 128 altezze MIDI, ritorno esatto nei casi ammessi, errori ai limiti del registro. Do diesis e Re bemolle mantengono grafie distinte a MIDI 61. [Convenzioni e casi](VERIFICA_1.3_TEORIA.md#risultati-offline) |
| Costruire e identificare triadi e settime | Sei profili condivisi con il compilatore, pila di terze scritte, basso effettivo e confronto con la scala dichiarata | Qualità e bassi verificati su 168 disposizioni di settima. Provati rivolti di triade, raddoppi e accordi cromatici. Verificate sull'EXE le minori armonica e melodica e il trasporto del V7 in terzo rivolto. [Test e comando](VERIFICA_1.3_TEORIA.md#ripetere-la-prova) |

## Sviluppo 1.3 · Tonalità e progressione · 1° dicembre 2026

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Interpretare una finestra del documento | Comando locale Native AOT su note, parti e mappe del documento v1. Ogni lettura cita eventi, basso e posizione metrica | 40 ID nelle due revisioni, 20 gruppi e quattro accordi nelle misure 18–21. Identificati I–IV–V–I e il ritorno Sol → Do. Stessi gradi in Re e stesso rapporto al riordino degli eventi. [Evidenze per misura](VERIFICA_1.3_ARMONIA.md) |
| Stimare la tonalità ed esplicitare letture alternative | Sei profili su dodici toniche, confronto delle classi e dei bassi. Spelling degli accordi dedotto dal MIDI | A tonalità omessa Do maggiore precede le alternative. L'estratto Do–Mi conserva più tonalità e accordi compatibili, con i membri mancanti espliciti. [Controprove](VERIFICA_1.3_ARMONIA.md#controprove) |

## Sviluppo 1.3 · Conduzione delle voci e contrappunto · 1° dicembre 2026

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Confrontare disposizioni con basso e registri vincolati | Documento v1 con voci identificate, richiesta locale Native AOT e pesi stilistici espliciti | Su Am → Fa/La la prima disposizione conserva due note e muove Mi4 di un semitono. La seconda muove le voci superiori di 5 e 8 semitoni. Basso identico per evento, altezza e tempi. Provata anche l'incompatibilità dei registri. [Risultati e vincoli](VERIFICA_1.3_VOCI.md) |
| Descrivere i moti e valutare le quinte parallele | Coppie di eventi collegate per identità di voce, fatti musicali e costo per profilo | Do–Sol → Re–La produce una quinta parallela con penalità 12 oppure 0. Do–Mi → Do–Fa produce moto obliquo. Nel corpus Artist gli ID delle triadi rendono esplicita l'ambiguità delle linee interne. [Profili e controprove](VERIFICA_1.3_VOCI.md#vincoli-e-controprove) |

## Sviluppo 1.3 · Analisi via MCP e confronto in Artist · 1° dicembre 2026

| Capacità | Fonte e modalità di accesso | Prova effettuata |
| --- | --- | --- |
| Analizzare una frase e confrontare disposizioni da Codex a Cubase chiuso | Documento v1 in linea, due strumenti MCP di sola lettura, EXE Native AOT estratto e client Codex con profilo temporaneo | I–IV–V–I alle misure 18–21 con i 40 ID originali, lettura ambigua di Do–Mi, costi 3 e 17 con basso vincolato. Ripetibilità e diagnostica verificate sui due protocolli. [Contratto ed esempi](VERIFICA_1.3_MCP.md) |
| Interpretare finestre su mappe esplicite | Tick del documento, segmenti a BPM costante per la durata e metrica attiva per ogni gruppo | Un quarto a 90 BPM dura 666,7 ms. Provati una finestra a cavallo del cambio di tempo e il passaggio da 20.3 a 21.1 in 3/4. [Mappe e riscontri storici](VERIFICA_1.3_MCP.md) |
| Confrontare analisi e riproduzione della copia rivista | Percorso confermato in Artist, nuova associazione del bridge 0.8.0, cattura passiva, riga info ed Editor elenco | 40/40 note corrispondenti al documento, entrambe le parti da misura 17 a 23, 24 note di triadi sul canale 1. [Prova su Artist 16.0.5](VERIFICA_1.3_MCP.md#confronto-in-cubase-artist-1605) |

## Milestone 1.4 · Composizione verificata a Cubase chiuso · 1° dicembre 2026

Il responsabile del progetto ha approvato le capacità e le prove offline riportate nella tabella. [Decisione di chiusura](DECISIONS.md#chiusura-della-milestone-14-a-cubase-chiuso)

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Variare il ritmo di due battute e identificare le modifiche per evento | Documento musicale v1 e coppie di ID con spostamento in tick. Il comando locale `--vary-rhythm` sull'EXE Native AOT Windows x64 restituisce la nuova revisione e le differenze | A Cubase chiuso, la revisione generata coincide con gli otto eventi attesi. Due attacchi e quattro durate modificati, fine al tick 3840 (4000 ms). Otto casi xUnit dedicati superati, inclusi ripetibilità e rifiuto atomico delle coppie invalide. [Partitura, criteri e comandi di verifica](PIANO_1.4.md#ripetere-il-collaudo-offline) |
| Assemblare proposta e risposta e risalire al motivo da ogni nota | Due revisioni del documento v1, comando locale `--assemble-phrase` sull'EXE Native AOT, riferimenti per ID e revisione | Con xUnit e con l'EXE a Cubase chiuso, verificati 16 eventi su quattro battute e 16 riferimenti alle otto note del motivo. Risposta da 3840 a 7680 tick. Confrontate per ID le otto note della proposta dopo una modifica ritmica della risposta. [Partitura e collaudo](PIANO_1.4.md#secondo-incremento--proposta-e-risposta) |
| Comporre da un brief con registro, forma e accenti | Brief strutturato, scala diatonica e variazione ritmica in memoria. Il comando locale `--compose-brief` restituisce documento v1 e differenze rispetto al tema per ID | A Cubase chiuso, xUnit verifica 16 note in Re dorico, accento spostato nella sequenza, ripresa esatta e retrogrado. L'EXE Native AOT riproduce lo stesso rapporto e rifiuta il Si3 della seconda battuta quando il registro termina a La3. [Brief, partitura e prove](PIANO_1.4.md#terzo-incremento--curva-in-re) |
| Richiedere la frase e confrontare revisioni da Codex | MCP `music_compose_phrase` e `music_compare_revisions`, documenti v1 in linea, confronto per ID | Su STDIO a entrambi i protocolli e dal client Codex, motivo e variante coincidono con gli attesi. Due attacchi e quattro durate modificati. Confronto completo con le 72 definizioni della 1.3. [Collaudo](VERIFICA_1.4_MCP.md) |
| Leggere l'anteprima MIDI della frase | MCP `music_preview_midi`, proiezione in memoria con voce e parte, tempi assoluti in tick | Dall'EXE Native AOT estratto e dal client Codex, ricostruite le 16 note della frase di proposta e risposta e le 16 di *Curva in Re*, a Cubase chiuso. [Eventi e comandi](VERIFICA_1.4_MCP.md) |

## Milestone 1.5 · Arrangiamento in quattro sezioni · 2 dicembre 2026

Il responsabile del progetto ha approvato le capacità verificate nel collaudo offline del 1° dicembre. [Decisione di chiusura](DECISIONS.md#chiusura-della-milestone-15-a-cubase-chiuso)

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Orchestrare un motivo su melodia, basso e pad | Motivo v1 e regola ritmica della 1.4, comando locale `--arrange-theme` sull'EXE Native AOT Windows x64 | A Cubase chiuso, xUnit ha ricostruito per ID 176 note su 32 battute, 8 parti e 3 canali. Verificate 128 origini melodiche e durata di 64 secondi. [Partitura e criteri](PIANO_1.5.md#primo-incremento--dal-motivo-a-quattro-sezioni) |
| Modificare la velocity entro il perimetro consentito | ID di evento risolto a voce e posizione nella parte, richiesta locale applicata a una nuova revisione in memoria | Sei velocity del pad da 60 a 68 nelle battute 23–24. La richiesta mista con il basso bloccato viene rifiutata per intero. Eseguiti xUnit e controprova sul binario nativo. [Ripetere la verifica](PIANO_1.5.md#ripetere-la-generazione-e-la-revisione) |
| Preparare la ripresa nella battuta 24 | Partitura di transizione applicata a r2 con `--arrange-theme … --transition`. Lettura via `music_compare_revisions` e `music_preview_midi` | xUnit e Native AOT a Cubase chiuso confermano Do–Re–Sol al basso, rilascio della triade al tick 45600 e ingresso del Do al tick 46080. Le 128 note melodiche e le rispettive origini coincidono con r2. [Partitura e collaudo](PIANO_1.5.md#secondo-incremento--transizione-alla-ripresa) |
| Cambiare la densità del basso nella ripresa | Arrangiamento r3 e richiesta per ID, comando locale `--revise-density`, confronto MCP e origini in `densityOrigins` | xUnit ha verificato due rimozioni e quattro aggiunte nelle battute 29–30, i blocchi di voce e sezione e le origini. Due esecuzioni Native AOT dalla r3 salvata hanno prodotto r4 identiche con 180 note. [Partitura e collaudo](PIANO_1.5.md#terzo-incremento--densità-del-basso-nella-ripresa) |
| Leggere da Codex forma, ruoli, differenze e anteprima MIDI multitraccia | `music_arrange_theme` restituisce le sezioni e il documento v1 per `music_compare_revisions` e `music_preview_midi` | A Cubase chiuso, da Codex sull’EXE Native AOT estratto, verificate quattro sezioni, tre ruoli su tre canali, i sei ID del basso e tutti gli eventi di r3 e r4. Confrontate le 75 definizioni della 1.4 su entrambi i protocolli. [Collaudo](VERIFICA_1.5_MCP.md) |

## Sviluppo 1.6 · Misura di finestre stereo · 3 dicembre 2026

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Misurare i livelli per canale e confrontare due passaggi | Campioni sintetici stereo in memoria, analisi interna .NET richiamata da xUnit. Il rapporto JSON identifica fonte, frequenza, intervallo in frame, unità e disponibilità | A 1 kHz su 48 kHz, entrambi i canali perdono 6,0206 dB di picco e RMS. Cresta 3,0103 dB e correlazione +1 in A e B. Verificati ripetibilità, silenzio, indisponibilità di LUFS e dBTP e rifiuto dei delta per finestre incompatibili. [Criteri e comando xUnit](PIANO_1.6.md#collaudo-offline-del-3-dicembre-2026) |
| Leggere da Codex il rapporto audio A/B | `audio_compare_samples` analizza due finestre stereo fornite dal client, con fonte dichiarata e campioni a fondo scala unitario | Sull’EXE Native AOT estratto, Codex ha ripetuto il caso a 1 kHz, il silenzio e il rifiuto dei delta a frequenze diverse. Le 76 definizioni della 1.5 coincidono sui due protocolli, con il nuovo strumento in posizione 77. [Rapporti e catalogo](VERIFICA_1.6_MCP.md) |
| Confrontare due acquisizioni di loudness sullo stesso passaggio | Record Ring05 salvati da SuperVision via DirectAccess, modulo Loudness su Stereo Out, insert 15 post-fader documentato nel verbale 0.9. Lettura offline con la logica di `mastering_compare` | Su 16.000 ms da 1.1.1.0, entrambi i display hanno registrato 34 variazioni su 49 letture. B − A vale −3,5 LU per il loudness integrato e −3,60 dB per il true peak. Verificato il rifiuto di finestre diverse e display fermi anche con attività del meter MixConsole. [Acquisizioni e collaudo](PIANO_1.6.md#secondo-incremento--confronto-delle-acquisizioni-ring05) |

| Capacità | Fonte e modalità di accesso | Prova in Artist 16.0.5 |
| --- | --- | --- |
| Realizzare la ripresa di r4 e valutare una modifica reversibile del mix | 42 note dal documento r4, registrazione MIDI confermata e ritorno indipendente. Preset nell’Inspector, strumenti via DirectAccess, fader del basso e meter di Stereo Out via MixConsole | Verificate 42/42 note. Due ascolti delle battute 25–32 a 0,00 e −3,62 dB sul basso. Il musicista riferisce una differenza poco evidente. Rollback e rilettura di 0,00 dB anche dopo la riapertura del CPR. [Verbale](VERIFICA_1.6_ASCOLTO.md) |

## Milestone 1.7 · Production Blueprint offline · 3 dicembre 2026

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Verificare un piano di produzione prima di aprire la DAW | Comando locale `--preflight-blueprint`, partitura identificata da ID, revisione e SHA-256, parti e autorizzazioni per fase | Su r4 Native AOT risolve le 42 note della ripresa, segnala la registrazione in attesa e blocca la verifica dipendente. Con l’approvazione simulata valida le tre fasi. xUnit copre anche cicli, risorse sconosciute e piano o partitura modificati. [Contratto e riproduzione](PIANO_1.7.md) |
| Riprendere una simulazione dal checkpoint | `--run-blueprint-offline`, ricevute per fase su disco tramite `StudioStore`, identità del run e impronta del Blueprint | Su r4, dopo `preview` e `record` un nuovo processo esegue solo `verify`. Una successiva ripresa esegue zero fasi. I contatori xUnit confermano una sola esecuzione di ogni fase completata. [Prova su Native AOT e xUnit](PIANO_1.7.md#secondo-incremento--ripresa-dal-checkpoint) |
| Riprendere dopo conflitto, disconnessione o cancellazione | Ricevute di r4 su disco, confronto degli eventi attesi, pipe locale e token di cancellazione del comando | Cinque casi xUnit verificano le fasi eseguite e le ricevute conservate, anche quando il client perde la risposta di una presa già salvata. Provata la cancellazione via Ctrl+Break sull’EXE Native AOT. [Casi di recupero](PIANO_1.7.md#terzo-incremento--recupero-dopo-uninterruzione) |
| Validare e riprendere il Blueprint da Codex | `production_validate` e `production_run_offline`, partitura r4 in linea e archivio locale condiviso tra due processi Native AOT | Il secondo client ha ripreso dalla sola `verify`. Una chiamata successiva ha eseguito zero fasi. Le 77 definizioni della 1.6 coincidono sui due protocolli, con i due nuovi strumenti in coda. [Collaudo MCP](PIANO_1.7.md#quarto-incremento--workflow-via-mcp) |

## Milestone 1.8 · AI Creative Composer · 3 dicembre 2026

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Armonizzare in due modi la melodia di un brief | `--harmonize-brief` usa il brief melodico, i gradi ordinati, il registro e il grado finale. Riporta per ogni triade durata e ID delle note melodiche corrispondenti | Su *Curva in Re*, xUnit verifica le due progressioni e la conservazione di tutti i 16 eventi del tema. Native AOT restituisce due rapporti identici in esecuzioni successive e `music_preview_midi` legge 28 eventi per partitura. [Brief e collaudo](PIANO_1.8.md) |
| Rivedere l’accordo di una sola battuta in una proposta | `--revise-harmony` applica al rapporto archiviato una richiesta vincolata al documento, alla revisione, alla battuta e al grado | Su *Curva in Re*, «aperta» r2 sostituisce Sol maggiore con Do maggiore in battuta 2. xUnit conferma le 16 note melodiche, le altre tre battute e l’intera proposta «tonica» r1. Il confronto su Native AOT rileva tre sole altezze modificate. [Revisione e collaudo](PIANO_1.8.md#secondo-incremento--revisione-di-una-battuta) |
| Confrontare due armonizzazioni con una rubrica tecnica | `--compare-harmonizations` misura gli eventi delle due partiture e li confronta con la melodia e i vincoli del brief | Su «tonica» r1 e «aperta» r2 xUnit verifica 16 note melodiche identiche per proposta, copertura dell’81,25% e del 43,75% e movimento di 12 e 48 semitoni. La preferenza resta all’ascolto. [Criteri e risultati](PIANO_1.8.md#terzo-incremento--rubrica-tecnica) |
| Comporre, rivedere e confrontare le proposte da Codex | `music_harmonize_brief`, `music_revise_harmony` e `music_compare_harmonizations` scambiano brief, partiture e revisione in linea | Sul binario Native AOT Codex ottiene per «tonica» r1 e «aperta» r2 la rubrica dei comandi locali. Verificate tutte le 79 definizioni MCP precedenti su entrambi i protocolli, con i tre strumenti in coda. [Collaudo del workflow](PIANO_1.8.md#quarto-incremento--workflow-creativo-via-mcp) |

## Milestone 1.9 · Integrated Production Preview · 3 dicembre 2026

| Capacità | Fonte e modalità di accesso | Prova offline |
| --- | --- | --- |
| Preparare l’anteprima di una produzione in modalità Assistant | `--preview-production` legge il Musical Document v1 e il Blueprint, verifica l’impronta e prepara gli eventi delle fasi di anteprima convalidate | Su Native AOT l’intro di *Neon Dreams* dà 62 note su tre canali in 17,455 s previsti. Due avvii producono lo stesso rapporto. Registrazione e rilettura restano in attesa. [Partitura, stati e collaudo](PIANO_1.9.md) |
| Verificare un’estensione in modalità Co-Composer | `--preview-production` con `--co-compose` confronta la proposta con parti, voci, eventi e mappe dell’intro originale, poi valida il Blueprint della proposta | Su *Neon Dreams* r2, xUnit verifica 62 eventi identici nelle battute 1–8 e 304 nuovi nelle battute 9–32. Native AOT rifiuta la proposta se cambia la velocity della prima nota del pad. [Partitura e prove](PIANO_1.9.md#secondo-incremento--neon-dreams-a-32-battute) |
| Completare la forma di *Neon Dreams* in modalità Autonomous Composer | `--preview-production` con `--autonomous neon-dreams` legge la r2 e il suo Blueprint, compone le 80 battute successive e restituisce partitura, forma, Blueprint r3 e anteprima | xUnit verifica le otto sezioni, i 366 eventi originali e le prime 32 battute. Su Native AOT la partitura r3 riletta con il suo Blueprint restituisce gli stessi 1.462 eventi fino alla fine della battuta 112. [Forma e collaudo](PIANO_1.9.md#terzo-incremento--neon-dreams-a-112-battute) |
| Usare le tre modalità di anteprima dal client MCP | `production_preview` accetta la modalità, la partitura e il Blueprint in linea. Co-Composer richiede anche la partitura originale | Codex su Native AOT ha verificato le 8, 32 e 112 battute di *Neon Dreams* e riletto i 1.462 eventi della r3. Gli 82 strumenti della 1.8 conservano definizione e ordine sui due protocolli. [Risultati e riproduzione](PIANO_1.9.md#quarto-incremento--anteprima-via-mcp) |

## Sviluppo 2.0 · AI Music Intelligence & Production Engine

| Capacità | Fonte e modalità di accesso | Prova effettuata |
| --- | --- | --- |
| Rivedere il lead del tema B preservando basso e forma | Il comando locale `--preview-production` con `--revise neon-dreams-theme-b` riceve la r3 e il suo Blueprint. Il confronto per ID riporta i campi prima e dopo | xUnit e l’EXE Native AOT verificano 48 eventi modificati nelle battute 25–40 e 1.414 identici, comprese tutte le 366 note del basso. L’anteprima della r4 riletta dal nuovo Blueprint coincide con quella prodotta dalla revisione. [Prova e comandi](PIANO_2.0.md) |
| Rivedere il tema B e confrontare r3 e r4 da Codex | `production_revise_theme_b` riceve partitura e Blueprint r3 in linea. `music_compare_revisions` ricalcola il confronto sulle due partiture e `production_preview` rilegge la r4 | Su Native AOT Codex ha verificato tutti i 1.462 eventi per ID, con 48 modifiche alla velocity e 24 note trasposte di un’ottava. Un Blueprint di un’altra revisione e una seconda applicazione alla r4 producono un errore. [Collaudo MCP](PIANO_2.0.md#confronto-r3-e-r4-da-codex) |
| Preparare le destinazioni MIDI di una presa | Titolo della copia in Artist, contesto da `project_discover`, inventario del banco, due letture dei target, porte WinMM e trasporto. `--check-production-routing` verifica il routing delle voci della fase di registrazione | Su «Ascolto ripresa 1.6» pad e basso corrispondono a MIDI 01 e MIDI 02. Lead e arpeggiatore non hanno un target e mancano le porte 3 e 4. La copia è a 120 BPM, la r4 a 110. Il preflight ha bloccato l’intera presa. [Verbale in Artist e prove xUnit](PIANO_2.0.md#terzo-incremento--destinazioni-midi-in-artist) |
| Configurare e ritrovare le quattro destinazioni MIDI di *Neon Dreams* r4 | Porte in loopMIDI, creazione tracce e tempo via MCP, routing nell’Inspector e rilettura dal bridge. Verifica del CPR riaperto con MCP su STDIO e CLI Native AOT | Su «Neon Dreams r4 - Routing» entrambe le letture hanno restituito `prepared` a 110 BPM. Quattro ingressi dedicati, quattro ID di traccia e uscita comune `CubaseMCP Playback`. Trasporto fermo e nove tracce disarmate alla verifica finale. [Collaudo dopo la riapertura](PIANO_2.0.md#quarto-incremento--routing-delle-quattro-voci) |
| Registrare le quattro voci dalla partitura r4 e confrontare il playback | Blueprint e partitura compilati a 480 PPQ, banco e trasporto riletti dal bridge, invio sulle quattro porte dedicate e cattura WinMM su `CubaseMCP Playback` | Nel nuovo progetto «Neon Dreams r4» il confronto ha individuato una durata fuori tolleranza. Dopo la correzione in Artist, 1.462 note su 1.462 verificate a 110 BPM. Scarti massimi di 24,70 ms sugli attacchi e 26,45 ms sulle durate. [Presa, scarti misurati e ripetizione del playback](PIANO_2.0.md#quinto-incremento--presa-midi-di-neon-dreams-r4) |
| Assegnare quattro timbri e ascoltare *Neon Dreams* r4 | Preset dal pannello Media di Artist, istanze da `vst_slots`, fader e meter da MixConsole | Quattro istanze di Retrologue con segnale su ciascuna traccia e sul bus Stereo Out durante il collaudo r4. [Timbri, ascolto e misure](PIANO_2.0.md#sesto-incremento--ascolto-synthwave-di-neon-dreams-r4) |
| Scrivere il basso di *Neon Dreams* r5 nel registro scelto | Altezze nella partitura, anteprima MIDI Native AOT, Editor elenco e linea info in Artist | xUnit confronta tutte le 1.462 note con la r4. L’Editor elenco mostra La2 sul primo attacco e la parte indica trasposizione zero. [Riscontro sul registro](PIANO_2.0.md#registro-scritto-del-basso-nella-r5) |
| Rivedere e confrontare all’ascolto una frase di otto battute | Timing del lead r5 dall’Editor elenco, ritorno WinMM per la presa selettiva r6, due esportazioni di Stereo Out in Artist | Tutti i 24 attacchi del lead r5 sono entro un tick dalla partitura. Il ritorno conferma 48 note su 48 della r6. xUnit verifica le 1.414 note protette, incluse tutte le 366 del basso. [Prova e ascolti](PIANO_2.0.md#settimo-incremento--otto-battute-del-tema-b) |
| Eseguire la 2.0.0 estratta e misurare l’anteprima di 112 battute | ZIP con manifesto SHA-256, server Native AOT su STDIO, contatori di processo Windows e client Codex | 84 strumenti su entrambi i protocolli, 32 anteprime r6 per serie a riposo e durante il playback in Artist. [Verbale e impronte](VERIFICA_2.0.md) |
| Misurare il mixdown completo di Stereo Out | Esportazione assistita dalla copia r6 in Artist. Misuratore di laboratorio C# sul WAV stereo float a 44,1 kHz | 248,727 s inclusa la coda, −16,088 LUFS integrati e massimo stimato di −3,235 dBTP. [Sorgente, punto della catena e finestra](VERIFICA_2.0.md#misura-di-stereo-out-sulla-r6) |
