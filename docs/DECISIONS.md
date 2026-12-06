# Decisioni architetturali

## Chiusura della 2.0.0 nel perimetro assistito

Il 6 dicembre 2026 il responsabile ha approvato la chiusura su `main` nel perimetro assistito, subordinata alla misura di *Neon Dreams* r6. Artist ha esportato tutte le 112 battute e la coda da Stereo Out. Sul WAV risultano −16,09 LUFS integrati e un massimo stimato di −3,24 dBTP. Per questa prova il responsabile ha richiesto la sola misura. La scelta tra le due frasi r5 e r6 resta aperta per il musicista.

La composizione e la presa MIDI delle quattro voci sono state collaudate. In Artist l’identificazione della copia, il routing nell’Inspector, la correzione di una durata, il caricamento dei preset, il montaggio sulle tracce strumento e il salvataggio hanno richiesto interventi assistiti. Il commit di chiusura su `main` identifica la milestone. Su autorizzazione del responsabile lo ZIP collaudato e il suo checksum sono distribuiti direttamente in `dist/` su `main`. [Prove, limiti e impronte](VERIFICA_2.0.md)

## Chiusura della milestone 1.9 nel perimetro offline

Il 3 dicembre 2026 il responsabile del progetto ha approvato la chiusura della **1.9 Integrated Production Preview** nel perimetro offline collaudato sul commit `af87b83` di `main`. Su Native AOT, Codex ha verificato l’intro di *Neon Dreams* in Assistant, la proposta di 32 battute in Co-Composer e la forma di 112 battute in Autonomous Composer. La rilettura della partitura r3 con il suo Blueprint restituisce gli stessi 1.462 eventi, inclusi i 366 della r2 nelle prime 32 battute. Registrazione, playback e misure audio in Artist restano da qualificare per questo brano.

