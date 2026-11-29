# Collaudo 0.8.0 su Cubase Artist 16.0.5

Il 29 novembre 2026 il server Native AOT ha acquisito 12 controlli su quattro tracce di «CubaseMCP 0.8 - Snapshot», una copia del progetto 0.7 salvata in Artist. L’handshake ha restituito Cubase 16.0.5, bridge 0.8.0, protocollo MIDI 1 e pagina di mapping attiva. Il confronto A/B ha identificato dieci valori modificati. Il ripristino dell’intero snapshot ha ottenuto dodici riscontri concordi dalla DAW.

## Acquisizione, confronto e ripristino

La tabella riporta i display letti da Cubase. Il workflow di preparazione di B ha modificato dieci controlli, verificato ogni scrittura e riletto tutte e dieci le destinazioni al termine. Il passaggio selettivo ha ripristinato tre chiavi di A. Una nuova acquisizione ha rilevato sette differenze ancora presenti. Il successivo ripristino di tutte le chiavi ha applicato i sette cambiamenti rimanenti.

| Traccia e controllo | A | B | Dopo il ripristino selettivo | Dopo il ripristino completo |
| --- | ---: | ---: | ---: | ---: |
| Audio 01, volume | 0,00 dB | −4,92 dB | 0,00 dB | 0,00 dB |
| Audio 01, panorama | C | L50 | L50 | C |
| Audio 01, mute | Spento | Spento | Spento | Spento |
| Audio 01, solo | Spento | Spento | Spento | Spento |
| Audio 01, gain EQ banda 1 | 0,0 dB | +6,0 dB | +6,0 dB | 0,0 dB |
| Audio 01, soglia del compressore strip | −20,0 dB | −30,0 dB | −30,0 dB | −20,0 dB |
| Audio 01, livello mandata FX 1 | 0,00 dB | −8,31 dB | −8,31 dB | 0,00 dB |
| Audio 01, MonoDelay insert 1, Mix | 50,0% | 25,0% | 50,0% | 50,0% |
| MIDI 01, canale MIDI di uscita | 1 | 2 | 1 | 1 |
| Audio 02, mute | Spento | Acceso | Acceso | Spento |
| MIDI 02, armamento | Spento | Acceso | Acceso | Spento |
| MIDI 02, monitor | Spento | Acceso | Acceso | Spento |

Durante una prova preliminare la corsia di automazione già presente su Audio 01 ha riportato la mandata FX a 0,00 dB dopo una prima rilettura a −8,31 dB. Il controllo finale dell’intero piano ha segnalato `final_readback_changed`. Per la misura statica in tabella è stato spento Read su Audio 01. Write è rimasto spento. Al termine Read è stato riattivato e un’ulteriore acquisizione ha restituito i dodici valori di A.

## Errore parziale e recupero

Il piano di due passi partiva da panorama centrale e volume 0,00 dB su Audio 01. Ogni invocazione MCP usava un nuovo processo dell’eseguibile e riapriva lo stesso archivio. I passaggi provano quindi anche la persistenza del giornale fra processi.

1. `workflow_plan` ha memorizzato le letture iniziali e i due obiettivi, panorama 0,75 e volume 0,65. `workflow_run`, con `maxSteps` a 1, ha portato il panorama a R50 e il giornale a `paused`.
2. Una chiamata separata a `mixconsole_set` ha portato il volume a 0,70 (−1,98 dB). `workflow_validate` ha segnalato la precondizione cambiata. L’esecuzione ha restituito `precondition_changed` e salvato la fase `partial`. Il secondo passo è rimasto `pending`.
3. `workflow_recover` con `action` uguale a `rollback` ha riportato il panorama a C. La verifica del rollback e uno snapshot successivo hanno confermato il panorama centrale e il volume esterno ancora a −1,98 dB.
4. In una seconda esecuzione è stato riprodotto lo stesso conflitto. Dopo aver riportato il volume al valore atteso, `workflow_recover` con `resume` ha confermato il panorama già applicato ed eseguito il secondo passo. Letture finali R50 e −3,32 dB. Un rollback esplicito ha poi restituito C e 0,00 dB.

Il test xUnit di perdita della risposta usa un bridge simulato che applica la prima scrittura e perde il riscontro. Un nuovo server apre il giornale, rilegge il valore già applicato e prosegue. Al termine si contano esattamente due scritture per i due obiettivi.

## Ripetere il collaudo

