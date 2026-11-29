# Collaudo 0.9.0 su Cubase Artist 16.0.5

Il 29 novembre 2026, sul progetto «CubaseMCP 0.9 - Mastering», il server Native AOT ha letto il modulo Loudness di SuperVision 16.0.5.54 su Stereo Out, insert **15 post-fader**. Il preset era «Loudness, EBU, Stereo, H», con unità LUFS, reset automatico a ogni avvio e mantenimento dei risultati allo stop. Il materiale audio Ring05 sulla traccia Audio 01 occupava le battute 1–9 a 120 BPM. Il segnale e i processori erano quelli del progetto in Cubase.

## Mastering e lettura di ritorno

Due chiamate a `mastering_capture` hanno riprodotto il passaggio dal cursore `1.1.1.0` per una durata richiesta di 16.000 ms. Il server ha osservato 49 letture del modulo in ogni passaggio, 34 delle quali diverse dalla precedente, e ha arrestato il trasporto. L’obiettivo di **−29 LUFS** e il tetto di **−1 dBTP** sono stati scelti per questo collaudo.

| Misura | A | B | Differenza B − A |
| --- | ---: | ---: | ---: |
| Fader Stereo Out, rilettura MixConsole | 0,00 dB | −3,62 dB | −3,62 dB |
| Loudness integrato, SuperVision | −25,4 LUFS | −28,9 LUFS | −3,5 LU |
| True peak, SuperVision | −8,24 dBTP | −11,84 dBTP | −3,60 dB |
| Range mostrato dal plugin sul breve passaggio | 4,9 LU | 4,9 LU | 0,0 LU |
| Posizione di arresto effettiva | `9.2.1.33` | `9.1.4.99` | |

La misura A ha suggerito −3,60 dB di guadagno statico. `mastering_chain_plan` ha preparato sul bus misurato il valore normalizzato 0,64. `workflow_run` ha riletto −3,62 dB sul fader. `mastering_compare` ha calcolato le differenze sulle due acquisizioni salvate. Il pannello del plugin ha mostrato gli stessi −28,9 LUFS e −11,84 di true peak letti dal server per B. Il rollback ha riletto il fader a 0,00 dB.

Ogni acquisizione conserva il cursore di partenza e di arresto, la durata richiesta, il numero di letture variate e l’ultimo istante di variazione. La latenza di polling e di arresto del trasporto è visibile nelle posizioni finali. La stima di guadagno usa il minore fra la correzione verso il target LUFS e il margine verso il tetto dBTP. Dopo una modifica al gain o a un processore dinamico occorre ripetere la misura.

Un terzo passaggio, eseguito dopo il rollback con il binario di consegna, ha misurato **−25,4 LUFS e −8,25 dBTP**. Sono cambiate 36 letture su 49. Il progetto di collaudo è stato lasciato a `1.1.1.0`, con trasporto fermo, fader Stereo Out a 0,00 dB e le cinque tracce registrabili disarmate e con monitor spento.

## Risultati realmente accessibili

L’inventario DirectAccess dell’istanza ha restituito 267 parametri. Nel preset di prova il modulo Loudness era il secondo. Il server risolve a runtime modulo, istanza, titolo e unità. Nel passaggio preliminare il pannello mostrava −25,4 LUFS e −8,23 dB di true peak. I due display VST restituivano gli stessi valori.

| Parametro osservato | Indice in questo preset | Interpretazione |
| --- | ---: | --- |
| Ref. Integrated, Ref. True Peak | 46, 48 | Riferimenti configurati sul misuratore |
| True Peak | 56 | Massimo true peak del modulo. Il display del plugin usa dB e il server lo espone in dBTP |
| Integrated | 57 | Valore assoluto dal display in LUFS. In una lettura a −25,4 LUFS il valore plain era circa −2,38 |
| Short-Term, Momentary | 58, 59 | Valori del display in LUFS quando disponibili |
| Range | 61 | Escursione mostrata dal plugin in LU |
| Correlation | Modulo 3 | Il preset ha esposto il tipo e il parametro Time Smooth. Nessun coefficiente numerico identificato nella pagina del modulo |

