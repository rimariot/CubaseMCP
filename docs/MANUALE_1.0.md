# Guida all’uso di CubaseMCP 1.0.0

**Dal progetto vuoto a un brano completo in Cubase Artist.** Il primo laboratorio costruisce una canzone di 64 battute a partire da una frase cantata. Il secondo ricava un brano strumentale di 40 battute da un ostinato. Entrambi includono spartiti MIDI riproducibili, punti di ascolto e una mappa di montaggio. Per la prima prova bastano Codex, il server locale e il blocco A del capitolo 3. Puoi provare la composizione anche a Cubase chiuso.

Il riferimento per le operazioni in studio è **Cubase Artist 16.0.5 su Windows x64**, con CubaseMCP 1.0.0 e bridge MIDI Remote 0.8.0. Gli esempi musicali sono originali. I numeri delle anteprime si riferiscono agli spartiti di questa guida. Quando un valore proviene da una registrazione o da una misura già effettuata in Artist, trovi il collegamento al relativo collaudo.

| Cosa vuoi fare | Dove iniziare |
| --- | --- |
| Capire fin dove arriva la 1.0 | [Capacità e limiti](#1-capacità-e-limiti) |
| Partire con un progetto vuoto o controllare una sessione esistente | [Collegamento e progetto](#2-collegamento-e-progetto) |
| Scrivere testo, armonia, melodia e forma di una canzone | [Laboratorio di songwriting](#3-una-canzone-da-zero) |
| Incidere le voci MIDI, rileggerle e assegnare i suoni | [Registrazione e ascolto](#4-registrare-verificare-e-ascoltare) |
| Costruire una seconda forma con arpeggio, basso e rullante | [Laboratorio strumentale](#5-un-brano-strumentale-da-un-ostinato) |
| Montare sezioni, provare un ordine diverso o registrare una voce | [Arrangiamento, editing e prese](#6-arrangiamento-editing-e-prese) |
| Dare movimento al mix e confrontare due versioni | [Mix, plugin e automazioni](#7-mix-plugin-e-automazioni) · [Snapshot e recupero](#8-snapshot-e-recupero) |
| Misurare loudness e true peak o risolvere un intoppo | [Misura del master](#9-misurare-il-master) · [Diagnosi](#10-quando-il-risultato-non-torna) · [Indice degli strumenti](#11-indice-degli-strumenti) |

## 1. Capacità e limiti

**La 1.0 registra fino a otto battute per spartito.** Per costruire una canzone, prepara strofa, ritornello e ponte come spartiti distinti, registrali in zone libere e assembla le parti sulle tracce musicali. Puoi così riscrivere la sola strofa, conservare un buon ritornello e ascoltare due forme dello stesso brano.

| Esigenza musicale | Cosa permette la 1.0 | Come completare il lavoro |
| --- | --- | --- |
| Una forma lunga o con cambi di metro | Spartiti di 1–8 battute in **4/4 a tempo fisso**, un grado diatonico per battuta. Massimo 16 voci su canali distinti e 2.048 note per spartito | Monta i blocchi nel progetto. Per una sezione in 3/4, cambi di tempo, accordi a metà battuta o un rallentando, prepara quel passaggio negli editor nativi di Cubase. |
| Un lessico armonico personale | Quattro scale, triadi diatoniche in posizione fondamentale, fondamentali di basso e arpeggi. La tonica e la scala possono cambiare fra spartiti | Per rivolti, settime, prestiti, pedale di basso indipendente o conduzione precisa delle voci, modifica la copia musicale nell’Editor dei tasti. |
| Una melodia su un testo | Il ruolo `melody` percorre la scala dal grado corrente, un passo per attacco. Il pattern di ogni voce si ripete a ogni battuta dello spartito | Scrivi testo e prosodia con Codex. Canta, suona o inserisci in Cubase la linea esatta. La sintesi vocale, la trascrizione del cantato e l’inserimento arbitrario di singole note esulano dal compositore 1.0. |
| Capire che cosa c’è in un vecchio progetto | La verifica delle note richiede uno spartito atteso, tracce MIDI con routing dedicato e una nuova riproduzione. Tracce, slot e parametri si possono inventariare nei banchi esposti | Per trascrivere una parte esistente aprila nell’Editor dei tasti. Per verificare una tua composizione conserva il JSON con cui l’hai registrata. |
| Dinamica, groove e suono | Griglia di sedicesimi, velocity di base, accento fisso, durata in passi. L’anteprima elenca note | Ascolta attraverso uno strumento con un preset caricato. Applica swing, microtiming, legature oltre la stanghetta e articolazioni sulla copia musicale. |
| Creare il progetto e arrangiarlo | CubaseMCP può richiedere tracce MIDI e audio mono, richiamare marker di ciclo e modificare eventi selezionati. La disponibilità dei comandi Arranger dipende dall’host | Crea il progetto, carica strumenti e preset, seleziona gli eventi nella finestra Progetto e costruisci l’eventuale catena Arranger in Cubase. |
| Verificare o ripristinare il lavoro | La rilettura MIDI confronta le note **riprodotte** da Cubase. Gli snapshot comprendono i controlli scelti, fino a 32 | Salva versioni del progetto per conservare parti, prese, corsie e stato completo dei plugin. Un arrangiamento modificato intenzionalmente richiede un nuovo riferimento per il confronto. |
| Giudicare il risultato sonoro | MixConsole espone meter campionati. SuperVision può fornire loudness integrato e true peak nelle condizioni del capitolo 9 | Ascolta intonazione, dizione, mascheramento e impatto del ritornello. Spettro continuo e coefficiente numerico di correlazione restano fuori dalle misure verificate. |

## 2. Collegamento e progetto

### Se cubase-local è già configurato

Apri il progetto in Cubase e controllane il titolo nella finestra Progetto. Il `context` identifica l’attivazione della mappatura. Dopo un cambio di progetto o una ricarica del bridge acquisisci di nuovo contesto, tracce e binding, cioè gli identificativi dei controlli esposti. Come primo messaggio in Codex puoi incollare questo.

> Usa cubase-local in sola lettura. Interroga server_info, cubase_status, transport_state, tracks_list e mixconsole_channels. Riporta versione del server e del bridge, collegamento verificato, mapping attivo, BPM, formato del cursore, locatori e canale selezionato. Lascia il trasporto nella posizione iniziale.

Il risultato atteso comprende `connectionVerified = true`, `capabilities.mappingActive = true` e il banco visibile. Il banco delle tracce e quello del mixer mostrano fino a otto posizioni per pagina. Per un inventario esteso autorizza la navigazione nei banchi e la selezione temporanea dei canali. Chiedi di partire da `first`, raccogliere gli ID distinti fino alla fine o alla ripetizione del banco e tornare alla selezione iniziale. Nel mixer puoi trovare anche ingressi, uscite e ritorni FX. Gli ingressi e le uscite delle tracce MIDI si leggono con `midi_record_targets`. Per gli altri percorsi riporta quanto esposto e completa i campi mancanti dall’Inspector o dal rack Routing in Cubase.

### Prima installazione su Windows x64

1. Scarica lo ZIP Windows x64 e il file omonimo `.zip.sha256` dalla release privata. Nella cartella dei download esegui il blocco seguente. Se il confronto riesce, estrai lo ZIP in una cartella stabile a tua scelta. [Release v1.0.0](https://github.com/rimariot/CubaseMCP/releases/tag/v1.0.0)

```powershell
$zip = 'CubaseMCP-1.0.0-win-x64.zip'
$expected = ((Get-Content -LiteralPath "$zip.sha256" -Raw).Trim() -split '\s+')[0]
$actual = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
if ($actual -ne $expected) { throw 'SHA-256 dello ZIP diverso da quello della release' }
$actual
```

2. Dalla cartella **estratta**, confronta `Get-FileHash .\CubaseMCP.exe -Algorithm SHA256` con la voce `CubaseMCP.exe` in `SHA256SUMS.txt`. Il runtime è incluso. Avvia loopMIDI nella stessa sessione Windows di Cubase e crea **CubaseMCP Control In** e **CubaseMCP Control Out**. Il server invia i comandi alla prima e riceve le risposte dalla seconda. Escludi entrambe da **All MIDI Inputs**. [Preparazione delle porte](CUBASE_INTEGRATION.md)
3. Esegui `.\CubaseMCP.exe --install-bridge` dal tuo profilo Windows. In Cubase ricarica gli script MIDI Remote o riavvia la DAW. Apri un progetto e controlla che **CubaseMCP – Bridge** usi le due porte omonime e la pagina **Bridge**. Esegui `.\CubaseMCP.exe --probe`. Procedi quando compaiono host Cubase, bridge 0.8.0 e connessione verificata.
4. Registra l’eseguibile in Codex con i comandi seguenti e apri una nuova chat. Il percorso deve restare valido. Se il nome è già registrato, puoi controllarne il percorso con il solo secondo comando Codex. [Guida alla distribuzione](GUIDA_1.0.md)

```powershell
$server = (Resolve-Path .\CubaseMCP.exe).Path
codex mcp add cubase-local -- "$server"
codex mcp get cubase-local
```

### Preparare il laboratorio

Crea e salva in Cubase un progetto vuoto chiamato **Casa mia – laboratorio**. Scegli **Misure e movimenti**, **4/4**, tempo fisso **92 BPM**, trasporto fermo e ciclo spento. Usa `transport_state` per rileggere posizione e BPM. `project_locate` usa il `format` restituito dalla DAW. In questa guida `5.1.1.0` significa inizio della battuta 5. L’intervallo **5–13** comincia a `5.1.1.0` e termina appena prima di `13.1.1.0`, per un totale di otto battute.

Per le anteprime del prossimo capitolo bastano gli spartiti. Per registrare occorreranno due tracce MIDI e le porte del capitolo 4. Per ascoltare prepara due tracce strumento in Cubase, una con un piano elettrico e una con un basso. Salva una versione del progetto prima del montaggio.

## 3. Una canzone da zero

**«Ho suonato a casa mia»** racconta di una persona che torna nella casa dove è cresciuta. La strofa mostra ciò che riconosce, il ritornello introduce la voce che le apre e il ponte cambia il punto di vista. Il dettaglio musicale è il **Si naturale** nel Sol maggiore di Re dorico. Prova a cantarlo sulla parola «chi» prima di risolvere su La. Quel semitono di differenza rispetto al Si bemolle del Re minore naturale cambia il colore dell’intera frase.

### Partire dalle parole e decidere dove respirare

| Sezione | Bozza da cantare | Scelta di scrittura |
| --- | --- | --- |
| Strofa 1 | «Sul terzo gradino c’è ancora il segno / di quando portammo il letto quassù. / La chiave disegna lo stesso giro / ma questa serratura ne vuole uno in più.» | Una riga ogni due battute. Lascia la fine della seconda e della quarta riga libera per respirare. |
| Pre-ritornello | «E dietro il vetro / si muove una luce.» | Fai salire il registro su «luce» e lascia libero l’ultimo movimento prima del ritornello. |
| Ritornello | «Ho suonato a casa mia / e una voce ha detto “chi è?”. / Ho suonato a casa mia / con la chiave stretta in mano.» | Due frasi di quattro battute. Nella seconda cambia soltanto la risposta. |
| Strofa 2 | «Sul muro han coperto la riga a matita / mia madre diceva “sei alto così”. / Un bimbo trascina lo stesso sgabello / per fare arrivare la faccia allo spioncino.» | Rallenta la dizione su «lo stesso sgabello». In una tua versione scegli un oggetto di cui ricordi il rumore. |
| Ponte | «Si alza in punta di piedi. / “Anche tu dormivi qui?” / Faccio sì con la testa. / Si sposta e mi fa entrare.» | Una frase ogni due battute. Lascia un movimento intero di silenzio dopo la domanda. |
| Ultimo ritornello e coda | Sostituisci l’ultima risposta con «e ho lasciato aperta la mano». | Riprendi la stessa melodia. Fai sentire il cambiamento nel testo prima di aggiungere un raddoppio vocale. |

Per provare l’incastro, canta il ritornello sul giro **Rem – Fa – Do – Sol**. Re dorico contiene Re, Mi, Fa, Sol, La, Si e Do. Questa è una linea vocale precisa per la prima metà del ritornello. Ogni colonna vale un ottavo. **·** prolunga la nota precedente, **—** indica silenzio. I numeri sono altezze MIDI, utili se vuoi inserire la guida nell’Editor dei tasti.

| Battuta e accordo | 1 | 1 e | 2 | 2 e | 3 | 3 e | 4 | 4 e |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 17 · Rem | Ho · Re 62 | suo · Mi 64 | nà · Fa 65 | to · Mi 64 | a · Re 62 | · | cà · Fa 65 | sa · Sol 67 |
| 18 · Fa | mì · La 69 | · | · | · | a · La 69 | · | — | — |
| 19 · Do | e_u · Mi 64 | na · Mi 64 | vó · Sol 67 | ce · Mi 64 | ha · Mi 64 | · | dét · Sol 67 | to · La 69 |
| 20 · Sol | chi · Si 71 | · | è · La 69 | · | · | · | — | — |

Su «e una» canta le due vocali iniziali su un solo attacco. Il La finale rimane sospeso sopra Sol e si distende quando torna Rem. Registra due versioni, una con «chi» sul Si e una sul Sol. Ascoltale alla stessa intensità e scegli quale delle due suona davvero come una domanda. Puoi cantare entrambe le prove sopra lo stesso accompagnamento A/B.

### Tre spartiti pronti da provare

Per ciascun blocco invia a Codex il prompt seguente insieme al JSON. Il JSON contiene **gli argomenti** dello strumento. Puoi incollarlo così com’è.

> Usa cubase-local e chiama soltanto midi_compose con questi argomenti. Mostrami battute, numero di note per canale, primi attacchi con altezza e durata in tick. Conserva questo spartito con la lettera indicata per la successiva registrazione.

**A · Strofa.** Gli accordi brevi cadono sul secondo e quarto movimento. Il basso attacca solo sul primo. La voce ha il primo piano. Sono attese **28 note** in quattro battute, 24 di accordi e 4 di basso.

```json
{
   "score": {
      "root": 62,
      "scale": "dorian",
      "progression": [1, 3, 7, 4],
      "tracks": [
         { "channel": 1, "role": "chords", "pattern": "....X.......x...", "gateSteps": 2, "velocity": 74 },
         { "channel": 2, "role": "bass", "pattern": "X...............", "gateSteps": 6, "velocity": 82 }
      ]
   }
}
```

**B · Ritornello.** L’armonia resta Rem – Fa – Do – Sol. Il piano tiene una triade per quasi tutta la misura e il basso anticipa il terzo movimento e la misura successiva. Sono ancora **28 note**, questa volta 12 di accordi e 16 di basso. La quantità è identica ad A, ma cambia chi sostiene il movimento.

```json
{
   "score": {
      "root": 62,
      "scale": "dorian",
      "progression": [1, 3, 7, 4],
      "tracks": [
         { "channel": 1, "role": "chords", "pattern": "X...............", "gateSteps": 14, "velocity": 74 },
         { "channel": 2, "role": "bass", "pattern": "X.....x.X.....x.", "gateSteps": 2, "velocity": 82 }
      ]
   }
}
```

**C · Ponte.** Il giro **Si diminuito – Sol – Rem – Do** mette il Si naturale in primo piano. Lascia che l’arpeggio risponda alla domanda del bambino. Sono attese **16 note**, 12 di arpeggio e 4 di basso. La prima terna melodica è Si–Re–Fa, su tre movimenti distinti.

```json
{
   "score": {
      "root": 62,
      "scale": "dorian",
      "progression": [6, 4, 1, 7],
      "tracks": [
         { "channel": 1, "role": "arpeggio", "pattern": "X...x...x.......", "gateSteps": 3, "velocity": 68 },
         { "channel": 2, "role": "bass", "pattern": "X...............", "gateSteps": 8, "velocity": 70 }
      ]
   }
}
```

**Come leggere e variare questi spartiti.** `root` è l’altezza MIDI della tonica (60 = Do, 62 = Re). `progression` assegna un grado da 1 a 7 a ogni battuta. Le scale sono `major`, `natural_minor`, `dorian` e `mixolydian`. Ogni voce deve avere un canale diverso. I ruoli sono `chords` (triadi), `bass` (fondamentale, un’ottava sotto per impostazione iniziale), `arpeggio` (fondamentale, terza, quinta cicliche), `melody` (gradi consecutivi) e `drums` (un’altezza `drumNote` per voce). Il registro delle voci intonate si può spostare con `octave` da −3 a +3, entro i limiti MIDI.

Leggi ogni `pattern` in quattro gruppi di quattro sedicesimi, senza inserire spazi nel JSON. `x` è un attacco alla velocity indicata, `X` aggiunge 12 fino al massimo di 127, il punto lascia proseguire l’eventuale nota. `gateSteps` va da 1 a 16 e la nota termina al più tardi al prossimo attacco della voce o a fine misura. Una battuta vale 1.920 tick, un movimento 480, un sedicesimo 120. In A la prima triade (62, 65, 69) entra al tick 480, dura 240 tick e torna al tick 1.440. In B la stessa triade entra al tick 0 e dura 1.680 tick. Per una voce in silenzio in un’intera sezione, omettila dalla copia montata. Il generatore richiede almeno un attacco per pattern.

### Mappa di montaggio della canzone

Monta i blocchi **dopo** la registrazione e l’assegnazione dei suoni del capitolo 4. Le battute di arrivo qui sotto sono escluse. A 92 BPM le 64 battute durano circa **2 min 47 s**, prima di eventuali code degli effetti.

| Battute | Sezione | Parti da collocare sulle tracce musicali | Cosa ascoltare |
| --- | --- | --- | --- |
| 1–5 | Intro | A × 1, solo piano | Il primo attacco arriva sul secondo movimento. Lascia vuoto il primo. |
| 5–13 | Strofa 1 | A × 2, piano e basso | Canta le quattro righe. Nei buchi del piano devono sentirsi le consonanti. |
| 13–17 | Pre | B × 1, solo basso per le prime due battute, poi anche piano | Nell’ultima battuta accorcia le parti sulla copia per lasciare vuoto il quarto movimento. |
| 17–25 | Ritornello 1 | B × 2, entrambe le voci | Sostieni «mì-a» mentre il basso continua a muoversi. |
| 25–33 | Strofa 2 | A × 2, solo piano nel primo giro, poi rientra il basso | La seconda strofa riparte più intima anche con la stessa armonia. |
| 33–37 | Pre | Riprendi il pre montato a 13–17 | La stessa pausa prepara il ritorno del ritornello. |
| 37–45 | Ritornello 2 | B × 2 | Prova una seconda voce solo sulla domanda «chi è?». |
| 45–53 | Ponte | C × 2. Togli il basso nel primo giro | Ascolta il Si–Re–Fa da solo, poi con la fondamentale. |
| 53–61 | Ritornello finale | B × 2, voce principale e raddoppio sull’ultima risposta | Controlla che «aperta la mano» resti comprensibile quando entra il raddoppio. |
| 61–65 | Coda | A × 1, solo piano. Nell’ultima battuta sostituisci Sol con Rem nell’Editor dei tasti se vuoi chiudere sulla tonica | Confronta la chiusura stabile in Rem con il finale sospeso in Sol. |

> Usando la mappa e le parti musicali già rifilate a quattro battute, preparami l’elenco degli eventi per piano e basso con inizio e fine, incluse entrate, silenzi e pause. Prima del montaggio mostrami la lista. All’ascolto confrontiamo 13–25 e 45–61 e decidiamo in quale ritornello tenere il raddoppio.

## 4. Registrare, verificare e ascoltare

### Assegnare le porte alle tracce

Avvia loopMIDI e aggiungi le tre porte musicali della tabella oltre alle due di controllo. Crea due **tracce MIDI** in Cubase, distinte dalle tracce strumento destinate all’ascolto. Per crearle via Codex usa `track_create` con `kind` uguale a `midi`. Se Cubase apre «Aggiungi una traccia», conferma una singola traccia nella DAW e usa **la stessa ricevuta** con `track_create_verify`. Crea la seconda dopo aver verificato la prima.

| Traccia di presa | Ingresso esatto | Uscita esatta | Canale di uscita |
| --- | --- | --- | ---: |
| MIDI 01 · piano/arpeggio | CubaseMCP Notes 1 | CubaseMCP Playback | 1 |
| MIDI 02 · basso | CubaseMCP Notes 2 | CubaseMCP Playback | 2 |

Nell’Inspector assegna prima l’ingresso, poi uscita e canale. Per farlo tramite bridge usa `midi_track_route` sulla traccia selezionata, un `field` per chiamata. Se hai appena creato le porte, apri una volta i menu di routing nell’Inspector. Lascia la porta Playback fuori dagli ingressi monitorati. Le sole tracce MIDI instradate a Playback devono essere quelle indicate nella presa. `midi_record_targets` deve restituire `complete = true`, i due ID e le assegnazioni esatte. Il banco del registratore arriva a **16 tracce registrabili complessive**, comprese quelle nascoste. In un progetto più grande usa un progetto di lavorazione per le prese. [Routing e prova multitraccia in Artist](VERIFICA_0.6.md)

### Registrare il blocco A senza occupare le battute della canzone

1. Riserva un’area di lavoro in fondo al progetto. Per A usa `startBar = 75`, per B la 85, per C la 95. Per A il primo attacco è a 75, il materiale dura fino a 79 e il trasporto parte da 74. Lascia spazio libero prima **e dopo** ogni blocco per l’avvio e l’arresto. Verifica visivamente le tracce nel progetto. Un controllo sul ritorno MIDI rileva solo eventi che emettono note in quella finestra.
2. Con trasporto fermo, ciclo spento, tutte le tracce disarmate e monitor spento, chiedi una rilettura preliminare sullo spartito A. Usa `midi_readback` con lo stesso `score`, `startBar`, `context` corrente e `targets` contenente gli ID in ordine di voce, prima piano poi basso. In una zona vuota l’atteso è `failed / playback_mismatch` con `expectedCount = 28` e `observedCount = 0`. Se arrivano note, individua la sorgente o scegli un’altra zona libera.
3. Per autorizzare una presa circoscritta puoi usare il prompt qui sotto. Il server richiede `confirmed = true` per la registrazione. Il risultato d’invio deve indicare `transportStopped = true`. Se l’esito è incerto controlla subito lo stato del trasporto e le parti già presenti.
4. Disarma le tracce, spegni i monitor e ripeti `midi_readback` con gli stessi quattro argomenti. Chiedi `status`, `expectedCount`, `observedCount`, `unmatchedOn`, `unmatchedOff`, `maxOnsetErrorMs`, `maxDurationErrorMs` e `toleranceMs`. Per A cerca **verified, 28/28 e zero note spaiate**. Ripeti la procedura per B (28/28) e C (16/16) con le rispettive zone e autorizzazioni.

> Nel progetto «Casa mia – laboratorio», dopo aver verificato la zona libera, autorizzo una presa del solo blocco A con primo attacco a battuta 75 su MIDI 01 e MIDI 02. Leggi gli ID attuali, arma solo queste tracce, ricontrolla il banco, usa midi_record_composition e verifica Stop. Disarma, spegni il monitor e usa midi_readback. Mostrami conteggi, scarti temporali e stato finale. In caso di discordanza conserva la presa per la diagnosi.

Nel collaudo 1.0 una partitura diversa ha restituito **40/40 note**, con errore massimo di 4,73 ms sull’attacco e 3 ms sulla durata. È un termine di confronto per capire il rapporto di lettura. Per il tuo progetto fanno fede la tolleranza e i valori appena restituiti. [Collaudo integrato](VERIFICA_1.0.md)

### Far suonare e montare le copie

Le due tracce di presa inviano dati MIDI a Playback. Per sentire la musica copia le parti verificate, **in Cubase**, sulle tracce strumento con i preset di piano e basso. Controlla che ognuna risponda al canale MIDI della sua parte e che il suo audio raggiunga Stereo Out. Tieni gli originali sulle porte di ritorno finché vuoi ripetere la verifica.

**Il bordo della parte può precedere il primo attacco di una battuta.** Conserva dapprima la posizione temporale copiando fra tracce. Sulle **copie** isola le quattro battute musicali esatte, ad esempio 75–79, con la griglia a misura e le funzioni native di divisione. Prima di duplicare, controlla l’inizio e la fine nell’Inspector o con `editing_selection`. Porta queste copie alle posizioni della mappa. In A devi trovare il primo basso sul primo movimento e il piano sul secondo. All’ascolto in Solo il meter della rispettiva traccia strumento deve seguire la frase.

Per fare un ascolto della canzone intera o un mixdown da Cubase, imposta i locatori a **1–65**, aggiungendo alla fine l’eventuale coda musicale desiderata. Escludi la zona di lavorazione a battuta 75 e oltre. Una volta modificati accordi o timing sulla copia d’ascolto, usa gli originali per verificare la presa e le copie per giudicare l’arrangiamento.

## 5. Un brano strumentale da un ostinato

**«Ultimo tram», 108 BPM, 4/4, Fa misolidio.** L’arpeggio divide gli otto ottavi della battuta in **3 + 3 + 2**. Il basso marca primo e terzo movimento, il rullante risponde sul secondo e sul quarto. Il ciclo ritmico si sente in modo diverso a seconda di quali due voci ascolti insieme. La progressione di otto battute è **Fa – Fa – Mi♭ – Si♭ – Fa – Do minore – Mi♭ – Fa**.

In un secondo progetto prepara le due tracce di presa del capitolo 4 e una terza con ingresso `CubaseMCP Notes 10`, uscita `CubaseMCP Playback`, canale 10. Sulle tracce di ascolto prepara un suono pizzicato, un basso corto e un kit in cui la nota MIDI 38 suoni un rullante. Prima della presa premi quella nota sul kit per controllare l’assegnazione. Se il suono è diverso, scegli la nota del tuo kit e conserva lo spartito aggiornato come riferimento.

**D · Tema.** Passa questo blocco a `midi_compose`. Sono attese otto battute e **56 note**, di cui 24 di arpeggio, 16 di basso e 16 di rullante. Nella prima battuta gli attacchi dell’arpeggio cadono ai tick **0, 720, 1.440**. Per la presa procedi come nel capitolo 4 con `startBar = 51` e gli ID in ordine **1, 2, 10**. Verifica il ritorno 56/56 prima di assegnare i suoni.

```json
{
   "score": {
      "root": 65,
      "scale": "mixolydian",
      "progression": [1, 1, 7, 4, 1, 5, 7, 1],
      "tracks": [
         { "channel": 1, "role": "arpeggio", "pattern": "X.....x.....x...", "gateSteps": 3, "velocity": 78 },
         { "channel": 2, "role": "bass", "pattern": "X.......x.......", "gateSteps": 4, "velocity": 76 },
         { "channel": 10, "role": "drums", "drumNote": 38, "pattern": "....X.......x...", "gateSteps": 1, "velocity": 82 }
      ]
   }
}
```

| Battute | Montaggio delle copie musicali | Prova d’ascolto |
| --- | --- | --- |
| 1–9 | Solo arpeggio. Aggiungi il basso dalla 5 | Batti il piede in quarti mentre l’arpeggio cade alternativamente sugli accenti e fra gli accenti. |
| 9–17 | Tutte e tre le voci per un giro | Ascolta dove rullante e arpeggio si incontrano sul quarto movimento. |
| 17–25 | Basso e rullante. Lascia l’arpeggio in silenzio fino alla 23, poi reintroducilo su Mi♭ | L’assenza del tema per sei battute fa percepire il suo ritorno. |
| 25–33 | Tutte le voci. Sulla copia, sposta un’ottava sopra le sole note dell’arpeggio delle ultime due battute | Il registro sale mentre il basso conserva la direzione armonica. |
| 33–41 | Arpeggio e basso. Togli il rullante subito e il basso dalla 37. Nell’ultima battuta prolunga il primo Fa sull’intera misura ed elimina i due attacchi successivi nell’Editor dei tasti | Lascia decadere il suono e scegli il punto finale del mixdown. |

Per ottenere il suono pizzicato che risponde al basso, duplica il giro già ritagliato a otto battute, poi esegui i tagli alle battute 5, 23 e 37 solo sulle copie interessate. Il cambio d’ottava e la nota lunga della coda si eseguono nell’Editor dei tasti. Il brano finito dura circa **1 min 29 s**, più la coda. Per confrontare due forme, anticipa la sezione rada 17–25 attraverso la catena Arranger e osserva se il tema rientra ancora con sufficiente contrasto.

## 6. Arrangiamento, editing e prese

### Provare un ordine prima di spostare gli eventi

Un **marker di ciclo** memorizza una coppia di locatori. Un **evento Arranger** appartiene a una traccia Arranger e può essere inserito in una catena che decide l’ordine di riproduzione. Sono utili in momenti diversi del montaggio.

1. Per tornare spesso al primo ritornello di «Casa mia», conserva i locatori attuali, metti il trasporto in Stop e imposta il locatore destro a `25.1.1.0` e il sinistro a `17.1.1.0` con `project_locate`. Rileggi entrambi. Autorizza `arrangement_section_add` su quell’intervallo. Annota il numero del marker in Cubase, sposta i locatori su un intervallo diverso e chiedi `arrangement_section_recall` con quel numero (1–9). Il riscontro atteso è il ritorno a **17–25**.
2. Per confrontare il taglio lungo e quello corto, crea nella **traccia Arranger di Cubase** gli eventi Strofa 1 (5–13), Pre (13–17) e Ritornello (17–25). Prepara una catena Strofa → Pre → Ritornello e una seconda Strofa → Ritornello. Attiva la seconda, riproduci da poco prima della fine della strofa e usa `arrangement_chain_observe` a ridosso del salto verso 17–25. Il tool osserva per circa due secondi. Il riscontro è un salto del cursore dalla fine della strofa all’inizio del ritornello. Ascolta se la parola iniziale arriva troppo presto senza il pre.
3. Leggi `arrangement_state` per verificare la disponibilità dei comandi evento. `arrangement_event_trigger` dipende dai comandi numerati dell’host. Nel progetto di collaudo Artist li ha dichiarati indisponibili anche con una catena funzionante. Al termine disattiva in Cubase la modalità Arranger per tornare alla riproduzione lineare e ripristina i locatori desiderati. [Prova nativa di marker e catena](VERIFICA_0.7.md#arrangiamento-ed-editing)

### Duplicare, spostare, dividere

Lavora su una copia già rifilata, ad esempio le quattro battute di piano. Attiva la finestra **Progetto** e seleziona il solo evento desiderato con lo strumento di selezione oggetto. Annota i locatori prima di usare `editing_selection`, che li imposta sui bordi della selezione. Più eventi selezionati producono un unico intervallo complessivo.

> Ho selezionato la parte di piano 5–9, sulla copia di lavoro con 9–13 libero. Verifica canale e bordi. Se coincidono, autorizzo una sola duplicazione. Usa editing_apply e riportami l’intervallo ottenuto. Fermati se la selezione effettiva è diversa.

Il duplicato atteso è **9–13**. Per una divisione seleziona quel duplicato, porta il cursore a `11.1.1.0`, verifica i bordi e autorizza `split`. Controlla il segmento selezionato tramite la rilettura e l’altro nella finestra Progetto. Per spostare una parte usa `move` con una destinazione libera e verifica che entrambi i bordi si siano spostati della distanza prevista. Al termine ripristina i locatori annotati. Il bridge verifica estensione e selezione esposte da Cubase. Per spostare singole note o cambiare sillabe usa l’editor della parte.

### Recording Assistant per una voce guida

Prepara una traccia audio mono chiamata **Voce guida**, assegna il tuo ingresso microfonico in Cubase e controlla il meter mentre canti il passaggio più forte. Scegli il monitoraggio adatto al tuo impianto. Per incidere soltanto il ritornello usa una copia con la zona libera, porta il cursore a 16 per una battuta di anticipo e annota locatori, ciclo e tracce già armate.

> Prepara la presa della voce guida con recording_state e recording_set. Richiedo solo «Voce guida» armata. Mostrami ID, ingresso verificabile, livello o clip disponibile, cursore 16.1.1.0 e ciclo spento. Attendi la mia conferma prima di avviare.

Dopo la verifica puoi autorizzare `recording_start` per il solo ID osservato. Canta le battute 17–24 e arresta alla fine della frase con Stop di Cubase o `transport_stop`. `recording_start` avvia la presa e il limite destro dei locatori, da solo, non la termina. Rileggi `stopped` e `recording`, disarma la traccia e riascolta «chi è?» dal progetto. Per più take configura i locatori e il ciclo in Cubase, osserva almeno un ritorno all’inizio e controlla le take nella DAW. `recording_punch_locate` porta il cursore ai punti di punch già impostati. L’abilitazione delle modalità punch e la scelta della take si controllano nell’interfaccia di Cubase. [Recording Assistant in Artist](VERIFICA_0.7.md#recording-assistant)

## 7. Mix, plugin e automazioni

### Scoprire i canali e leggere un effetto

> Inventaria i canali di MixConsole, inclusi i bus accessibili. Puoi navigare i banchi e selezionare temporaneamente i canali. Per ogni canale elenca insert occupati con numero e nome, strumento, moduli strip e destinazioni send leggibili. Segnala slot vuoti e dati indisponibili separatamente. Ripristina la selezione iniziale e conserva le impostazioni audio.

Per ogni canale selezionato fai seguire a `vst_slots` con `offset = 0` le pagine indicate da `nextOffset` fino a `null`. Per un plugin caricato, passa `slot` e `instance` a `vst_parameters` e scorri le pagine dei parametri. Usa `vst_parameter_read` per un solo indice. Per MonoDelay scegli **Mix** per titolo, annota `index`, `binding`, valore iniziale e `display`. Nella prova su Artist il valore normalizzato **0,375** corrispondeva a **37,5%**. Su una copia puoi provare quel valore con `vst_parameter_set`, rileggere il display e ripristinare il valore iniziale annotato. Con HALion Sonic puoi applicare lo stesso procedimento allo slot strumento. [Parametri, unità e riscontri VST](VERIFICA_0.5.md)

### Tenere distinta la voce dal piano

1. Seleziona il canale **audio** del piano e leggi con `mixconsole_read` la sezione `channel` (volume, pan, mute, solo), `eq` e `sends`. Per la strip sono disponibili `gate`, `compressor`, `tools`, `saturator` e `limiter` secondo i moduli caricati. Una mandata richiede una destinazione FX assegnata in Cubase.
2. Salva uno snapshot dei controlli che vuoi confrontare come nel capitolo 8. Durante il ritornello usa `mixconsole_meters` oppure `mixing_analyze` per 3.000 ms a riproduzione già avviata. Chiedi massimo campionato, canali di misura e flag di clip. Ripeti sul canale della voce nello stesso passaggio. Ascolta la sillaba «mì» quando suonano entrambi.
3. Per provare una collocazione diversa, a trasporto fermo chiedi a `mixing_balance_plan` un piano per il **solo pan del piano a −0,25**, poi decidi se applicarlo. In questo strumento il pan va da −1 (sinistra) a +1 (destra). **Nella scrittura diretta** `mixconsole_set` il pan è normalizzato da 0 a 1, con centro a 0,5. Un fader normalizzato usa una curva propria. Per modifiche espresse in dB leggi sempre il display del canale dopo la scrittura.
4. Se vuoi confrontare l’effetto del riverbero, scegli una mandata assegnata e annota destinazione, livello, attivazione e pre/post. Prova una variazione alla volta usando `parameter` e `binding` correnti. Rileggi e ascolta lo stesso ritornello. La variazione nel meter documenta il livello campionato, mentre l’ascolto chiarisce se la voce è diventata più leggibile. [EQ, strip, mandate e meter in Artist](VERIFICA_0.4.md)

### Un gesto di automazione prima del ritornello

Prova a far emergere l’eco dell’ultima parola del pre. Carica MonoDelay su un canale di prova e controlla che **Feedback** compaia fra i binding continui di `automation_vst_bindings` per quell’istanza. Per il volume o una mandata usa invece il binding da `mixconsole_read`. Nel caso VST il bridge verifica i primi otto controlli mappati dall’host. Un parametro leggibile con DirectAccess può quindi mancare fra quelli automatizzabili dal bridge.

1. Nella copia di lavoro prepara Touch senza Fill, 4/4 a tempo fisso, ciclo spento. Riserva le battute **15–17**. A trasporto fermo annota Read e Write con `automation_state`, autorizza l’abilitazione di Read e Write con `automation_set`, poi porta il cursore all’inizio della zona.
2. Durante Play chiedi `automation_write_curve` sul binding osservato, da **0,20 a 0,40**, forma `exponential`, durata **1.300 ms**. Autorizza espressamente la sostituzione solo fra `15.1.1.0` e `17.1.1.0`. Il gesto deve iniziare e finire dentro l’intervallo. Annota posizione effettiva iniziale e finale. Le durate accettate per un singolo gesto sono **100–1.400 ms**.
3. Arresta, spegni Write, lascia Read attivo. Torna all’inizio, avvia una seconda riproduzione e usa `automation_read_curve` sullo stesso binding in corrispondenza del gesto. Confronta andamento, posizioni e display. Il collaudo su MonoDelay ha riletto una salita da **20,8% a 40,0%**. Un crescendo di otto battute si può disegnare nella corsia nativa di Cubase. La lettura del bridge restituisce campioni della curva riprodotta. [Esempi di quattro automazioni](VERIFICA_0.7.md#automazioni)

## 8. Snapshot e recupero

### Confrontare due ritornelli e conservare solo una modifica

Immagina di preferire il panorama della versione B e il delay della versione A. A trasporto fermo, seleziona il canale ed esamina i parametri. Per un confronto statico controlla se un’automazione Read governa uno di questi valori. Annota lo stato e scegli un tratto o un’impostazione in cui il confronto abbia senso.

1. Con `snapshot_capture` salva **Ritornello A** includendo pan del piano, livello della sua mandata e Mix di MonoDelay. Scegli unicamente i controlli esposti in quel progetto e conserva l’ID. Per ritrovarlo usa `snapshot_list` e `snapshot_get`.
2. Chiedi `workflow_plan` per due passi ordinati, pan del piano leggermente a sinistra e Mix del delay al 25% se il plugin espone quella scala. Fatti mostrare valori iniziali e obiettivi. `workflow_validate` verifica le precondizioni. Dopo la tua autorizzazione `workflow_run` applica il piano. Una lettura finale controlla i valori. Salva **Ritornello B** con gli stessi target di A.
3. Con `snapshot_compare` passa gli ID di A e B come `left` e `right`. Individua la chiave del Mix di MonoDelay. Per tenere il pan di B, autorizza `snapshot_restore` dall’ID di A con `keys` contenente **solo la chiave del Mix**. Un terzo snapshot deve risultare uguale ad A sul delay e uguale a B sul panorama. Senza `keys` il ripristino riguarda tutti i controlli acquisiti.

### Quando si interrompe un piano

Puoi esercitarti su una copia con due controlli sacrificabili, ad esempio pan e volume. Chiedi di eseguire solo il primo passo con `maxSteps = 1`. A piano in pausa cambia manualmente il volume, poi chiedi la validazione e il tentativo autorizzato di proseguire. Il secondo passo trova una precondizione diversa. Apri `workflow_status` e controlla la fase `partial`, il passo già applicato e quello ancora in attesa.

> Recupera dal giornale il piano parziale. Mostrami valore iniziale, valore rilevato e obiettivo dei due passi. Voglio conservare il volume impostato a mano. Proponi il rollback del solo lavoro già applicato e attendi conferma.

Con `workflow_recover` e `rollback` il pan applicato viene compensato se il suo valore è ancora quello atteso. Se preferisci finire il piano, riporta consapevolmente il volume alla precondizione, convalida e usa `resume` con conferma. In caso di `rollback_conflict` rileggi il controllo cambiato prima di decidere quale valore mantenere. Gli ID si ritrovano con `workflow_list`. Snapshot, misure e giornali vivono nell’archivio locale `%LOCALAPPDATA%\CubaseMCP\studio`, configurabile con `CUBASEMCP_STATE_DIR`. Per conservare la canzone salva anche il progetto e i suoi media in Cubase. [Prova di errore parziale e recupero](VERIFICA_0.8.md)

## 9. Misurare il master

**Misura prima di scegliere la correzione.** Un meter di canale campiona il livello durante una finestra. Per il loudness integrato in LUFS e il massimo true peak in dBTP usa il modulo **Loudness di SuperVision** sul bus che ascolti. I valori di un ritornello descrivono quel ritornello. Per il dato di consegna ripeti sull’intero programma, con attacco e coda definiti.

1. Apri un progetto con segnale audio sul bus **Stereo Out**. In Cubase inserisci SuperVision su un insert **post-fader**, per esempio 15 se libero. Apri l’editor, scegli Loudness in **LUFS** e attiva **Reset Module Values on Start** e **Hold Current Values on Stop** (verifica nel modulo le opzioni equivalenti al reset all’avvio e al mantenimento allo stop). Lascia l’editor aperto. Controlla bus e numero dell’insert attraverso `mixconsole_channels` e `vst_slots`.
2. Scegli un passaggio e specifica inizio, fine esclusa, BPM e durata. In 4/4 a tempo fisso i secondi sono `battute × 240 / BPM`. Ad esempio **1–9 a 120 BPM** dura **16.000 ms** e copre otto battute. Per includere tutta la battuta 9 misura fino all’inizio della 10, per **18.000 ms**. Il ritornello 17–25 di «Casa mia» a 92 BPM richiede circa **20.870 ms**.
3. Con ciclo spento e trasporto fermo porta il cursore all’inizio. Fornisci a `mastering_capture` contesto, ID del bus, numero dell’insert, etichetta `scope`, `durationMs`, `targetLufs` e `ceilingDbtp`. Lo strumento avvia Play, osserva gli aggiornamenti, ferma la DAW e salva un ID. Chiedi inizio e fine effettivi, `changedPolls`, loudness integrato e true peak. Una lettura singola con `supervision_read` può restituire l’ultimo valore trattenuto.
4. Per una prova A/B conserva la prima misura, prepara un piano con `mastering_chain_plan` e decidi se eseguirlo. Dopo la modifica riporta il cursore allo stesso inizio e usa gli stessi durata, bus, modulo ed etichetta. Con `mastering_compare` passa gli ID `before` e `after`. Per una traccia di riferimento diversa indica espressamente il confronto di riferimento. Il polling e il tempo dello Stop possono spostare il termine effettivo di una frazione di battuta.

> In «CubaseMCP 1.0 - Production», misura Stereo Out dal principio della battuta 1 al principio della 9, a 120 BPM. Usa l’insert post-fader di SuperVision verificato nel rack. Per questa prova usa −29 LUFS e tetto −1 dBTP. Riporta la misura, il margine di guadagno e il picco previsto con la sola variazione di gain. Proponi la correzione e lascia i controlli ai valori originali.

Nel collaudo **1.0** su quel passaggio il punto A misurava **−25,3 LUFS e −8,31 dBTP**. Un trim teorico di **−3,7 dB** porterebbe a circa −29 LUFS e −12,01 dBTP. Nel confronto realmente effettuato il fader riletto a **−3,62 dB** ha prodotto **−28,9 LUFS e −11,87 dBTP**. Sono risultati del materiale Ring05 e degli obiettivi scelti per la prova. Il guadagno statico suggerito è il minore fra correzione di loudness e margine al tetto true peak. Se il margine al picco si esaurisce prima del target, valuta con l’ascolto una diversa dinamica e ripeti la misura. Con questa configurazione il plugin Audio Probe VST3 non è necessario per LUFS e dBTP. [Mastering A/B della 1.0](VERIFICA_1.0.md#mastering-ab) · [Condizioni di lettura e valutazione di Audio Probe](VERIFICA_0.9.md)

### Chiudere la canzone ed esportare un ascolto

Riproduci la forma lineare una volta dall’attacco alla coda. Ai passaggi 16–17, 44–45 e 52–53 ascolta rispettivamente la pausa prima del ritornello, l’ingresso dell’arpeggio e il ritorno del basso. Se una frase vocale è troncata o una parte entra una battuta in anticipo, correggi il montaggio e riascolta la transizione.

Per «Casa mia» porta il locatore sinistro a 1 e il destro a 65 o alla fine della coda audio. Per «Ultimo tram» parti da 1 e usa 41 come primo riferimento per la fine. In Cubase apri l’esportazione del mixdown audio, scegli Stereo Out, l’intervallo dei locatori e il formato desiderato. Salva l’ascolto e controlla inizio, ultimo accordo e decadimento. L’esportazione si conclude nella DAW. Annota accanto al file il nome della versione del progetto e l’ID della misura finale.

## 10. Quando il risultato non torna

Leggi insieme **strumento, stato e campo osservato**. `sent` significa che la richiesta o il gesto è stato inviato. `verified` riguarda il dato specifico controllato, ad esempio il cursore, il valore di un fader oppure le note restituite. Con `failed` usa il motivo fornito. Con `unknown` rileggi prima di ripetere un’azione che possa creare una parte, una traccia o una seconda presa.

| Sintomo o esito | Cosa controllare | Quando riprendere |
| --- | --- | --- |
| Il client non trova il server o la sonda non verifica il collegamento | Controlla il percorso con `codex mcp get cubase-local`, riapri la chat, avvia loopMIDI, verifica i due nomi Control e la pagina Bridge nel progetto aperto. Usa `midi_list_devices` e la sonda | `server_info` restituisce 1.0.0 e `cubase_status` conferma il mapping. |
| `stale_context`, `channel_selection_changed` o `binding_changed` | Rileggi progetto attivo nella DAW, contesto, canale selezionato, slot e binding dopo una ricarica o sostituzione | Hai di nuovo l’identità del controllo voluto. |
| Una traccia appena richiesta risulta `sent` | Controlla il dialogo «Aggiungi una traccia» e verifica la ricevuta originaria | Compare un solo nuovo ID. |
| Registrazione respinta o `check_track_ids_routing_and_record_enable` | Controlla `complete`, ordine degli ID, porte, canale forzato e armamento. Controlla altre tracce instradate a Playback. Per rileggere spegni armamento e monitor dei destinatari | Il banco espone esattamente la configurazione del capitolo 4. |
| `playback_mismatch` dopo la presa | Guarda `observedCount`. Con zero note verifica uscita Playback, mute e battuta. Con note in più cerca doppioni o altre sorgenti. Se cambia altezza o velocity verifica trasposizione ed effetti MIDI | Una nuova **riproduzione** delle parti esistenti restituisce il conteggio e gli scarti attesi. |
| La verifica MIDI riesce ma dagli altoparlanti non si sente nulla | Controlla sulla copia musicale strumento, preset, canale MIDI, mute/solo, meter e uscita audio | Suonando la parte si muovono il meter dello strumento e quello di Stereo Out. |
| Curva o valore che cambia dopo la scrittura | Leggi Read/Write, corsie esistenti, intervallo autorizzato e binding. Per verificare una curva lascia Read acceso e Write spento | La riproduzione indipendente restituisce l’andamento previsto. |
| `daw_operation_busy` o Stop incerto | Attendi il termine dell’operazione già attiva o cancellala dal client. Interroga `transport_state`. Se occorre fermare il trasporto usa `transport_stop` o Stop in Cubase | Cubase riporta `stopped = true` e `recording = false`. |
| `no_live_supervision_updates` o misura vuota | Verifica segnale al bus, editor aperto, Loudness in LUFS, reset all’avvio, hold allo stop e modulo attivo | Una nuova cattura osserva cambiamenti durante il passaggio e restituisce le misure. |
| Il workflow si ferma a metà | Conserva l’ID e leggi `workflow_status`. Identifica quali passi sono stati applicati e quale precondizione è cambiata | Scegli ripresa o compensazione secondo il capitolo 8. |

## 11. Indice degli strumenti

I nomi sono quelli pubblicati dall’eseguibile 1.0.0 con `tools/list`. In Codex basta descrivere il risultato desiderato. Se vuoi ripetere un passaggio alla lettera, indica il nome e chiedi i campi osservati. Per argomenti e valori ammessi consulta lo schema restituito dal tuo server. [Riferimento dei comandi](../README.md#strumenti) · [Contratto MCP](MCP_PROTOCOL.md)

| Operazione | Strumenti |
| --- | --- |
| Server, porte e collegamento | `server_info`, `system_info`, `diagnostics`, `midi_list_devices`, `cubase_status` |
| Trasporto e posizione | `transport_state`, `transport_play`, `transport_stop`, `transport_record`, `transport_set_cycle`, `transport_set_metronome`, `transport_set_tempo`, `project_locate` |
| Tracce di progetto | `tracks_list`, `tracks_bank`, `track_select`, `track_create`, `track_create_verify` |
| Canali, EQ, strip, mandate e meter | `mixconsole_channels`, `mixconsole_bank`, `mixconsole_select`, `mixconsole_read`, `mixconsole_set`, `mixconsole_meters` |
| Plugin caricati e parametri | `vst_slots`, `vst_parameters`, `vst_parameter_read`, `vst_parameter_set` |
| Spartiti, porte musicali e ritorno | `midi_compose`, `midi_record_targets`, `midi_track_route`, `midi_record_composition`, `midi_readback` |
| Automazioni | `automation_state`, `automation_set`, `automation_vst_bindings`, `automation_write_curve`, `automation_read_curve` |
| Marker e Arranger | `arrangement_state`, `arrangement_section_add`, `arrangement_section_recall`, `arrangement_chain_observe`, `arrangement_event_trigger` |
| Eventi selezionati | `editing_selection`, `editing_apply` |
| Recording Assistant | `recording_state`, `recording_set`, `recording_start`, `recording_punch_locate` |
| Snapshot selettivi | `snapshot_capture`, `snapshot_list`, `snapshot_get`, `snapshot_compare`, `snapshot_restore` |
| Piani reversibili e giornali | `workflow_plan`, `workflow_validate`, `workflow_run`, `workflow_status`, `workflow_list`, `workflow_recover` |
| Mixing e mastering | `mixing_analyze`, `mixing_balance_plan`, `supervision_read`, `mastering_capture`, `mastering_compare`, `mastering_chain_plan` |

Per ritrovare ciò che hai composto, salva il progetto Cubase con i media e annota per ogni blocco lettera, spartito, BPM, battuta di presa, nomi delle tracce, esito di rilettura e posizione nel montaggio. In questo modo puoi cambiare una strofa e ricostruire il suo accompagnamento anche in una sessione successiva.
