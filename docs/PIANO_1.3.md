# Piano di sviluppo 1.3 · Musical Theory Engine

**30 novembre 2026.** Il musicista deve poter chiedere quali accordi sostiene il basso, in quale tonalità si possono leggere e come cambierebbe la conduzione delle voci con un basso vincolato. La 1.3 deve rispondere a partire da un documento musicale versionato, citare le note che sostengono ogni interpretazione e rendere esplicite le alternative plausibili. Il criterio di chiusura è una suite eseguibile a Cubase chiuso, con esempi a risultato noto e proprietà invarianti. La frase rivista della 1.2 fornisce il primo confronto con un'esecuzione reale. [Visione 2.0, §§ 6 e 11](VISION_2.0.md) · [Decisione di chiusura 1.2](DECISIONS.md#chiusura-della-milestone-12-nel-perimetro-assistito)

## Evidenze di partenza

| Prova su Artist 16.0.5 | Conseguenza per la 1.3 |
| --- | --- |
| Due parti da 17 a 23, note nelle misure 18–21. Dopo la riapertura, 24 note di accordi sul canale 1 e 16 di basso sul 2. Il solo primo Do2 del basso è passato da velocity 104 a 96. | Distinguere bordi della parte, attacchi, durata e ruolo delle voci. Usare le due versioni per verificare che una correzione di dinamica conservi accordi e gradi in questo esempio. [Parte realizzata](VERIFICA_1.2_REVISIONE.md) · [Copia riaperta](VERIFICA_1.2_CHIUSURA.md) |
| Le triadi suonate sono Do, Fa, Sol, Do maggiore. L'Editor elenco mostra il registro e il canale. Sul ritorno MIDI si misurano altezza, velocity e tempi con piccoli scarti dalla griglia. | Conservare nel corpus lo spartito atteso e un'osservazione indipendente. Dichiarare origine e tolleranza del confronto. Lo spelling enarmonico, l'identità delle voci interne e la funzione armonica richiedono un'indicazione dell'autore o un'ipotesi. [Spartito di riferimento](VERIFICA_0.6.md#partitura) · [Confronto delle note](VERIFICA_1.2_CATTURA.md) |
| A misura 20 due copie distinte hanno riprodotto il cambio 120 → 90 BPM e quello 4/4 → 3/4. Il confronto automatico con la DAW è qualificato in 4/4 a tempo fisso. | Verificare offline le conversioni su mappe esplicite. Usare i tempi osservati come riscontro separato. Conservare come tali i messaggi espressivi campionati, compreso lo scarto iniziale di un'unità sul CC1. [Posizioni, tempi ed espressione](VERIFICA_1.2_ESTENSIONI.md) |
| Il suono è stato verificato con «House Piano Chords» e «Basic Saw Bass». Alla riapertura sono serviti il percorso della copia e una nuova associazione. | Il ruolo logico di accordi o basso appartiene al documento. Preset, porta, canale e contesto di attivazione descrivono quella realizzazione in Artist. [Ascolto e routing](VERIFICA_1.2_AUDIO.md) · [Recupero](VERIFICA_1.2_CHIUSURA.md) |

Il compilatore esistente genera `ScoreNote` a 480 tick per quarto da quattro scale e da un grado per misura. Il confronto 1.2 già accoppia le note e segnala campi discordanti, messaggi spaiati e casi ambigui. Riutilizzare queste rappresentazioni al confine MIDI. Sviluppare la teoria in C# nello stesso eseguibile, con funzioni utilizzabili senza aprire porte o avviare il bridge. [Compilatore](../src/CubaseMCP/Midi/Composition.cs) · [Confronto](../src/CubaseMCP/Midi/NoteReadback.cs) · [Test esistenti](../tests/CubaseMCP.UnitTests/ComposerTests.cs)

## Incrementi e prove di accettazione

### 1. Rappresentare la frase rivista

**Completato il 30 novembre 2026.** Il documento versione 1 conserva le due parti e i tick dell'editor. La suite offline confronta 40 note per revisione e isola il passaggio da 104 a 96 sul primo Do2 del basso. [Corpus, prove e istruzioni](VERIFICA_1.3_DOCUMENTO.md)

Partire sul branch `codex/milestone-1.3` dal commit che registra l'approvazione 1.2. Acquisire come riferimenti il collaudo `2c0d5f9`, il catalogo dei 70 strumenti e il verbale della copia riaperta. Definire la prima versione dello schema JSON con identità e revisione del documento, unità di tempo, mappe di tempo, metrica e tonalità, voci logiche, parti ed eventi. Assegnare identificatori stabili a voci ed eventi per riferire analisi e revisioni. Dichiarare l'origine dei dati e conservare la relazione tra la posizione locale di una nota e la posizione della sua parte nel brano.

**Prima consegna.** Un caso xUnit autonomo e riproducibile nel repository, ricavato dallo spartito e dalle letture di Artist. Usare intervalli semiaperti, 480 tick per quarto e una convenzione di ottava esplicita (nel progetto Artist MIDI 60 è Do3). Serializzare, rileggere, validare e confrontare il documento. Il confronto deve ritrovare entrambe le parti nell'intervallo `[17.1.1.0, 23.1.1.0)`, 24 + 16 note e un solo campo musicale diverso tra le revisioni, la velocity del MIDI 48 sul primo attacco del basso. Provare versione di schema sconosciuta, riferimento a parte o voce inesistente e durata invalida. La suite deve funzionare anche su un checkout privo dei CPR e dei log locali.

### 2. Calcolare intervalli, scale e accordi

**Completato il 1° dicembre 2026.** Verificati offline i sei profili di scala, le qualità delle triadi e delle settime, i rivolti e la trasposizione con conservazione dello spelling al ritorno. [Casi musicali e prova Native AOT](VERIFICA_1.3_TEORIA.md)

Rappresentare nome della nota, alterazione e registro, con conversione esplicita in altezza MIDI. Costruire e trasporre scale, triadi e accordi di settima. Aggiungere alle quattro scale del compilatore la minore armonica e la minore melodica, dichiarando la convenzione direzionale scelta. Verificare grado, qualità, fondamentale e rivolto, compresi accordi fuori dalla tonalità dichiarata.

**Accettazione.** Do–Mi–Sol e Mi–Sol–Do condividono la fondamentale e hanno bassi e rivolti diversi. In La minore armonica il settimo grado è Sol diesis. Do diesis e Re bemolle coincidono come numero MIDI e mantengono lo spelling fornito. Trasporre di un intervallo e del suo inverso recupera le altezze nel registro valido. Una trasposizione oltre 0–127 restituisce un errore esplicito. Ripetere i casi storici del compilatore con le quattro scale già supportate.

### 3. Analizzare tonalità e progressione

**Completato il 1° dicembre 2026.** Le due revisioni restituiscono I–IV–V–I con gli ID di accordi e basso. Verificati la stima di Do maggiore, l'ambiguità di Do–Mi, la trasposizione in Re e l'invarianza al riordino degli attacchi. [Risultati e comando offline](VERIFICA_1.3_ARMONIA.md)

Per una finestra musicale restituire ipotesi ordinate di tonalità, accordo, rivolto e funzione, con riferimenti agli eventi, al basso e alla posizione metrica. Dichiarare il criterio che raggruppa attacchi quasi simultanei e il trattamento dei raddoppi e delle note di passaggio. Distinguere la tonalità dichiarata dall'autore da quella stimata. Un'analisi con indizi insufficienti deve poter restituire più letture o un esito indeterminato.

**Accettazione.** Sulla frase rivista, con Do maggiore dichiarato, ottenere I–IV–V–I nelle misure 18–21 e identificare il ritorno Sol → Do. A tonalità omessa verificare quali indizi sostengono Do maggiore. In un secondo caso, le sole note Do e Mi ammettono più completamenti. Trasporre la frase da Do a Re deve trasporre le fondamentali e conservare i gradi nella nuova tonalità. Permutare l'ordine degli attacchi simultanei deve conservare il risultato. Il rapporto deve dichiarare quando uno spelling è dedotto.

### 4. Valutare conduzione delle voci e contrappunto

**Completato il 1° dicembre 2026.** Il confronto Am → Fa/La conserva il basso e ordina due disposizioni con costi 3 e 17. Verificati i moti fra linee identificate, la valutazione delle quinte nei due profili, gli accoppiamenti ambigui e i registri incompatibili. [Prove offline e comando](VERIFICA_1.3_VOCI.md)

Con voci identificate, confrontare disposizioni per note comuni, distanza in semitoni, estensione e incroci. Descrivere i moti contrari, obliqui e paralleli. Rendere espliciti il profilo stilistico e i suoi pesi. Consentire un basso vincolato e motivare le alternative praticabili. Su dati polifonici privi di identità di voce, rendere visibili gli accoppiamenti ambigui prima di attribuire incroci o parallele.

**Accettazione.** Nell'esempio Am → F/La della visione, una disposizione conserva La e Do mentre Mi sale a Fa. Confrontarla con una seconda disposizione ammissibile e spiegare la preferenza del profilo scelto. Su due linee esplicite, Do–Sol → Re–La produce quinte parallele. Il passaggio Do–Mi → Do–Fa produce moto obliquo. Un profilo contrappuntistico segnala le quinte, un profilo che le ammette conserva la stessa osservazione con una valutazione diversa. In ogni alternativa verificare identità, altezze e tempi della voce bloccata. Se i registri imposti escludono ogni soluzione, restituire il vincolo incompatibile.

### 5. Verificare il motore offline e confrontarlo con Artist

**Completato il 1° dicembre 2026.** Il client Codex invoca le due analisi dall'EXE Native AOT estratto. Confermati i 40 ID della frase, le due disposizioni con basso vincolato e la compatibilità dei cataloghi. Una nuova copia in Artist 16.0.5 ha riprodotto le 40 note della revisione 2. [Richieste eseguibili, misure e verbale](VERIFICA_1.3_MCP.md)

Esercitare dall'EXE Native AOT estratto una richiesta MCP di sola analisi su documento versionato, con Artist chiuso e senza aprire porte musicali. Verificare risposta, riferimenti agli eventi, diagnostica degli input invalidi e ripetibilità a parità di documento e profilo. Esporre il nuovo contratto in modo additivo. Confrontare campi e ordine delle 70 definizioni 1.2 e delle 66 stabili su entrambe le revisioni MCP già supportate.

**Riscontro in Artist.** Aprire una nuova copia di `Frase verificata.cpr`, verificarne il percorso, eseguire discovery e nuova associazione, quindi avviare Play da misura 17 con il bridge installato. Confrontare le 40 note con il riferimento rivisto, i bordi con la riga info e le triadi individuate con l'Editor elenco. Usare una porzione della stessa frase per mostrare un caso con evidenza armonica insufficiente. Per le mappe simboliche provare a parte il quarto a 90 BPM (666,7 ms) e il passaggio da 20.3 a 21.1 in 3/4. Registrare separatamente il calcolo esatto e i campioni misurati del quarto incremento 1.2.

## Criteri di chiusura

- **Dominio musicale.** Consegnare lo schema versionato e un corpus con fonti, input e risultati attesi. Eseguire offline i casi positivi, negativi e ambigui dei cinque incrementi, incluse le proprietà di trasposizione, stabilità dei gradi, riordino degli eventi simultanei, conservazione della voce vincolata e serializzazione senza perdita.
- **Utilizzo.** Consegnare un esempio eseguibile di analisi e un confronto fra due disposizioni con motivazioni verificabili. Nel verbale indicare per ogni conclusione gli eventi osservati, le convenzioni applicate e le interpretazioni alternative. La composizione originale da brief e lo sviluppo motivico sono obiettivi della 1.4.
- **Compatibilità e protezione.** Conservare stato, copie e pacchetti di prova in `artifacts/1.3/`. Documentare separatamente build Release con XML, test xUnit, collaudo offline del binario Native AOT, client Codex e confronto in Artist. I riferimenti 1.2 sono 109 test xUnit e 198 verifiche di integrazione. Controllare tag e digest di ZIP ed EXE 1.0.0, cataloghi MCP e integrità del CPR sorgente. Aggiornare la matrice con modalità di accesso ed evidenze alla conclusione di ogni incremento. [Baseline stabile](VERIFICA_1.1_CHIUSURA.md#integrità-e-riscontri-locali) · [Matrice delle capacità](CAPABILITIES.md)
