# Architettura 0.1

Codex avvia CubaseMCP come processo figlio. Una pipe trasporta le richieste, una seconda le risposte e STDERR i log. L'EXE comprende trasporto, sessione MCP, registro strumenti, diagnostica ed enumeratore WinMM.

```text
Codex ── STDIN ──> lettore di righe UTF-8 ──> sessione JSON-RPC/MCP
                                                  │
                                            registro strumenti
                                             │            │
                                         diagnostica   catalogo MIDI
                                                           │
                                                       winmm.dll
Codex <── STDOUT ── risposta JSON + LF
```

Il lettore impone un limite in byte prima del parsing. La sessione interpreta envelope, ID, notifiche, revisione e parametri. Il registro associa ogni nome allo schema e al comportamento. La scansione delle periferiche può proseguire mentre il lettore riceve ping e cancellazioni. Un solo writer serializza le risposte, che possono arrivare in ordine diverso dalle richieste. Il processo chiude il lavoro pendente su EOF.

La diagnostica deriva le capacità CPU dalla macchina in esecuzione, verifica la parte WinMM mediante enumerazione e riporta esplicitamente lo stato del bridge. Il catalogo MIDI espone una scansione di input e output. Gli errori per periferica conservano direzione, indice e codice MMRESULT. Una lista vuota è un possibile risultato normale di WinMM.

## Evoluzione

La 0.2 introdurrà le porte Control In, Control Out e Notes, un bridge ES5 incorporato e un protocollo di correlazione con versione, conferma, timeout e read-back. Prima del disegno definitivo occorre misurare i limiti dei messaggi nel percorso completo e verificare il supporto SysEx. DirectAccess opera nel contesto di una mapping page attiva. I riferimenti runtime richiedono nuova discovery dopo un cambio di contesto. [DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/)

I futuri controller Project, Transport, MixConsole, VST, MIDI, Music, Automation, Recording, Snapshot e Workflow utilizzeranno le capacità scoperte. Gli snapshot copriranno i soli parametri leggibili e ripristinabili. La misurazione del segnale audio richiede una sorgente di campioni o misure verificata.