1. Aprire una copia del progetto a trasporto fermo. Ottenere `context` e gli ID da `mixconsole_channels`. Per il mixer copiare `section` e `parameter` da `mixconsole_read`. Per i VST copiare `slot`, `instance` e `index` dall’inventario dell’istanza. Il routing MIDI usa `section: "routing"` e uno fra `input`, `output` e `channel`. Armamento e monitor usano `section: "recording"` e `arm` o `monitor`.
2. Chiamare `snapshot_capture` con `label`, `context` e `targets`. Ogni target è un oggetto come `{"channelId":"<ID letto>","section":"channel","parameter":"channel.pan"}`. Conservare l’ID restituito o ritrovarlo con `snapshot_list`. `snapshot_get` restituisce l’acquisizione completa.
3. Per pianificare una variazione, passare a `workflow_plan` un’etichetta, il contesto e una lista `steps`. Ogni passo ha `target` e `value`. Mixer e VST usano valori normalizzati, gli interruttori usano 0 o 1 e il routing usa l’esatto testo visualizzato da Cubase. Convalidare con `workflow_validate`, quindi eseguire con `workflow_run` passando ID e `confirmed: true`. Il campo opzionale `maxSteps` permette di fermarsi al confine tra due passi.
4. Acquisire B e confrontarlo con A tramite `snapshot_compare`, passando `left` e `right`. Le differenze distinguono valori, controlli aggiunti o rimossi e cambi di binding. Passare a `snapshot_restore` l’ID di A, il contesto vivo, `confirmed: true` ed eventualmente `keys` copiate dal confronto. L’omissione di `keys` richiede il ripristino di tutti i controlli acquisiti.
5. In caso di errore, leggere ID, fase e stati dei passi da `workflow_status`. È possibile ritrovare il piano anche con `workflow_list`. Usare `resume` dopo aver risolto il conflitto oppure `rollback` per compensare i passi applicati. Una terza impostazione introdotta su un parametro da compensare viene segnalata come `rollback_conflict`.

## Perimetro e artefatti

Un record contiene da 1 a 32 destinazioni distinte. I valori descrivono i controlli accessibili al bridge. L’archivio contiene JSON versionato, separato dal CPR e dallo stato interno dei plugin. Il workflow gestisce modifiche reversibili di mixer, parametri VST, routing MIDI, armamento e monitoraggio. La registrazione del trasporto e l’editing degli eventi usano gli strumenti dedicati delle versioni precedenti.

Per un cambio di selezione servono il canale nel banco MixConsole visibile e il banco registrabile completo, con flag osservabili per un massimo di 16 tracce. Sulla copia di collaudo Cubase armava automaticamente la traccia selezionata. Il server controlla armamento e monitoraggio intorno alla selezione e ripristina i cambiamenti automatici. In una nuova attivazione del mapping un ripristino ordinario ha restituito `stale_context`. Con consenso esplicito tramite `rebind: true` il server ha riconosciuto il fader tramite ID e binding. Il chiamante deve identificare il progetto attivo. Un binding o un’istanza cambiati richiedono una nuova acquisizione.

Il progetto è stato salvato con Audio 01 selezionata, Read acceso e Write spento, tutte e cinque le tracce registrabili disarmate e con monitor spento, trasporto fermo a `1.1.1.0`. La verifica automatica ha superato **66 test xUnit** e **188 controlli di integrazione**, con eseguibile Native AOT, bridge attivo e discovery di **60 strumenti MCP** dal client Codex.

| Artefatto locale | Verifica |
| --- | --- |
| `artifacts/0.8.0/win-x64/CubaseMCP.exe` | 2.829.312 byte, SHA-256 `5381EAB8D261674FF1FB48818F6EA5E79B9231FB3C8770AF3FB4113DBE4E3EAC` |
| `CubaseMCP_Bridge.js`, sorgente e copia installata | SHA-256 `A7AA8E8017861A272AF17D4D6073BC2370504129F31BC652AA1BAA81555E40F1` |
| `artifacts/0.8.0/letture-artist.json` | Acquisizioni, riscontri del ripristino, conflitti, rollback e ripresa restituiti dal server |
| `artifacts/0.8.0/studio` | Snapshot e giornali persistenti usati nel collaudo |
| `artifacts/CubaseMCP-0.2-session/CubaseMCP 0.8 - Snapshot.cpr` | Copia del progetto salvata in Artist accanto ai media |
