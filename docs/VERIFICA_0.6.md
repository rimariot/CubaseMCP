# Collaudo 0.6.0 su Cubase Artist 16

Il 29 novembre 2026 Cubase Artist 16.0.5 ha registrato due parti MIDI simultanee nel progetto di prova «CubaseMCP 0.6 - Composer». La riproduzione con tutte le tracce disarmate ha restituito le 40 note previste. L’handshake ha identificato Cubase 16.0.5, mapping attivo e bridge 0.6.0. L’edizione Artist e il nome del progetto erano visibili nella finestra della DAW.

## Partitura

Quattro misure in Do maggiore, 4/4, 120 BPM fissi, a partire dalla misura 6. Il seguente oggetto è l’input completo di `midi_compose`.

```json
{
   "score": {
      "root": 60,
      "scale": "major",
      "progression": [1, 4, 5, 1],
      "tracks": [
         {
            "channel": 1,
            "role": "chords",
            "pattern": "X.......x.......",
            "gateSteps": 6,
            "velocity": 78
         },
         {
            "channel": 2,
            "role": "bass",
            "pattern": "X...x.....x.x...",
            "gateSteps": 2,
            "velocity": 92
         }
      ]
   }
}
```

Ogni grado occupa una misura. Ogni carattere del pattern rappresenta un sedicesimo. Il punto indica una pausa, `x` un attacco e `X` un accento di 12 unità di velocity fino al massimo MIDI di 127. `gateSteps` esprime la durata in sedicesimi. Il basso suona un’ottava sotto la tonica. A 120 BPM la durata prevista è 750 ms per le note degli accordi e 250 ms per il basso.

## Procedura riproducibile

1. Aprire una copia del progetto, impostare 4/4, tempo fisso e formato «Misure e movimenti». Scegliere una zona libera sulle tracce, compresi la misura di pre-roll e il margine di arresto. Il sequencer parte una misura prima dell’attacco. Cubase può arrotondare i bordi delle parti alla misura successiva.
2. In loopMIDI creare `CubaseMCP Notes 1`, `CubaseMCP Notes 2` e `CubaseMCP Playback` oltre alle due porte di controllo. Impostare il routing come in tabella. Per operare dal bridge, selezionare per ID la traccia MIDI e invocare `midi_track_route` con `context`, `channelId`, `channel` e un solo `field` fra `input`, `output` e `channel`. Configurare prima l’ingresso. Con le porte appena create, nel collaudo è stato necessario aprire i menu di routing nell’Inspector perché DirectAccess potesse selezionarle. La risposta della scrittura include il valore riletto.
3. Leggere `midi_record_targets`. Richiedere una banca completa, armare solo le due tracce destinatarie e rileggere i rispettivi ID. Passare a `midi_readback` lo stesso `score`, il `context` corrente, `startBar` uguale a 6 e `targets` contenente i due ID nell’ordine delle voci. In questo progetto il primo passaggio ha ricevuto zero note, con `failed / playback_mismatch`.
4. Dopo conferma esplicita, passare gli stessi argomenti a `midi_record_composition` aggiungendo `confirmed` uguale a `true`. Il server ha inviato 40 note, con ritardo massimo di dispatch di 1,05 ms, e ha verificato l’arresto. La finestra progetto mostrava una parte su «MIDI 01» e una su «MIDI 02».
5. Disarmare le tracce e rileggere l’armamento. Richiamare `midi_readback` sullo stesso intervallo. Il server apre l’ingresso WinMM della porta di riproduzione e riceve note dalla DAW senza aprire le uscite musicali di registrazione. Entrambe le riproduzioni hanno restituito `verified`. Riportare il cursore a `6.1.1.0` e salvare la copia del progetto.

| Traccia | Ingresso | Uscita | Canale | Note rilette |
| --- | --- | --- | ---: | ---: |
| MIDI 01 | CubaseMCP Notes 1 | CubaseMCP Playback | 1 | 24 |
| MIDI 02 | CubaseMCP Notes 2 | CubaseMCP Playback | 2 | 16 |

