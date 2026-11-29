# Collaudo MixConsole 0.4.0 su Cubase Artist

Il 29 novembre 2026 il server Native AOT Windows x64 ha comunicato con Cubase Artist 16.0.5 attraverso STDIO, WinMM e lo script MIDI Remote 0.4.0. Il collaudo ha usato la copia di progetto «CubaseMCP 0.4 - MixConsole». Per ogni parametro nella tabella sono stati letti il valore iniziale, l’esito della scrittura e una seconda osservazione tramite `mixconsole_read`. Anche il ripristino è stato riletto.

## Canali e parametri

Il banco ha restituito **sette canali**: Stereo Out, Audio 01, MIDI 01, Audio 02, MIDI 02, Stereo In e FX 01-. Le selezioni di tracce, ritorno FX, ingresso e uscita sono state confermate da `selectedId`. Lo spostamento `next` ha cambiato gli ID del banco e `first` ha ripristinato tutti e sette. Il banco riservato alle tracce del progetto ha conservato i cinque canali audio, MIDI e FX.

| Comando provato su Audio 01 | Valori restituiti da Artist |
| --- | --- |
| Volume e pan | Fader da 0,00 a −3,32 dB e ritorno. Pan da centro a L50 e ritorno |
| Mute e solo | Per ciascun interruttore, disattivato → attivato → disattivato |
| Banda EQ 2 | On/Off. Guadagno da 0 a +6 dB, frequenza da 800 Hz a 1 kHz, Q da 1,0 a 1,5. Tipo da Parametric II a Parametric I. Ripristinati i quattro valori iniziali |
| Noise Gate | Threshold da −20,0 a −30,0 e ritorno |
| Standard Compressor | Threshold da −20,0 a −30,0 dB e ritorno. Bypass attivato e disattivato |
| DeEsser, slot Tools | Release da 150 a 251 e ritorno |
| Tape Saturation | Drive da 0,0 a 6,0 e ritorno |
| Standard Limiter | Input da 0,0 a −6,0 e ritorno |
| Mandata 1 a FX 01- | Livello da 0,00 a −8,31 dB e ritorno. Verificati attivazione, disattivazione e passaggio da post a pre-fader e ritorno |

Artist ha esposto quattro bande EQ e otto slot di mandata su Audio 01. Il test ha configurato in Cubase una destinazione FX e i cinque processori nativi della strip. I parametri dipendono dal modulo caricato. Il bridge interroga i primi sedici controlli del relativo banco. Gli slot vuoti restituiscono `available: false`. Su Audio 02 il compressore vuoto è risultato indisponibile. Su MIDI 01 lo stesso controllo dei canali ha restituito volume, pan, mute e solo, mentre la sezione EQ era priva di parametri disponibili.

## Meter con segnale

La traccia Audio 01 contiene un evento che fa riferimento al campione locale di Windows `C:\Windows\Media\Ring05.wav`. La prova ha usato il fader a −16,1 dB, la mandata disattivata e la riproduzione ordinaria.

| Indicatore | Osservazione |
| --- | --- |
| VU | A trasporto fermo `-oo`. Durante il passaggio audio, tre letture successive hanno mostrato −28,5, −36,3 e −45,1 |
| VU e massimo per canale | I primi due canali di misura hanno riportato −28,4, −36,3 e −44,8, con nuovi timestamp dei callback |
| Picco | Il valore mantenuto da Cubase era −27,4 |
| Massimo aggregato | Il display ha mantenuto `-oo` durante la stessa prova |
| Clip | Il flag è rimasto disattivato. La prova ha usato un segnale sotto la soglia di clipping |

`mixconsole_meters` riporta il valore normalizzato, il testo del display, l’eventuale unità fornita da Cubase e il timestamp dell’ultimo callback del valore. Un massimo trattenuto o un segnale costante possono mantenere il timestamp precedente. Il server espone la scala del meter della DAW. Le misure LUFS e true peak richiederebbero strumenti diversi.

## Ripetere una scrittura

1. Chiamare `mixconsole_channels` e conservare il `context` e il `channelId` del canale di prova.
2. Chiamare `mixconsole_select` con entrambi i campi, quindi `mixconsole_read` con lo stesso contesto, canale e `section: "eq"`.
3. Scegliere il controllo disponibile `eq.2.gain`. Inviare a `mixconsole_set` gli argomenti sotto, sostituendo i tre segnaposto con i valori ricevuti. Una nuova chiamata a `mixconsole_read` verifica il valore in modo indipendente.

```json
{
   "context": "<contesto corrente>",
   "channelId": "<ID di Audio 01>",
   "parameter": "eq.2.gain",
   "binding": "<binding della lettura EQ>",
   "value": 0.625
}
```

Sul progetto di prova l’esito è stato `verified`, con valore normalizzato `0.625` e display `6.0dB`. La prova ha verificato anche il rifiuto di un contesto scaduto, di un canale diverso dal selezionato, di un binding superato, di uno slot send vuoto, della scrittura su un meter e di un valore frazionario per mute. Dopo questi tentativi il fader era ancora a 0,00 dB.

Il progetto è stato salvato con il trasporto fermo a `1.1.1.0`, Audio 01 selezionata e disarmata, fader a 0,00 dB, pan centrale e mandata 1 assegnata a FX 01- e disattivata.

## Build e prove automatiche

- Build Release .NET 10 con zero avvisi e zero errori, documentazione XML generata e 35 test xUnit superati.
- 99 controlli superati sull’eseguibile distribuito con `--expect-aot --require-bridge --codex`. La suite ha interrogato tutte le sezioni del canale selezionato, e Codex ha scoperto i 24 strumenti. L’handshake dal profilo temporaneo Codex ha identificato Cubase 16.0.5 e il bridge 0.4.0. [Comandi di collaudo](../README.md#riprodurre-il-collaudo)
- Eseguibile di 2.100.736 byte, SHA-256 `FC59F409F6082E0C50034FA6C8E830E029BF5EDAABD0BFCCE80BCA1F7E8A57E5`. Script installato e sorgente del bridge con SHA-256 `1B06DD26F366198F1FD655B567F20F018356254448A5A51E8049651C49816DEB`.