Il collaudo comprende 392 test xUnit, 34 controlli d’integrazione su *Neon Dreams* e 24 controlli di regressione del workflow creativo. Entrambi i protocolli MCP espongono 83 strumenti e conservano le 82 definizioni della 1.8 nello stesso ordine. [Perimetro, risultati e impronte](PIANO_1.9.md#quarto-incremento--anteprima-via-mcp)

## Chiusura della milestone 1.8 nel perimetro offline

Il 3 dicembre 2026 il responsabile del progetto ha approvato la chiusura della **1.8 AI Creative Composer** nel perimetro offline collaudato sul commit `1198aad` di `main`. Su *Curva in Re* Codex ha generato due armonizzazioni, rivisto il solo accordo della battuta 2 di «aperta» e confrontato «tonica» r1 e «aperta» r2 sull’eseguibile Native AOT. Le 16 note della melodia coincidono in entrambe le versioni. La scelta musicale resta affidata all’ascolto. La chiusura riguarda la composizione e la verifica simbolica.

Il collaudo comprende 350 test xUnit, 40 controlli del workflow creativo e 20 di regressione del Blueprint r4. Su entrambi i protocolli MCP sono presenti 82 strumenti, con le 79 definizioni della 1.7 nello stesso ordine. [Perimetro, risultati e impronte](PIANO_1.8.md#quarto-incremento--workflow-creativo-via-mcp)

## Chiusura della milestone 1.7 nel perimetro offline

Il 3 dicembre 2026 il responsabile del progetto ha approvato la chiusura della **1.7 Production Workflow Engine** nel perimetro offline collaudato sul commit `76bfdf1` di `main`. Il Blueprint identifica piano e partitura, controlla dipendenze e approvazioni e conserva una ricevuta per ogni fase completata. Su r4 sono stati verificati pausa, conflitto, disconnessione e cancellazione. La registrazione e la verifica delle 42 note delle battute 25–32 sono simulate sulla partitura. L’esecuzione di un Blueprint in Artist richiederà un collaudo dedicato.

Da un nuovo processo Native AOT, Codex ha ripreso dalle ricevute di `preview` e `record` ed eseguito solo `verify`. La ripresa successiva ha eseguito zero fasi. Il collaudo comprende 314 test xUnit e 38 verifiche del workflow su STDIO e Codex. Entrambi i protocolli espongono 79 strumenti e conservano le 77 definizioni della 1.6 nello stesso ordine. [Perimetro, prove e impronte](PIANO_1.7.md#quarto-incremento--workflow-via-mcp)

## Chiusura della milestone 1.6 nel perimetro collaudato

Il 3 dicembre 2026 il responsabile del progetto ha approvato la chiusura della **1.6 Advanced Audio Intelligence** sul commit `22cc697`. Il confronto offline misura picco, RMS, cresta e correlazione di finestre stereo. Le letture archiviate di SuperVision su Stereo Out, insert 15 post-fader, danno per Ring05 −3,5 LU e −3,60 dB di differenza B − A. La prova in Artist comprende le 42 note della ripresa di r4 e due ascolti A/B. Il musicista ha riferito «non ho sentito grandi differenze». Il fader del basso è stato riportato a 0,00 dB e riletto dopo la riapertura. [Piano e fonti di misura](PIANO_1.6.md) · [Verbale di ascolto](VERIFICA_1.6_ASCOLTO.md)

Il client Codex ha ripetuto il caso della sinusoide sull’eseguibile Native AOT estratto. Sono passati 282 test xUnit e 64 verifiche del rapporto audio. Entrambi i protocolli MCP conservano le 76 definizioni della 1.5 nello stesso ordine e aggiungono `audio_compare_samples` in posizione 77. [Collaudo e impronte degli artefatti](VERIFICA_1.6_MCP.md)

## Chiusura della milestone 1.5 a Cubase chiuso

Il 2 dicembre 2026 il responsabile del progetto ha approvato la chiusura della **1.5 Arrangement & Orchestration** nel perimetro collaudato a Cubase Artist chiuso. Il codice collaudato è il commit `bb12e77` su `codex/milestone-1.5`. L’approvazione comprende la forma di 32 battute su tre voci, la revisione delle sei velocity del pad, la transizione alla ripresa al tick 46080 e la revisione di densità del basso con blocchi per voce e sezione, origini per ID e ripetibilità. [Piano e partiture](PIANO_1.5.md) · [Matrice delle capacità](CAPABILITIES.md)

Dal client Codex, sull’EXE Native AOT estratto, sono stati verificati forma, ruoli, differenze r3–r4 e anteprime MIDI di 178 e 180 note. Il collaudo ha superato 253 test xUnit e 61 verifiche di integrazione, di cui 23 dal client Codex. Su entrambi i protocolli MCP il catalogo conserva le 75 definizioni della 1.4 e aggiunge `music_arrange_theme` in posizione 76. La realizzazione sonora e l’ascolto dell’arrangiamento in Artist richiedono un distinto riscontro nella DAW. [Verbale approvato e impronte degli artefatti](VERIFICA_1.5_MCP.md)

## Chiusura della milestone 1.4 a Cubase chiuso

Il 1° dicembre 2026 il responsabile del progetto ha approvato la chiusura della **1.4 Advanced Composition Engine** nel perimetro collaudato a Cubase chiuso. Il codice di riferimento è il commit `197a9ac` su `codex/milestone-1.4`. L'approvazione comprende la generazione della variante ritmica, la frase di proposta e risposta con le origini per evento, la composizione di *Curva in Re* da brief, il confronto tra revisioni e l'anteprima MIDI in memoria. [Piano e partiture](PIANO_1.4.md) · [Matrice delle capacità](CAPABILITIES.md)

La build Release ha superato 239 test xUnit. Sull'EXE Native AOT estratto sono passate 84 verifiche musicali via STDIO e 22 dal client Codex. Il catalogo conta 75 strumenti e conserva campi e ordine delle 72 definizioni della 1.3 sia su `2025-11-25` sia su `2026-07-28`. Una prova di riproduzione, registrazione o rilettura in Cubase Artist richiederà un collaudo distinto. [Verbale approvato e impronte degli artefatti](VERIFICA_1.4_MCP.md)

## Chiusura della milestone 1.3 nel perimetro collaudato

Il 1° dicembre 2026 il responsabile del progetto ha approvato la chiusura della **1.3 Musical Theory Engine**. Il perimetro comprende il documento musicale v1, intervalli, scale e accordi, analisi di tonalità e progressione, conduzione delle voci con profili e vincoli espliciti. La candidata Native AOT win-x64 espone le due analisi di sola lettura tramite MCP. Il catalogo conta 72 strumenti e conserva campi e ordine delle definizioni 1.0 e 1.2 su entrambe le revisioni del protocollo. [Piano e criteri di chiusura](PIANO_1.3.md) · [Matrice delle capacità](CAPABILITIES.md)

Con Artist chiuso, il client Codex ha ottenuto I–IV–V–I per la frase rivista, con i riferimenti ai 40 eventi, e due disposizioni di La minore → Fa/La con basso vincolato. Su una copia identificata e associata in Artist 16.0.5 con il bridge 0.8.0, la cattura passiva ha confermato 40/40 note in 4/4 a 120 BPM. L'Editor elenco ha confermato le triadi e la riga info i bordi delle due parti. I cambi di tempo e metrica della 1.3 sono stati verificati sulle mappe simboliche. Il verbale distingue le prove offline, le invocazioni del client e le osservazioni nella DAW. [Collaudo approvato](VERIFICA_1.3_MCP.md)

## Chiusura della milestone 1.2 nel perimetro assistito

Il 30 novembre 2026 il responsabile del progetto ha approvato la chiusura della **1.2 Deep MIDI & Audio Integration** nel perimetro assistito verificato su Cubase Artist 16.0.5 con il bridge installato 0.8.0. Il commit di collaudo è `2c0d5f9` sul branch `codex/milestone-1.2`. La release distribuita di riferimento è la 1.0.0, tag `v1.0.0`, commit `b382634`.

L'approvazione comprende identificazione della copia, selezione ed editing delle parti, salvataggio e riapertura in Artist. Dopo una nuova associazione, la cattura passiva ha confermato 40/40 note, compreso il primo Do2 del basso a velocity 96. Sono stati riletti i bordi 17–23, il routing, i preset «House Piano Chords» e «Basic Saw Bass» e il WAV del Pool. Il confronto temporale automatico è qualificato in 4/4 a tempo fisso. Le prove con cambi di tempo e metrica hanno richiesto la lettura delle mappe in Artist. Identità persistente, salvataggio via MCP, caricamento generico dei preset e portabilità delle librerie VST restano da qualificare. La 1.3 prende la frase riaperta come riferimento per il modello e l'analisi musicale offline. [Verbale approvato](VERIFICA_1.2_CHIUSURA.md) · [Piano 1.3](PIANO_1.3.md)

## Chiusura della milestone 1.1 nel perimetro assistito

Il 30 novembre 2026 il responsabile del progetto ha approvato la chiusura della **1.1 Advanced Cubase Integration** nel perimetro verificato su Cubase Artist 16.0.5. Il commit di collaudo è `53c1206` sul branch `codex/piano-milestone-1.1`. L'approvazione riguarda la milestone di sviluppo. La versione distribuita di riferimento resta la 1.0.0 al tag `v1.0.0`.

Il musicista conferma la copia fisica, identifica la parte nella finestra Progetto e salva da Artist. Il server riconosce l'attivazione, dichiara la copertura dell'inventario e blocca la ripresa su un progetto ambiguo. Le prove su copie omonime, parti coincidenti e backup con due WAV motivano questi limiti. Alla riapertura serve una nuova associazione. L'identità persistente, l'accesso diretto alle note di una parte e il salvataggio via MCP passano alla 1.2 come capacità da qualificare. [Verbale approvato](VERIFICA_1.1_CHIUSURA.md) · [Piano 1.2](PIANO_1.2.md)

## Coordinamento della DAW nella 1.0

Un mutex nominato nella sessione Windows protegge per tutta la chiamata i comandi di modifica, le acquisizioni che cambiano temporaneamente selezione, le prese MIDI e i passaggi di mastering. Due istanze 1.0, anche con archivi diversi, ottengono così un esito esplicito se tentano di pilotare contemporaneamente la DAW. Le consultazioni, lo stop, il lock dell’archivio e il controllo dei binding mantengono i rispettivi compiti. La mappatura 0.8.0 e il formato dei dati salvati restano compatibili.

Il bridge può rifiutare un nuovo frame con `failed/busy` mentre serve una lettura precedente. Il rifiuto precede l’accodamento. Il server può ripresentare lo stesso frame entro il timeout, verificandone il contesto quando fornito. Una scrittura priva di risposta continua a produrre `unknown`, così il chiamante può rileggere lo stato prima di agire. [Verbale ed evidenze](VERIFICA_1.0.md)

## Misure audio e Audio Probe nella 0.9

Il server 0.9 riusa il bridge 0.8.0. Le pagine VST di DirectAccess portano già al server i risultati del modulo Loudness. Il nome del parametro, il modulo, l’istanza e l’unità di display identificano la misura. Il valore plain di Integrated può essere relativo al riferimento del modulo. La lettura assoluta usa il display LUFS. Il valore normalizzato zero sugli indicatori di loudness e true peak coincide con il fondo scala osservato al reset.

Su Artist 16.0.5 è possibile rileggere dati trattenuti anche mentre MixConsole segnala audio. Per salvare una misura il server avvia un passaggio temporizzato, richiede reset automatico e mantenimento allo stop, verifica che i risultati cambino durante la riproduzione, arresta il trasporto e rilegge l’istanza. Un segnale costante che produce valori identici per tutto il passaggio resta indeterminato. Il confronto conserva il cursore iniziale, la durata richiesta e la posizione di arresto effettiva. Il controllo via MIDI introduce una tolleranza temporale rispetto al campione audio.

**Decisione su Audio Probe VST3.** Rinviato per il mastering assistito. Il plugin Steinberg fornisce loudness integrato e true peak con una catena di misura verificabile. Una sonda dedicata acquisterebbe valore per misure indipendenti dall’editor, flussi numerici di spettro o correlazione e marcature temporali precise al campione. Prima di realizzarla occorrono un caso d’uso concreto e l’approvazione prevista dal progetto. Un prototipo dovrebbe lasciare inalterato l’audio, evitare allocazioni, lock e I/O nel callback audio, e quantificare perdita di dati, latenza e costo CPU di un trasporto locale a capacità limitata. [Collaudo della 0.9](VERIFICA_0.9.md)

| Decisione per la 0.1 | Motivazione e conseguenza |
| --- | --- |
| Un processo C# x64, pubblicato con Native AOT | Distribuzione del solo EXE. Lo sviluppo usa l'SDK 10 e il linker MSVC. Il publish e il test del binario sulla workstation sono prove distinte dal build. |
| Due revisioni MCP su STDIO | Il brief richiede il ciclo initialize della revisione 2025-11-25. La revisione corrente 2026-07-28 consente discovery e chiamate senza sessione. Usare una sola implementazione degli strumenti con validazione e risposta secondo la revisione. |
| Registro statico e cinque input schema chiusi | Tutte le operazioni della 0.1 sono di sola lettura e senza argomenti. Annunciare solo la capability tools. |
| JSON tramite System.Text.Json | Parsing in DOM e costruzione esplicita della risposta consentono un contratto wire verificabile e rimuovono la necessità di reflection sui tipi applicativi. |
| Enumeratore MIDI distinto dal binding WinMM | Enumerare su richiesta evita cache obsolete. Gli indici appartengono alla singola scansione e possono cambiare. La futura apertura delle porte avrà un contratto separato. |
| LibraryImport con strutture blittable | Le entry point Unicode e i campi di larghezza fissa rispettano l'ABI Win32. Il generatore Microsoft richiede AllowUnsafeBlocks per gli stub. |
| Limite di frame e lavoro nativo cancellabile ai confini delle chiamate | Un client può inviare input malformato o annullare una scansione. Scartare la riga e continuare dalla successiva. Le chiamate WinMM sincrone già in esecuzione si concludono nel driver. |
| Sorgente NuGet definita nel progetto | Il ripristino dei pack Microsoft di compilazione usa nuget.org senza ereditare feed privati o percorsi locali della workstation. |
| Usare i pack runtime e AOT 10.0.14 con SDK installato 10.0.302 | Il restore con il pack predefinito 10.0.10 ha segnalato NU1903. La patch corregge il problema mantenendo invariati SDK e runtime installati sulla workstation. Il build mantiene attivi audit NuGet e analizzatori AOT. |
| Distinguere CPUID e intrinsics del processo | Su questa CPU il test del binario AOT abilita meno intrinsics delle estensioni disponibili in hardware. Esporre entrambi i gruppi evita di interpretare i flag del compilatore come una misura fisica. |
| Collegamento Codex verificato in un ambiente temporaneo | La registrazione permanente è una scelta esplicita dell'utente. |
| xUnit nel progetto di unit test | `dotnet test` scopre i casi singolarmente. L'eseguibile di integrazione continua a esercitare il prodotto pubblicato tramite pipe e client Codex. |
| Licenza MIT e documentazione XML | Il file LICENSE è incorporato nel server per accompagnare la distribuzione in un solo EXE. I commenti XML generano un file consultabile a fianco dell'assembly di sviluppo. |

La correzione Microsoft riguarda il compilatore/runtime incluso nel prodotto. [Avviso di sicurezza](https://github.com/advisories/GHSA-p3jp-9v83-76w9)

## Integrazione 0.2

- Interrogare il bridge su richiesta. Ogni lettura apre due porte dedicate, invia una sfida casuale a 28 bit e accetta solo una risposta correlata. La richiesta successiva riapre le porte e misura nuovamente lo stato. Questo evita di presentare come attuale un esito conservato prima di una disconnessione.
- Usare SysEx con identificatore non commerciale 0x7D per questo protocollo locale. Le dichiarazioni installate in Cubase 16.0.5 espongono mOnSysex e sendMidi. Il payload rimane entro un buffer WinMM e la versione 0.2 richiede un solo scambio per leggere identità e capacità.
- Usare MIDIHDR in memoria nativa stabile con il packing del Windows SDK. Il driver possiede il buffer fino al completamento. Attendere a intervalli cancellabili durante la breve sonda e liberare il buffer dopo unprepare. Questa è la motivazione per i puntatori confinati al backend WinMM.
- Installare il driver ES5 dalla risorsa incorporata soltanto attraverso un comando esplicito. Il bridge interroga la mapping page in un callback valido e distingue superficie API esposta e lettura DirectAccess effettivamente riuscita.

## Trasporto e progetto 0.3

- Conservare l’handshake 0.2. Due nuovi opcode SysEx trasportano richieste e risposte JSON ASCII con identificatore correlato. Lo stesso lock serializza diagnostica e comandi sulle porte di controllo. Una mutazione scaduta ha esito sconosciuto e non viene ritrasmessa.
- Leggere trasporto e posizione dai callback dell’host. Per le scritture, confrontare l’osservazione della DAW in un callback successivo con il valore richiesto. Associare ogni mutazione al contesto di attivazione della pagina e proteggere l’avvio della registrazione con conferma esplicita.
- Enumerare i canali per banco, conservando gli identificatori restituiti da Cubase anche in presenza di nomi duplicati. Verificare la selezione con l’identità del canale selezionato e la creazione con il confronto degli identificatori prima e dopo il comando nativo.

## MixConsole 0.4

- Usare i binding MIDI Remote del canale selezionato per fader, pan, interruttori, EQ, moduli strip e mandate. Esporre i nomi, i valori normalizzati e le unità ricevuti dai callback host. Usare il banco parametri del modulo strip per ottenere i controlli del processore effettivamente caricato.
- Indirizzare ogni richiesta al canale osservato tramite ID e contesto. Per le scritture verificare anche l’identità del parametro letto e confrontare il valore con un callback successivo della DAW. Conservare la scala normalizzata della DAW per evitare conversioni arbitrarie di dB, Hz e Q.
- Leggere i meter dai callback di Cubase e riportare data del campione e unità disponibili. Un valore assente e un campione di silenzio devono restare distinguibili. [API MIDI Remote](https://steinbergmedia.github.io/midiremote_api_doc/)

## Plugin VST 0.5

- Rilevare gli slot del canale selezionato e identificare le istanze caricate tramite MIDI Remote. Usare DirectAccess per enumerare dinamicamente i parametri e rileggere valori, unità e testo formattato da Cubase. Suddividere le letture in pagine compatibili con la dimensione dei frame SysEx.
- Per ogni modifica risolvere nuovamente canale, slot, istanza e parametro. Dopo l’invio, leggere la stessa istanza in un ciclo successivo della DAW e riportare il valore effettivo anche in caso di mancata corrispondenza. [DirectAccess Steinberg](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/)

## Composizione MIDI 0.6

Il sequencer C# genera uno spartito in memoria a 480 tick per quarto e pianifica le note di tutte le tracce sullo stesso orologio monotono. Ogni canale musicale dispone di un ingresso virtuale dedicato per consentire la registrazione simultanea su tracce distinte in Cubase. La composizione descrive scala, gradi della progressione e sedicesimi attivi di ciascuna voce.

Per la rilettura si riproducono le parti da Cubase su un’altra porta MIDI. Durante la riproduzione il server apre esclusivamente l’ingresso musicale di ritorno e osserva Note On, Note Off, velocity e timestamp. Gli esiti della trasmissione e del confronto con le note riprodotte sono distinti. [Timestamp WinMM](https://learn.microsoft.com/en-us/windows/win32/multimedia/mim-data)

## Automazione, sezioni ed editing 0.7

Il bridge usa i binding Read, Write e touch della traccia selezionata per scrivere una curva durante il playback. L’autorizzazione è specifica per il parametro e per la finestra di scrittura. Il riscontro di una curva memorizzata si ottiene riproducendo la zona con Write spento e Read attivo.

Le sezioni usano i marker di ciclo di Cubase. Per gli eventi selezionati il bridge usa comandi nativi e controlla i bordi tramite i locatori. L’inserimento di un marker richiede una successiva prova di richiamo. Il Recording Assistant ricontrolla le tracce armate nell’idle che avvia Record. [Binding dei comandi Steinberg](https://steinbergmedia.github.io/midiremote_api_doc/examples/commandbindings/)

## Snapshot e workflow 0.8

Un’acquisizione salva la posizione del controllo e il binding osservato insieme a valore e display. Il confronto A/B può distinguere un valore cambiato, un controllo aggiunto o rimosso e un’istanza diversa nella medesima posizione. Un ripristino usa lo stesso esecutore di un workflow. Il piano conserva il valore precedente di ciascun passo e verifica nuovamente il controllo al momento della scrittura.

Il giornale viene scritto prima dell’invio, dopo la rilettura indipendente e durante il rollback. Ogni aggiornamento scarica un file temporaneo su disco e lo sostituisce nella directory del record. Un lock di file serializza le operazioni composte tra i processi MCP che usano l’archivio. Il confronto nel bridge protegge anche dalle modifiche di Cubase e di altri controller fra lettura e scrittura.

Il confronto numerico usa la tolleranza normalizzata del bridge, inferiore a 0,0001. Per i percorsi MIDI si confronta il testo effettivo. Gli errori ambigui conservano l’intenzione di scrittura. Una ripresa confronta il valore corrente con l’originale e con quello richiesto prima di decidere se il passo sia già stato applicato. Il rollback salta i passi mai inviati e segnala un conflitto quando trova un terzo valore su un passo da compensare.