## Note restituite da Artist

| Misura | Accordo | Altezze MIDI sul canale 1, due triadi per misura | Altezza MIDI sul canale 2, quattro attacchi per misura |
| ---: | --- | --- | ---: |
| 6 | Do | 60, 64, 67 | 48 |
| 7 | Fa | 65, 69, 72 | 53 |
| 8 | Sol | 67, 71, 74 | 55 |
| 9 | Do | 60, 64, 67 | 48 |

Le velocity osservate erano 90 e 78 per gli accordi, 104 e 92 per il basso. Il confronto verifica ogni attacco e ogni rilascio rispetto alla griglia a 480 tick per quarto.

| Passaggio | Note attese / ricevute | Scarto massimo di attacco | Scarto massimo di durata | Attacchi / rilasci spaiati |
| --- | ---: | ---: | ---: | ---: |
| Prima della registrazione | 40 / 0 | — | — | 0 / 0 |
| Prima riproduzione dopo la registrazione | 40 / 40 | 3,33 ms | 5 ms | 0 / 0 |
| Riproduzione con l’EXE di consegna | 40 / 40 | 3,44 ms | 5 ms | 0 / 0 |

Nell’ultima lettura le prime tre note dell’accordo avevano posizione 1,44 ms e durata 749 ms. Il primo basso aveva posizione 1,44 ms e durata 248 ms. La tolleranza applicata era 60 ms. Il confronto usa il timestamp del driver e l’origine temporale osservata nel pre-roll. Le misure descrivono questa esecuzione su Windows. [Timestamp WinMM](https://learn.microsoft.com/en-us/windows/win32/multimedia/mim-data)

## Perimetro

Il formato supporta da una a otto misure in 4/4 a tempo fisso, fino a 16 canali musicali distinti e un massimo di 2048 note. La versione implementa le scale `major`, `natural_minor`, `dorian` e `mixolydian` e i ruoli `chords`, `bass`, `arpeggio`, `melody` e `drums`. La metrica 4/4 va verificata nel progetto. Il banco accetta fino a 16 tracce registrabili complessive, incluse quelle nascoste. I nomi dei parametri di routing sono riconosciuti in italiano e inglese. Il collaudo dal vivo è stato eseguito con l’interfaccia italiana.

La lettura descrive gli eventi che le tracce inviano durante la riproduzione, inclusi eventuali effetti delle trasformazioni MIDI attive. Il bridge identifica il contesto di attivazione e gli ID osservati nella DAW. Per una nuova sessione occorre rileggerli. Al termine del collaudo la copia è stata salvata con il trasporto fermo e le tracce disarmate. [DirectAccess Steinberg](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/)

## Build e verifiche automatiche

La build Release ha generato la documentazione XML con zero avvisi ed errori. Sono passati 51 test xUnit, inclusa l’interruzione a quattro tasti premuti con verifica dei quattro Note Off sui canali originali. Quest’ultima prova usa un destinatario MIDI simulato.

Il runner con `--expect-aot --require-bridge --codex` ha superato 122 controlli. Il client Codex ha scoperto tutti i 33 strumenti, negoziato MCP 2025-11-25, verificato il collegamento al progetto aperto e generato l’anteprima da 40 note in due voci. Un secondo processo ha confermato l’inventario WinMM di 9 ingressi e 10 uscite.

L’eseguibile Windows x64 Native AOT di consegna misura 2.441.216 byte e ha SHA-256 `56B03676EFCD93437F1EC2EA7F028B4623C852290DD45B4073B5EE3ADA6B95D5`. Lo script nel profilo Cubase e quello nei sorgenti hanno SHA-256 `CEA1373C49975E549C6640A2165227389ED82D75C5132618CDFC33B71A884EF8`. [Comandi di build e integrazione](../README.md#riprodurre-il-collaudo)