**Editor chiuso.** In riproduzione MixConsole rispondeva al segnale, mentre il modulo manteneva −28,6 LUFS e −11,56 dBTP dal passaggio precedente. La cattura finale di prova di tre secondi ha restituito `unknown / no_live_supervision_updates` e arrestato il trasporto. Riaperto l’editor, entrambi i passaggi della tabella hanno restituito variazioni durante la riproduzione. Una chiamata singola a `supervision_read` restituisce il valore esposto con `freshness: unverified`. Per la cattura occorre tenere l’editor aperto per tutto il passaggio. Un tratto con valori costanti fra due poll non permette di stabilire la continuità dell’aggiornamento.

**Reset.** Con l’editor a −∞, DirectAccess mostrava −59,0 LUFS e −120,00 dB, entrambi a valore normalizzato zero. Il server restituisce `null` per questi fondi scala. Anche un’unità LU relativa è insufficiente per produrre loudness integrato assoluto. I parametri di riferimento e tolleranza restano separati dai risultati. Per il significato dei controlli grafici è stata consultata la guida del plugin di Artist 15. La verifica della versione 16 è stata effettuata direttamente nella DAW. [Guida Steinberg a SuperVision](https://www.steinberg.help/r/cubase-artist/cubaseplugref/15.0/en/_shared/topics/plug_ref/supervision/supervision_r.html)

## Mixing assistito

Una prova preliminare con SuperVision nell’insert 1 ha riguardato il livello a monte del bus. `mixing_balance_plan` ha preparato il fader 0,65 su Audio 01. Esecuzione e rollback hanno confermato rispettivamente −3,32 e 0,00 dB. Durante due finestre di circa 1,4 secondi sullo stesso materiale, `mixing_analyze` ha rilevato quattro aggiornamenti numerici del meter principale per finestra, con massimi campionati di −11,6 e −14,9 dB. Il flag di clip era spento. Il guadagno suggerito rispetto a un obiettivo scelto di −12 dB era rispettivamente −0,4 e +2,9 dB.

I massimi dipendono dagli aggiornamenti del meter in quella finestra. Il server scarta i callback ripetuti con lo stesso timestamp e indica un esito sconosciuto in assenza di nuove letture numeriche. Per EQ, compressione, send, stereo, saturazione e limiter i piani usano i binding e le scale normalizzate effettivamente esposti dalla DAW. La scelta musicale delle impostazioni rimane esplicita. L’effetto sul segnale si valuta con una nuova riproduzione.

## Ripetere la prova

1. Selezionare il bus e identificare il canale con `mixconsole_channels`. Controllare l’insert con `vst_slots`. Aprire il modulo Loudness in LUFS e attivare **Reset Module Values on Start** e **Hold Current Values on Stop**.
2. A trasporto fermo, ciclo spento e cursore all’inizio del passaggio, chiamare `mastering_capture` con `context`, `channelId`, `insert`, `scope`, `durationMs`, `targetLufs` e `ceilingDbtp`. La cattura avvia e arresta la riproduzione.
3. Passare l’ID della misura A a `mastering_chain_plan`. Ogni elemento di `adjustments` contiene sezione, parametro e valore oppure slot, istanza, indice e valore VST. Eseguire il piano con `workflow_run` e conferma. Per i fader e il panorama di più tracce usare `mixing_balance_plan`.
4. Riportare il cursore alla stessa posizione ed effettuare la cattura B. Passare gli ID a `mastering_compare`. Per confrontare un diverso programma o canale nello stesso progetto usare `reference: true`. Per tornare ai valori iniziali usare `workflow_recover` con rollback.

## Audio Probe e materiale di verifica

Per questo flusso di mastering è sufficiente SuperVision. Un plugin di misura dedicato resta da valutare per l’indipendenza dall’editor, misure spettrali o di fase continue e sincronizzazione al campione. [Decisione architetturale](DECISIONS.md#misure-audio-e-audio-probe-nella-09)

La cartella locale `artifacts/0.9.0` contiene l’eseguibile nativo in `win-x64`, le risposte DAW in `letture-artist.json`, le misure e i giornali in `studio`. La copia del progetto è in `artifacts/CubaseMCP-0.2-session/CubaseMCP 0.9 - Mastering.cpr`, accanto ai media del collaudo.

Build Release con documentazione XML generata. **78 test xUnit** superati e **190 controlli di integrazione** sul binario Native AOT con bridge attivo e client Codex in un profilo temporaneo. Codex ha scoperto e invocato **66 strumenti MCP**. Il file di consegna misura 2.915.840 byte e ha SHA-256 `C3C77C7E291DDA25BDA0AC114B8033133B7C55C752550BDFA74D3C9A729F98E6`.
