# Matrice delle capacità

Il livello di prova distingue **Documentata**, **Implementata** e **Collaudata**, indicando il contesto della prova. Le vie di accesso sono **Implementabile tramite API native**, **Implementabile tramite comandi**, **Implementabile tramite MIDI** e **Implementabile tramite UI Automation**. **Sperimentale** indica un'ipotesi da collaudare. **Non supportata** indica una funzione esclusa nel perimetro specificato.

| Capacità | Via o stato | Risultato e limite della verifica |
| --- | --- | --- |
| server_info | Implementata, collaudata in Codex | Identità 0.2.0, architettura x64, NativeAOT e revisione MCP della richiesta |
| system_info | Implementata, collaudata in Codex | 24 processori logici visibili. CPUID espone SSE4.2, AVX2 e AVX-512F. Il profilo di compilazione AOT espone SSE4.2 al codice gestito |
| diagnostics | Implementata, collaudata in Codex | Scansione WinMM e handshake. La scansione parziale è coperta da test controllato |
| midi_list_devices | API native, collaudata in Codex | 6 ingressi e 7 uscite con le due porte virtuali del bridge, conteggi verificati da un secondo processo |
| cubase_status | Implementata, collaudata da Codex su Artist 16.0.5 | Identità dell’host e capacità aggiornate a ogni sonda. Identità del progetto sconosciuta |
| MIDI Remote ES5 e disponibilità delle API | API native, collaudata su Artist 16.0.5 | Pagina Bridge attiva. Oggetti di trasporto e MixConsole, metodi per i command binding e DirectAccess presenti |
| DirectAccess sul canale selezionato | API native, collaudata su Artist 16.0.5 | Nel progetto vuoto la radice risulta illeggibile. Con Audio 01 selezionata riescono lettura della radice e query sul conteggio dei parametri |
| Handshake SysEx e recupero | MIDI, collaudata su Artist 16.0.5 | Due porte, sfida correlata, versione wire e host. La chiusura del progetto causa timeout. La riapertura ripristina la verifica nella stessa sessione MCP |
| Heartbeat periodico e frammentazione | Da valutare per messaggi futuri | La 0.2 usa sonde su richiesta e un frame per direzione |
| Stato trasporto, play, stop, record, cycle, BPM, locator, punch, marker e tempo track | Binding nativi o comandi candidati | Verificare separatamente ogni comando, scrittura e read-back |
| Identità progetto, tracce, colori, cartelle, routing, template e salvataggio | Sperimentale, comandi e oggetti host | L'installazione del programma non identifica progetto, edizione o selezione attiva |
| Volume, pan, mute, solo, armamento, monitor, EQ, strip, send e meter | Accesso MIDI Remote documentato per gli oggetti esposti | Validare per tipo di canale, unità, range, pre/post fader e visibilità |
| Plugin, slot, parametri e unità | DirectAccess documentata | Discovery per singolo slot e istanza, preset e GUI da verificare |
| Note, CC, pitch bend, pattern e composizione multitraccia | Implementabile tramite MIDI, registrazione da verificare | Misurare timing e rilascio note, verificare il contenuto registrato |
| Scale, accordi, voice leading, ritmo, arrangiamento algoritmico | Implementabile in C# | Fase 0.6, destinazione del risultato nel progetto Cubase |
| Lettura/modifica note esistenti, punti di automazione e timeline | Sperimentale | Nessuna garanzia di accesso arbitrario ai dati delle parti |
| Chord Track/Pads, Scale Assistant, Arranger, editing audio, take e comping | Sperimentale, comandi candidati | Verificare la singola funzione in Artist e la possibilità di osservare l'esito |
| Automation Read/Write, curve e registrazione multi/loop | Sperimentale, MIDI e comandi candidati | Conferma per registrare e protezione delle automazioni esistenti |
| Snapshot selettivi, confronto, ripristino e workflow | Sperimentale | Dipendono da identità persistente e read-back delle capacità scoperte |
| Mixing, mastering, loudness, true peak, FFT e analisi adattiva | Sperimentale | Accesso alle misure di SuperVision da provare. Audio Probe richiede approvazione |
| UI Automation | Ultima via da valutare | Nessuna azione qualificata per questa via nella 0.1 |
| Accesso CPR, audio offline, esportazione MIDI intermedia | Non supportata | Esclusioni del progetto |

Il verbale riporta ambiente, condizioni, tempi e percorso completo attraverso il client MCP. [Collaudo 0.2](CUBASE_INTEGRATION.md) · [WinMM input](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midiingetdevcapsw) · [WinMM output](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midioutgetdevcapsw) · [DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/)
