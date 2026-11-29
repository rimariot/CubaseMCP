# Architettura 0.2

Codex avvia CubaseMCP come processo figlio. Una pipe trasporta le richieste, una seconda le risposte e STDERR i log. L’EXE comprende la sessione MCP, il catalogo e il trasporto MIDI WinMM, la sonda di stato e la risorsa ES5 che Cubase carica tramite MIDI Remote.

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

## Bridge MIDI Remote

`cubase_status`, `diagnostics` e il comando locale `--probe` usano la stessa sonda. Il server apre per nome le due porte di controllo. Invia una richiesta SysEx su Control In e valida la risposta su Control Out. La sonda serializza le interrogazioni dello stesso processo e riapre le porte a ogni richiesta. Il numero della periferica WinMM è valido solo per la scansione corrente. [Protocollo MIDI](MIDI_PROTOCOL.md)

Il bridge collega DirectAccess al canale selezionato. Attiva l’accesso con la mapping page e legge la radice e il conteggio dei parametri nel callback di idle. Il server riceve una fotografia di ciò che il bridge ha potuto osservare durante la singola richiesta. L’identità persistente del progetto resta sconosciuta. [DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/)

## Evoluzione

I futuri controller Project, Transport, MixConsole, VST, MIDI, Music, Automation, Recording, Snapshot e Workflow utilizzeranno le capacità scoperte. Gli snapshot copriranno i soli parametri leggibili e ripristinabili. La misurazione del segnale audio richiede una sorgente di campioni o misure verificata.
