# Matrice delle capacità

Il livello di prova distingue **Documentata**, **Implementata** e **Collaudata**, indicando il contesto della prova. Le vie di accesso sono **Implementabile tramite API native**, **Implementabile tramite comandi**, **Implementabile tramite MIDI** e **Implementabile tramite UI Automation**. **Sperimentale** indica un'ipotesi da collaudare. **Non supportata** indica una funzione esclusa nel perimetro specificato.

| Capacità | Via o stato | Risultato e limite della verifica |
| --- | --- | --- |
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
| Punch, marker, tempo track e metrica | Binding o comandi candidati | Da verificare per singola operazione |
| Identità persistente del progetto, colori, cartelle, routing, template e salvataggio via MCP | Sperimentale, comandi e oggetti host | La 0.3 identifica l’attivazione della pagina MIDI Remote e il canale selezionato. L’identità persistente del progetto resta sconosciuta |
| Banco MixConsole | Banco MIDI Remote, collaudato su Artist 16.0.5 | Sette canali osservati. Selezione riletta per tracce, canale FX, Stereo In e Stereo Out |
| Fader, pan, mute, solo ed EQ | Binding del canale selezionato, collaudati su Artist 16.0.5 | Quattro bande EQ con attivazione, tipo, guadagno, frequenza e Q. Scrittura e lettura dal canale audio |
| Channel strip | Slot nativi e banchi parametri, collaudati su Artist 16.0.5 | Controlli dei processori caricati in gate, compressor, tools, saturator e limiter. Nomi e valori dipendono dal modulo |
| Send FX | Slot di mandata MIDI Remote, collaudati su Artist 16.0.5 | Attivazione, livello e pre/post verificati sulla mandata 1 verso il canale FX. Destinazione configurata in Cubase |
| Meter canale | Callback MIDI Remote, collaudati su Artist 16.0.5 | Valori normalizzati, testo della DAW e tempo di campionamento. Osservati silenzio, segnale e clip disattivato. [Misure e limiti](VERIFICA_0.4.md) |
| Armamento e monitor | Oggetti MIDI Remote documentati | Controllo fuori dal catalogo MixConsole della 0.4 |
| Identità dei plugin | MIDI Remote e DirectAccess, collaudati su Artist 16.0.5 | MonoDelay in insert, cinque istanze strip e HALion Sonic nello slot strumento. Distinzione tra posizione vuota e indisponibile |
| Parametri VST | DirectAccess, collaudata su Artist 16.0.5 | Paginazione, valori normalizzati e formattati, modifica e ripristino. Riletti Mix, Threshold e S1 Pan. [Misure e limiti](VERIFICA_0.5.md) |
| Note e composizione multitraccia | WinMM e trasporto MIDI Remote, collaudati su Artist 16.0.5 | Due parti registrate simultaneamente. La riproduzione a tracce disarmate ha restituito tutte le 40 note attese. [Misure e limiti](VERIFICA_0.6.md) |
| Scale, progressioni e pattern | Sequencer C# | Quattro scale diatoniche, triadi per grado, basso, arpeggio, melodia e batteria su griglia di sedicesimi. Accordi e basso collaudati in Artist |
| Routing e armamento delle tracce MIDI | Banco MIDI Remote e DirectAccess, collaudati su Artist 16.0.5 | Riletti i due ingressi, l’uscita comune, i canali 1 e 2 e lo stato di armamento. Impostazione individuale del routing sulla traccia selezionata |
| CC, pitch bend e voice leading | Da valutare | Il formato dello spartito 0.6 descrive eventi di nota |
| Lettura/modifica note esistenti, punti di automazione e timeline | Sperimentale | Nessuna garanzia di accesso arbitrario ai dati delle parti |
| Chord Track/Pads, Scale Assistant, Arranger, editing audio, take e comping | Sperimentale, comandi candidati | Verificare la singola funzione in Artist e la possibilità di osservare l'esito |
| Automation Read/Write, curve e registrazione multi/loop | Sperimentale, MIDI e comandi candidati | Conferma per registrare e protezione delle automazioni esistenti |
| Snapshot selettivi, confronto, ripristino e workflow | Sperimentale | Dipendono da identità persistente e read-back delle capacità scoperte |
| Mixing, mastering, loudness, true peak, FFT e analisi adattiva | Sperimentale | Accesso alle misure di SuperVision da provare. Audio Probe richiede approvazione |
| UI Automation | Ultima via da valutare | Nessuna azione qualificata per questa via nella 0.1 |
| Accesso CPR, audio offline, esportazione MIDI intermedia | Non supportata | Esclusioni del progetto |

I verbali riportano ambiente, operazioni e osservazioni lette dalla DAW. [Collaudo 0.3](VERIFICA_0.3.md) · [Collaudo 0.2](CUBASE_INTEGRATION.md) · [Command binding](https://steinbergmedia.github.io/midiremote_api_doc/examples/commandbindings/) · [DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/) · [WinMM input](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midiingetdevcapsw) · [WinMM output](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midioutgetdevcapsw)
