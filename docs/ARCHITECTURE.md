# Architettura 0.5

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

## Operazioni di progetto

Il registro MCP valida gli argomenti e serializza le operazioni di progetto sulle porte condivise. Il callback MIDI accoda il comando. La mapping page controlla il contesto e lo esegue nel callback di idle. Un callback successivo confronta lo stato aggiornato dall’host con la condizione richiesta. Per creare una traccia con dialogo nativo il bridge conserva la ricevuta e gli ID precedenti per la verifica successiva. [Protocollo di progetto](MIDI_PROTOCOL.md#operazioni-di-progetto-03)

## Evoluzione

La 0.4 usa due banchi MIDI Remote distinti. Il banco di progetto segue le tracce accessibili. Il banco del mixer include anche i bus di ingresso, uscita e i VCA esposti da Cubase. Il canale selezionato alimenta i callback dei parametri e dei meter. Per le mutazioni il bridge controlla contesto, ID canale, identità del binding e valore restituito dall’host. Le sezioni strip seguono i processori caricati. [Prova su Artist](VERIFICA_0.4.md)

La 0.5 collega ciascuno slot MIDI Remote al nodo `Slot` di DirectAccess sul canale selezionato. Verifica il nome dell’unico figlio rispetto all’identità del plugin annunciata da Cubase. L’ID runtime e l’ID univoco di quel figlio identificano l’istanza nel contesto corrente. La lettura diretta restituisce i parametri del plugin. Per abilitare una scrittura occorrono un parametro automatizzabile continuo o discreto, il blocco di modifica disattivato, registrazione inattiva e Write disattivato sia sul canale sia sullo slot. [DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/)

## Sequencer MIDI

`Composition` compila la partitura prima di aprire le porte. `ComposerSession` riserva il trasporto fra istanze locali del sequencer, individua le tracce per ID e sincronizza gli eventi al cursore letto durante una misura di pre-roll. Un controllo periodico rileva cambiamenti di stato, ciclo o tempo. Il rilascio dei tasti precede la richiesta di Stop anche in caso di cancellazione.

La registrazione apre le uscite dedicate ai canali dello spartito. La verifica apre l’ingresso dedicato alla riproduzione e ricostruisce ogni nota accoppiando attacco e rilascio. I timestamp del driver vengono confrontati con il clock musicale di Cubase. Gli scarti conservano l’origine temporale del trasporto. [Protocollo musicale](MIDI_PROTOCOL.md#porte-musicali-06)
