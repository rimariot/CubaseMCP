# CubaseMCP 2.0.0 — Visione strategica

**AI Music Intelligence & Production Engine**

*Understand. Compose. Arrange. Produce.*

| Voce | Riferimento |
| --- | --- |
| Progetto | CubaseMCP |
| Stato | Documento strategico di indirizzo; non specifica di implementazione definitiva |
| Data | 2026-11-30 |
| Baseline stabile | [v1.0.0](https://github.com/rimariot/CubaseMCP/tree/v1.0.0), commit `b3826345f8ad867cc230dec014a4d0f1f7c103a4` |
| Ambiente di riferimento | Cubase Artist 16.0.5, Windows x64, Codex, C# 14 / .NET 10 LTS, Native AOT |
| Destinazione | Requisiti, decisioni architetturali, roadmap e prompt di avvio dello sviluppo con Codex |

## 1. Visione e obiettivi

CubaseMCP 2.0.0 deve evolvere da assistente di controllo della DAW a piattaforma di intelligenza musicale e produzione assistita, capace di trasformare un'intenzione artistica in una composizione strutturata e, quando le capacità dell'host lo consentono, in un progetto Cubase riproducibile, verificabile e modificabile.

L'obiettivo non è aggiungere indiscriminatamente comandi MCP, né costruire un generatore casuale di accordi e pattern. È integrare tre competenze:

1. **Advanced Cubase Integration:** conoscere lo stato reale del progetto e intervenire in modo affidabile su tracce, parti, note, strumenti, routing, automazioni, timeline e mix.
2. **Musical Intelligence:** rappresentare, comprendere, analizzare, comporre e trasformare la musica attraverso conoscenze teoriche e algoritmi musicali.
3. **AI Production Engine:** interpretare gli obiettivi creativi, sviluppare alternative, pianificare, eseguire, osservare e rivedere processi produttivi completi.

Il musicista deve poter scegliere il grado di autonomia, mantenere il controllo artistico e intervenire anche direttamente in Cubase. Il progetto nativo rimane il risultato produttivo principale; il modello musicale interno ne conserva le intenzioni, le decisioni e la struttura logica.

La creazione musicale con AI costituisce un obiettivo strategico esplicito, non un'estensione accessoria da relegare a dopo la 2.0. La qualità artistica non può essere garantita dal rispetto di regole teoriche o da metriche numeriche: occorrono sviluppo tematico, coerenza di stile, espressività e ascolto critico.

## 2. Punto di partenza: il prodotto 1.0.0

Il riferimento è la release stabile v1.0.0. Non si presume che tutte le operazioni descritte nella visione siano già implementate.

Secondo il [verbale di produzione 1.0](VERIFICA_1.0.md), su Artist 16.0.5 sono stati collaudati 66 strumenti MCP, 79 test xUnit e 191 verifiche di integrazione, con pubblicazione Native AOT. Il collaudo musicale ha osservato 40 note attese e 40 note rilette, con verifica del timing, editing, automazione, snapshot, recupero di workflow e confronto A/B di mastering.

| Area | Fondamenta 1.0 | Limite rilevante per la 2.0 |
| --- | --- | --- |
| Integrazione | MIDI Remote ES5, DirectAccess, command binding, WinMM, handshake correlato | Identità persistente del progetto sconosciuta; accesso limitato dagli oggetti e comandi esposti da Artist |
| Progetto | Trasporto, locatori, banchi, creazione MIDI/audio mono | Inventario completo di timeline, parti e note, salvataggio, strumenti e preset da qualificare |
| Composizione | Quattro scale, gradi diatonici, ruoli e pattern a sedicesimi | Spartiti fino a otto battute, 4/4 a tempo fisso, fino a 16 voci e 2.048 note; non è un modello generale di composizione |
| MIDI | Presa multitraccia e confronto delle note riprodotte | La rilettura prova gli eventi riprodotti in una finestra, non l'accesso arbitrario ai dati di una parte |
| Arrangiamento | Marker di ciclo, editing selezionato, osservazione di una catena Arranger | Selezione e montaggio automatico delle parti non qualificati in generale; trigger numerato Arranger indisponibile nel collaudo Artist |
| Sound design | Inventario di slot e parametri, letture e scritture VST | Caricamento automatico e riconoscimento semantico dei preset e dei parametri da qualificare |
| Studio | Snapshot selettivi, workflow persistenti e compensazione dei passi | Non costituiscono un backup completo delle parti, dei media o dello stato di un progetto |
| Audio | Meter, gain staging, SuperVision Loudness, LUFS e true peak | Analisi spettrale continua, correlazione numerica e telemetria al campione non collaudate |

Fonti normative della baseline: [architettura](ARCHITECTURE.md), [matrice delle capacità](CAPABILITIES.md), [requisiti](REQUIREMENTS.md), [decisioni](DECISIONS.md), [manuale](MANUALE_1.0.md), [roadmap 1.0](ROADMAP.md) e [regole di sviluppo](../AGENTS.md).

Questi documenti restano validi per la versione a cui si riferiscono. Le capacità 2.x andranno aggiornate solo a seguito di evidenze effettive.

## 3. Principi non negoziabili

- **Integrazione prima dell'autonomia:** qualificare le operazioni fondamentali della DAW prima di affidarle a un workflow di produzione.
- **Musica prima del MIDI:** le note sono eventi di esecuzione, ma la composizione contiene anche intenzione armonica, fraseggio, forma, relazioni tematiche e identità delle parti.
- **Creatività verificabile, non creatività rigidamente regolata:** la teoria orienta e analizza le scelte, senza imporre a tutti gli stili le regole del contrappunto classico.
- **Modularità:** la teoria e la composizione simbolica devono poter essere testate a Cubase chiuso; l'host musicale non deve essere incorporato nel dominio teorico.
- **Separazione delle responsabilità:** Codex o un futuro sistema generativo propone; il motore musicale valuta e compila; il workflow esegue entro le autorizzazioni; Cubase realizza il progetto e il DSP.
- **Osservazione indipendente:** un comando inviato non equivale a un risultato verificato. L'assenza di evidenza resta esplicita.
- **Protezione del lavoro umano:** nessun contenuto esistente viene sostituito implicitamente. Le correzioni devono avere un perimetro, un piano, un riscontro e una strategia di recupero.
- **Compatibilità e disciplina:** preservare gli strumenti 1.0 e la release stabile; introdurre contratti nuovi versionati e documentare eventuali incompatibilità prima di adottarle.

Restano in vigore [AGENTS.md](../AGENTS.md) e i suoi vincoli: C# 14, .NET 10 LTS, Native AOT, librerie standard e toolchain Microsoft, processo MCP STDIO con log su STDERR, bridge ES5 quando necessario, documentazione italiana, convenzioni XML e indentazione, licenza MIT, xUnit. Non si autorizzano implicitamente nuovi servizi, dipendenze, installazioni, modifiche globali, plugin proprietari o pubblicazioni. Non si aggirano i limiti dell'edizione Artist.

## 4. Architettura obiettivo

Schema concettuale, non prescrizione di namespace o di classi prima dell'analisi dei sorgenti:

```text
Musicista / Produttore
        |
Codex / AI Creative Planner
        |
        +------------------------------+
        | Musical Intelligence Engine |
        | teoria, analisi, composizione|
        | arrangiamento, orchestrazione|
        +------------------------------+
        | Musical Document / Blueprint |
        +------------------------------+
        | Production Workflow Engine   |
        | piano, esecuzione, verifica  |
        | checkpoint, revisione        |
        +------------------------------+
        | Advanced Cubase Integration  |
        | capabilities, binding, MIDI  |
        | progetto, VST, audio         |
        +------------------------------+
        | CubaseMCP Core / Bridge      |
        +------------------------------+
                     |
                 Cubase Artist
                     |
             osservazioni e riscontri
```

Le osservazioni alimentano sia l'esecutore sia l'analisi musicale. Nessun sistema generativo deve scrivere direttamente nella DAW eludendo validazione, policy di autorizzazione o controllo del contesto.

### 4.1 Modalità d'uso

| Modalità | Ruolo del sistema | Ruolo dell'utente |
| --- | --- | --- |
| Assistant | Esegue operazioni tecniche, analizza e suggerisce | Compone, decide, autorizza |
| Co-Composer | Propone melodie, armonie, sviluppi e arrangiamenti; realizza revisioni selettive | Collabora, ascolta e sceglie |
| Autonomous Composer | Sviluppa un obiettivo creativo in un piano completo e ne esegue le fasi autorizzate | Definisce vincoli, approva il perimetro, interviene ai checkpoint |

Autonomia non significa assenza di supervisione. Anche in modalità autonoma le operazioni non disponibili, distruttive, massive o esterne al consenso ottenuto devono produrre una richiesta di intervento o un arresto sicuro.

## 5. Advanced Cubase Integration — Priorità iniziale

La 1.1 e la 1.2 devono essere dedicate soprattutto all'integrazione, con esperimenti piccoli e ripetibili su Artist. La prima attività non è scrivere un nuovo engine, ma rilevare le capacità reali e confrontarle con i requisiti.

### 5.1 Identità, stato e inventario

- Identificare host, edizione, versione, mapping, progetto, traccia, parte, slot e binding per quanto osservabile.
- Distinguere identità logica persistente da ID runtime e contesto di attivazione. Un nome di progetto o traccia non è da solo una prova di identità.
- Inventariare banchi, tipi di traccia, routing, risorse, marker, parti, locatori, tempo e metrica con indicazione di copertura, dati mancanti e provenienza.
- Dopo riapertura, cambio progetto, ricarica del bridge, selezione o modifica esterna, invalidare i riferimenti obsoleti e riconciliare il modello. Se il progetto non è identificabile in modo affidabile, bloccare la ripresa automatica delle scritture e richiedere nuova associazione esplicita.
- Qualificare salvataggio, copia e associazione tra progetto fisico e documenti logici. Finché il salvataggio via MCP non è verificato, prevedere salvataggio e conferma nella DAW.

### 5.2 Operazioni musicali e produttive

| Priorità | Capacità da qualificare | Evidenza minima |
| --- | --- | --- |
| P0 | Identità del progetto e inventario affidabile | Prova con due progetti, nomi duplicati, riapertura e mapping cambiato |
| P0 | Timeline, identificazione e selezione delle parti | Intervalli e destinazioni confrontati con la finestra Progetto |
| P0 | Creazione, inserimento, lettura e modifica delle note | Confronto indipendente con parte nota; verifica del contenuto e degli effetti collaterali |
| P0 | Protezione del progetto, salvataggio/copia, recupero | Progetto di prova, annullamento o ripristino dimostrato, nessuna scrittura fuori perimetro |
| P1 | Tracce strumento, strumenti virtuali, preset e routing | Presenza, istanza, assegnazioni e riproduzione effettiva del suono |
| P1 | Tempo track, metrica, marker, montaggio e sezioni | Rilettura delle posizioni e riproduzione della forma prevista |
| P1 | CC, pitch bend, espressione e automazioni estese | Confronto della sequenza o curva riprodotta, non solo dei comandi |
| P1 | Chord Track/Pads, Scale Assistant e funzioni native utili | Verifica specifica nell'edizione e nell'host attivi |
| P1 | Esportazione e gestione audio | Artefatto nativo o audio atteso, con percorso, intervallo e formato verificati |
| P2 | Campioni, articolazioni avanzate, editing audio e comping | Casi d'uso distinti con riscontro specifico |

P0 indica prerequisiti per l'automazione completa e P1 le capacità ad alto valore; non significa che le API espongano necessariamente tutti questi oggetti.

### 5.3 Strategia di fattibilità

Seguire nell'ordine le vie previste dalle regole del progetto: MIDI Remote, DirectAccess, command binding, registrazione MIDI e funzionalità native. Consultare documentazione ufficiale, dichiarazioni API installate e verificare ogni comando sul reale ambiente Artist. Usare [MIDI Remote](https://steinbergmedia.github.io/midiremote_api_doc/) e [DirectAccess](https://steinbergmedia.github.io/midiremote_api_doc/advanced-topics/direct-access/) come riferimenti, non come prova di disponibilità in una specifica edizione.

Solo in assenza di una via sufficiente, proporre una valutazione controllata della UI Automation. Dovrà verificare processo, finestra, focus, lingua, dialoghi, stato prima e dopo l'azione; non affidarsi a click a coordinate o attese fisse come unica evidenza. Nessuna injection, hook invasivo, accesso alla memoria della DAW, manipolazione CPR o aggiramento delle licenze.

Per il primo percorso produttivo usare, ove necessario, template Cubase preparati dall'utente con strumenti, preset e routing già disponibili. Il template è una risorsa da verificare a runtime, non una scusa per fingere che la creazione o il caricamento automatici siano implementati.

L'attuale esclusione dei file musicali intermedi, delle DAW/host paralleli e dei servizi esterni resta valida. Se una futura proposta di importazione MIDI o altra integrazione documentata dimostrasse un vantaggio decisivo, registrare il caso d'uso, le alternative e i costi e richiedere approvazione prima di cambiare il vincolo.

Per ogni capacità usare la distinzione documentata / implementata / collaudata / sperimentale / non supportata della [matrice](CAPABILITIES.md). Se una capacità essenziale non è raggiungibile, adottare un passaggio assistito dichiarato, ridurre il perimetro o fermare il rilascio del traguardo: non sostituire la verifica con un'affermazione del modello AI.

## 6. Musical Intelligence Engine

La conoscenza musicale deve diventare una capacità effettiva del prodotto. Implementare un dominio musicale tipizzato e testabile in C#, indipendente dalla DAW. Codex integra questa conoscenza con il ragionamento creativo, ma non ne è l'unico depositario.

| Dominio | Capacità obiettivo |
| --- | --- |
| Fondamenti | Altezze, spelling, enarmonia, intervalli, registri, trasposizione, temperamento di riferimento |
| Scale e tonalità | Maggiore, minore naturale/armonica/melodica, modi, pentatoniche, blues, scale simmetriche; centri tonali, modulazioni e relazioni |
| Armonia | Triadi, settime, estensioni, alterazioni, rivolti, accordi non diatonici, funzioni, cadenze, dominanti secondarie, prestiti modali e sostituzioni |
| Movimento delle parti | Note comuni, conduzione delle voci, estensione, incroci, distanza, risoluzioni, distribuzione degli accordi |
| Contrappunto | Indipendenza delle linee, movimento contrario/obliquo/parallelo, trattamento delle dissonanze secondo stile |
| Melodia | Motivo, contorno, frase, appoggiatura, note di passaggio, climax, tensione e risoluzione |
| Ritmo | Accenti, sincopi, terzine, raggruppamenti, metri irregolari, groove, microtiming e variazioni |
| Forma e sviluppo | Ripetizione, contrasto, ripresa, sequenza, inversione, aumentazione, diminuzione, trasformazione e relazione fra sezioni |
| Arrangiamento | Ruoli musicali, entrate e uscite, densità, distribuzione dei registri, transizioni, energia |
| Orchestrazione | Estensioni e tessiture, articolazioni, raddoppi, compatibilità dei timbri e separazione delle parti |
| Analisi | Ipotesi di tonalità e accordi, motivi, frasi, pattern, dissonanze, densità e struttura con evidenza e ambiguità |
| Espressività | Velocity, articolazioni, legato, dinamiche, pause, humanization controllata e parametri espressivi |

### 6.1 Regole, euristiche e ricerca

Separare fatti teorici, vincoli tecnici inderogabili e preferenze artistiche configurabili. Ad esempio, in La minore la progressione Am–F–C–G può essere realizzata con le triadi:

| Accordo | Voce bassa | Voce media | Voce alta |
| --- | --- | --- | --- |
| Am | La3 | Do4 | Mi4 |
| F/La | La3 | Do4 | Fa4 |
| C/Sol | Sol3 | Do4 | Mi4 |
| G | Sol3 | Si3 | Re4 |

Il motore può favorire note comuni e piccoli spostamenti, riconoscere rivolti e proporre alternative quando il basso indipendente, il registro o lo stile richiedono altre scelte. Questo esempio non prescrive un arrangiamento definitivo.

Prevedere ricerca di disposizioni armoniche, valutazione di candidati, trasformazioni motiviche e composizione vincolata; restituire soluzioni multiple con ragioni e compromessi. Rendere espliciti profilo di stile, pesi, vincoli, tolleranze e seed ove applicabile. Una ripetizione può essere musicalmente desiderabile; una dissonanza o una nota fuori scala può essere intenzionale. Non penalizzare indiscriminatamente tali fenomeni.

### 6.2 Modello musicale interno

Introdurre un **Musical Document Model** versionato, serializzabile, validabile e indipendente da Cubase. Non limitarsi a memorizzare una lista MIDI. Il modello deve descrivere:

- Identità e revisione del brano, brief artistico, riferimenti, vincoli e preferenze.
- Mappe di tempo, metrica e tonalità; unità temporali musicali con conversione esplicita verso tick e tempo reale. Definire risoluzione, convenzioni di posizione, intervalli semiaperti, arrotondamenti e gestione dei cambi di tempo.
- Sezioni, frasi, motivi, varianti, collegamenti tematici, progressioni armoniche e funzioni.
- Tracce logiche, voci, ruoli strumentali, registri, parti riutilizzabili e istanze sulla timeline.
- Eventi nota con altezza e spelling ove necessario, inizio, durata, velocity, articolazione, canale e controlli espressivi; predisposizione a CC, pitch bend e automazioni.
- Intenzioni sonore, dinamiche e di mix separate dalle risorse fisiche che le realizzano.
- Vincoli di revisione (sezioni o tracce bloccate), origine dei contenuti, parametri del generatore e motivazioni delle decisioni.

Evitare di duplicare dati in conflitto: definire quale rappresentazione è autorevole e come le istanze si riferiscono alle definizioni. Tenere separata una mappa di materializzazione verso progetto, tracce, parti e binding Cubase, con contesto, evidenza e stato di riconciliazione.

Il modello logico non è automaticamente una copia completa del progetto CPR. Le modifiche manuali nella DAW devono essere rilevate nella misura tecnicamente possibile; il sistema segnala ciò che non riesce a osservare.

### 6.3 Criteri di qualità musicale

Costruire un corpus di esempi originali o lecitamente utilizzabili, con casi di teoria a risultato noto, esercizi di composizione, arrangiamenti e casi limite. Verificare trasposizioni, rivolti, armonie non diatoniche, durata, cambi metrici, intervalli e relazioni motiviche; testare riproducibilità degli algoritmi deterministici e proprietà invarianti.

Valutare le composizioni con rubriche distinte: correttezza strutturale, coerenza armonica, leggibilità delle voci, riconoscibilità del tema, varietà, espressività, sviluppo della forma, appropriatezza stilistica, suonabilità e risultato sonoro. Le prime proprietà possono avere verifiche automatiche; le altre richiedono valutazione contestuale, anche umana. Nessun punteggio isolato è una misura universale della qualità artistica.

## 7. AI Creative Composer — Creazione musicale sofisticata

Il sistema deve supportare composizione originale da un brief e co-composizione a partire da materiale fornito dal musicista (tema, melodia, progressione, ritmo o sezioni già presenti). Deve poter sviluppare una forma lunga con identità riconoscibile e revisioni localizzate, non soltanto ripetere una griglia di otto battute.

### 7.1 Approccio ibrido

1. **Interpretazione creativa:** Codex trasforma il brief in una proposta musicale esplicita: forma, tema, atmosfera, tensione, registro, organico, scelte ritmiche e armoniche.
2. **Generazione simbolica:** algoritmi musicali e/o un modello generativo propongono note, frasi, accordi, contrappunti, variazioni e forme. La rappresentazione deve ammettere eventi arbitrari, non soltanto ruoli e pattern prefissati.
3. **Analisi e selezione:** il motore teorico verifica vincoli, interpreta le relazioni musicali e produce alternative ragionate; evita ottimizzazioni che sacrifichino espressività o identità del tema.
4. **Realizzazione:** il workflow compila e materializza le parti, usa strumenti e timbri effettivamente disponibili e raccoglie riscontri da Cubase.
5. **Revisione:** l'utente ascolta, confronta varianti e chiede modifiche circoscritte; un nuovo piano dichiara le conseguenze prima di agire.

Esempi di capacità attese: trasformare un motivo in un controcanto; armonizzare una melodia con più soluzioni; sviluppare un assolo a partire dal tema principale; creare un ponte modulante che prepari il ritorno; riscrivere il ritmo di un ritornello preservandone melodia e basso; adattare un arrangiamento a organici diversi.

### 7.2 Apertura a modelli AI specializzati

Non legare i contratti musicali a un solo LLM. Prevedere un confine logico per futuri generatori simbolici e, a più lungo termine, modelli audio o multimediali. Le richieste e le risposte devono essere strutturate, validate e versionate; il motore deve poter confrontare proposte, registrare provenienza, configurazione e risultati.

Per la prima implementazione usare Codex come planner esterno e algoritmi locali nel perimetro attuale. Non incorporare automaticamente un modello neurale, un SDK o un servizio cloud nel server. La scelta di modelli, hardware, licenze, costi, privacy, latenza e modalità di distribuzione richiede valutazione e approvazione separata. Il progetto deve rimanere utilizzabile in modalità Assistant anche in assenza di un generatore specializzato.

La generazione audio non sostituisce la rappresentazione musicale modificabile; eventuale materiale audio importato dovrà essere distinto dalle parti simboliche native e gestito con autorizzazioni, provenienza e diritti appropriati.

## 8. Production Workflow Engine

Evolvere `StudioSession`, `StudioHost`, `AudioSession` e i meccanismi 1.0 di giornale, snapshot e recupero dopo averne analizzato i contratti reali. Non riscriverli senza una necessità verificata.

Un workflow produttivo organizza fasi e dipendenze, separando intenzione, piano eseguibile, risorse, autorizzazioni e risultati. Deve supportare piani completi, esecuzioni parziali, confronto di varianti e ripresa controllata.

### 8.1 Production Blueprint

Il Blueprint è il piano produttivo riferito a una revisione immutabile del Musical Document. Non è un secondo spartito indipendente. Deve comprendere identificativi, versione dello schema, obiettivi, fasi, dipendenze, capacità necessarie, risorse, autorizzazioni, condizioni di accettazione, limiti di tentativi e strategia di recupero.

Esempio puramente illustrativo, da formalizzare prima dell'implementazione:

```json
{
   "schemaVersion": 1,
   "name": "Neon Dreams",
   "musicalDocument": {
      "id": "neon-dreams",
      "revision": 1
   },
   "brief": {
      "style": "synthwave",
      "tempoBpm": 110,
      "key": "A minor",
      "meter": "4/4",
      "bars": 112
   },
   "stages": [
      { "id": "discover", "dependsOn": [] },
      { "id": "compose", "dependsOn": ["discover"] },
      { "id": "arrange", "dependsOn": ["compose"] },
      { "id": "resolveSounds", "dependsOn": ["arrange"] },
      { "id": "materialize", "dependsOn": ["resolveSounds"] },
      { "id": "mix", "dependsOn": ["materialize"] },
      { "id": "master", "dependsOn": ["mix"] },
      { "id": "verify", "dependsOn": ["master"] }
   ],
   "policy": {
      "dryRunFirst": true,
      "requireMutationAuthorization": true,
      "checkpointEachStage": true
   }
}
```

Il piano eseguibile conterrà target osservati, precondizioni, operazioni autorizzate, postcondizioni e riferimenti alla revisione approvata. Il brief di esempio non costituisce da solo autorizzazione alle scritture.

### 8.2 Esecuzione, osservazione e recupero

Ogni fase deve poter essere pianificata e validata senza mutazioni. Prima dell'esecuzione risolvere capacità e risorse; verificare nuovamente contesto e precondizioni in prossimità della scrittura.

```text
Brief -> Piano -> Validazione -> Anteprima -> Autorizzazione
                                       |
                                       v
Esecuzione -> Riscontro indipendente -> Checkpoint -> Fase seguente
                         |
                         +-> Correzione autorizzata / pausa / recupero
```

- Stati proposti: draft, validated, awaiting_authorization, running, paused, blocked, partial, completed, failed, cancelled; mantenere lo stato di verifica di ciascuna azione distinto da quello di esecuzione del piano.
- Conservare giornale persistente, azioni inviate, dati prima/dopo, stato, timestamp, revisione e riscontri; scrivere prima delle operazioni che modificano la DAW. Versionare il formato e testare aggiornamenti e recupero.
- Riutilizzare la riserva esclusiva per le mutazioni concorrenti, prevedendo Stop e cancellazione anche nei passaggi lunghi; evitare di tenere la DAW bloccata mentre il modello ragiona o l'utente ascolta. Al rilascio del lock riconciliare lo stato.
- Rendere i passi idempotenti quando possibile. Se una scrittura ha esito sconosciuto, verificare prima di ripeterla; evitare doppie parti o doppie registrazioni.
- Distinguere rollback dei parametri, compensazione delle azioni strutturali e ripristino dell'intero progetto da una copia. Non promettere transazioni atomiche sull'intera DAW.
- Per errori recuperabili usare tentativi limitati e criteri espliciti. Dopo un'interruzione, confrontare nuovamente progetto, contesto, risorse e revisione. Non riprendere su un progetto diverso.
- Autorizzazioni legate a piano, target, intervalli e revisione; modifiche sostanziali richiedono nuova autorizzazione. L'utente deve poter fermare o rifiutare una correzione.
- La sessione STDIO attuale termina su EOF: non presumere un worker in background dopo la chiusura di Codex. Persistenza e ripresa sono traguardi distinti da un servizio permanente, non previsto dai vincoli attuali.

### 8.3 Superficie MCP proposta

I nomi seguenti sono candidati, non contratti già definiti. Usare pochi strumenti ad alto livello e schemi espliciti; preservare quelli 1.0.

| Famiglia | Responsabilità |
| --- | --- |
| `music_analyze`, `music_validate` | Analizzare e validare documenti, armonia, melodia e struttura senza DAW |
| `music_compose`, `music_transform` | Generazione simbolica, variazioni e trasformazioni con vincoli |
| `production_plan`, `production_preview`, `production_validate` | Costruire e analizzare un piano tipizzato; mostrare risorse, effetti attesi e blocchi |
| `production_execute`, `production_status` | Eseguire fasi autorizzate e osservare avanzamento ed evidenze |
| `production_pause`, `production_resume`, `production_recover` | Sospendere, riprendere o compensare |
| `production_revise`, `production_verify`, `production_report` | Revisioni selettive, verifica e relazione finale |

`production_plan` riceve decisioni strutturate dal planner o usa algoritmi locali; non presume l'esistenza di un LLM interno. Evitare un singolo comando opaco che riceva testo libero e modifichi tutto il progetto. Ogni strumento dovrà avere schema, autorizzazioni, timeout/cancellazione, stati, errori ed evidenze documentati.

## 9. Sound Design, Mixing e Audio Intelligence

Separare la scelta sonora dalla sua realizzazione. Un ruolo "analog pad" è un'intenzione; non identifica automaticamente un preset o un parametro di uno strumento installato. Catalogare risorse realmente osservate, associazioni semantiche verificabili, profili di strumenti e fallback dichiarati. Non inventare plugin, preset, valori fisici o capacità mancanti.

Riutilizzare il mixing e il mastering 1.0 per gain staging, panorama, EQ, strip, mandate, VST e misurazione LUFS/true peak. Ampliare progressivamente:

- Misure di livello, clipping, dinamica, crest factor, spettro, equilibrio di frequenze, correlazione stereo e compatibilità mono, con unità e finestre esplicite.
- Analisi per canale, bus, sezione e programma completo; comparazione A/B con condizioni di misura equivalenti e confronto a livello compensato quando utile.
- Suggerimenti di intervento motivati, applicazione entro limiti approvati e verifica indipendente. Distinguere target tecnico da preferenza estetica e non imporre un loudness universale.
- Diagnosi di assenza di suono, routing errato, conflitto di registro e possibile mascheramento; distinguere diagnosi misurabile da ipotesi percettiva.

Prima di introdurre Audio Probe VST3 riesaminare la [decisione 0.9](DECISIONS.md#misure-audio-e-audio-probe-nella-09) e definire il caso d'uso non coperto da SuperVision. L'eventuale prototipo richiede approvazione, audio pass-through inalterato, nessun lock/allocazione/I/O nel callback audio e misure di CPU, latenza e perdita di campioni. Non è un prerequisito automatico per ogni workflow.

## 10. Casi d'uso guida

### 10.1 Produzione Synthwave

Brief: «Produci una base synthwave a 110 BPM in La minore, con sonorità anni '80, della durata di circa quattro minuti».

Proposta indicativa: titolo Neon Dreams, 112 battute in 4/4 a tempo fisso, durata musicale di circa 4 min 04 s, esclusa la coda audio. Progressione iniziale Am–F–C–G, da variare in relazione a melodia e forma. Organico suggerito: kick, snare, hi-hat, basso synth, arpeggio, pad, synth polifonico, lead, effetti.

| Sezione | Battute (fine esclusa) | Funzione |
| --- | --- | --- |
| Intro | 1–9 | Stabilire ambiente e motivo |
| Tema A | 9–25 | Groove e basso pulsante |
| Tema B | 25–41 | Presentare la melodia principale |
| Tema A2 | 41–57 | Ripresa variata |
| Tema B2 | 57–73 | Sviluppo melodico e maggiore densità |
| Breakdown | 73–81 | Riduzione e tensione |
| Finale | 81–105 | Culmine e ripresa tematica |
| Outro | 105–113 | Chiusura e decadimento |

Il sistema deve proporre un tema originale, svilupparlo, mantenere coerenza armonica e ritmica, distribuire i ruoli, evitare ripetizioni puramente meccaniche e definire le transizioni. Deve realizzare la forma su tracce separate, verificare note, destinazioni e intervalli, applicare le regolazioni autorizzate e produrre un rapporto tecnico.

Procedura di prova: iniziare da una frase 8–16 battute con risorse preconfigurate, poi estendere a 32 e infine a 112. Per la versione finale non confondere la durata pianificata con la durata effettivamente riprodotta o esportata.

Richiesta di revisione: «Rendi il tema B più epico, ma non cambiare il basso né il resto della forma». Il piano deve mostrare quali parti, note, timbri o automazioni cambiano. Verificare che gli elementi bloccati siano rimasti invariati, entro il perimetro osservabile.

### 10.2 Composizione progressive rock

Brief avanzato: «Componi un brano progressive rock di circa sette minuti, intro in 7/8 in Re dorico, sezione in 5/4, tema riconoscibile, assolo derivato dal tema e finale in maggiore».

Questo caso prova cambi di metrica, tonalità, sviluppo tematico, indipendenza delle parti, orchestrazione, transizioni e controllo temporale. Non è necessario adottare forme o armonie predefinite. La composizione simbolica potrà essere validata indipendentemente da Cubase; la realizzazione automatica delle metriche variabili richiederà specifica qualificazione dell'host. L'eventuale impossibilità va dichiarata, non aggirata.

### 10.3 Conservazione e collaborazione

Partire da un progetto esistente e da una melodia fornita dall'utente, analizzarne quanto osservabile, proporre tre armonizzazioni, scegliere una variante e svilupparne il ritornello. Preservare tracce estranee, melodia vincolata e modifiche manuali. Simulare una disconnessione o un conflitto a metà di una fase e dimostrare la ripresa sicura.

## 11. Roadmap incrementale 1.1–2.0

Le versioni sono traguardi proposti, non scadenze né promessa che ogni operazione sia esposta da Artist. La sequenza può essere adattata dopo gli esperimenti, mantenendo l'integrazione come prima priorità. Rispettare la compatibilità semantica delle release 1.x: riservare alla 2.0 i cambi incompatibili autorizzati o anticiparli soltanto tramite contratti paralleli.

| Versione proposta | Obiettivo | Gate di avanzamento |
| --- | --- | --- |
| 1.1 Advanced Cubase Integration | Discovery, identità, inventario del progetto, timeline, parti e protezione | Matrice aggiornata con fonti; test reali su Artist per identità e riscontri; nessuna ripresa su target ambiguo |
| 1.2 Deep MIDI & Audio Integration | Note ed editing, routing, strumenti, preset, tempo/metrica, automazioni e percorso di salvataggio | Frase multitraccia realizzata, verificata e rivedibile; percorso automatico o assistito dichiarato per ogni operazione |
| 1.3 Musical Theory Engine | Modello musicale versionato, scale, tonalità, accordi, analisi armonica, voice leading e contrappunto | Suite di teoria e proprietà invarianti, esecuzione offline, esempi musicali a risultato noto |
| 1.4 Advanced Composition Engine | Note arbitrarie, motivi, frasi, melodie, ritmi, espressione, generazione simbolica | Composizioni originali e varianti riproducibili ove deterministiche, analisi strutturale e materiale pronto alla realizzazione |
| 1.5 Arrangement & Orchestration | Forma lunga, tessiture, ruoli, densità, transizioni e revisione selettiva | Forma multisezionale di almeno 32 battute, tracce distinte, vincoli di revisione verificati |
| 1.6 Advanced Audio Intelligence | Misurazione avanzata, sound design e mixing assistito, confronto A/B | Fonti di misura qualificate; prove su segnale noto e ascolto; metriche mancanti dichiarate |
| 1.7 Production Workflow Engine | Blueprint, dipendenze, preflight, autorizzazioni, checkpoint e recupero | Esecuzione parziale e completa; conflitti, disconnessione, cancellazione e ripresa senza duplicazioni |
| 1.8 AI Creative Composer | Composizione da brief, co-composizione, sviluppo tematico e alternative | Esempi originali non banali, revisioni vincolate, rubriche di qualità tecnica e ascolto |
| 1.9 Integrated Production Preview | Collaudi end-to-end delle tre modalità | Esecuzione Synthwave completa o blocchi dichiarati; regressione 1.0; profilo di capacità reale e prova di sessione lunga |
| 2.0 AI Music Intelligence & Production Engine | Consegna integrata, documentazione e distribuzione stabile | Gate di rilascio sotto indicati, approvazione dei limiti e collaudo del pacchetto nativo |

La ricerca sulla teoria e sul modello musicale può procedere in parallelo alle prime verifiche della DAW, purché non ritardi il gate 1.1 e non costruisca dipendenze su capacità ipotetiche. Le prove più rischiose della 1.2 (identità, lettura note, creazione parti, strumenti e salvataggio) devono essere affrontate presto: sono possibili vincoli decisivi per la visione.

## 12. Criteri di accettazione e qualità della 2.0

Il rilascio non deve basarsi sul numero di tool implementati, ma sulle evidenze di un processo musicale realmente utilizzabile.

| Area | Criterio di accettazione proposto |
| --- | --- |
| Integrazione | Inventario e capacità qualificati su Artist; operazioni eseguite su target osservati; nessuna confusione fra stato inviato, confermato e verificato |
| Teoria | Suite di casi noti e casi limite per il modello, armonia, tonalità, voce, ritmo, forma e trasformazioni |
| Creatività | Composizioni originali articolate, temi riconoscibili, sviluppo e contrasto; confronto e ascolto critico di almeno due alternative |
| Produzione | Caso Synthwave a 110 BPM in La minore, 112 battute, tracce musicali distinte e forma verificabile, con interventi umani residui esplicitati |
| Revisione | Modifica selettiva di una sezione senza alterare gli elementi bloccati; evidenze di differenza prima/dopo |
| Sicurezza | Arresto, cancellazione, conflitto, esito sconosciuto, cambio progetto, duplicati e interruzione STDIO provati su copia di lavoro |
| Audio | Segnale riproducibile, assenza di clipping nelle condizioni di misura, loudness/true peak confrontati con target approvati, ascolto umano |
| Compatibilità | Regressioni 1.0, schema MCP, migrazioni dei dati e disponibilità del bridge verificati; incompatibilità deliberate documentate |
| Prestazioni | Misure di memoria, handle, latenza, dimensioni dei piani e tempi di esecuzione su opere lunghe e durante il playback; limiti stabiliti da prove |
| Consegna | Build Release, test xUnit, publish Native AOT, integrazione sul binario estratto e Codex, verbali reali su Artist, guida e manifesto delle impronte |

Il traguardo di composizione autonoma in Cubase richiede che il percorso critico sia automatizzato e verificato per il caso dichiarato; non basta che un operatore esegua manualmente la maggior parte del montaggio. Preparare un template e autorizzare il piano è compatibile con tale obiettivo; altri passaggi manuali sono fallback da esplicitare. Se un blocco di Artist impedisce il traguardo, dichiarare il limite, mantenere le modalità Assistant/Co-Composer funzionanti e decidere con il responsabile se ridefinire il gate 2.0. Nessuna dichiarazione di autonomia completa senza prova.

Per ogni versione produrre un verbale distinguendo test unitari, simulazioni, prove su binario pubblicato, riscontri effettivi della DAW e valutazioni musicali umane. Non inventare misure o risultati di collaudo non eseguiti.

## 13. Rischi e decisioni da qualificare

| Rischio | Strategia |
| --- | --- |
| API Artist insufficienti per note, parti, timeline o salvataggio | Esperimenti P0, fallback assistiti, decisione esplicita sul perimetro |
| Contesto o binding non persistenti | Riconciliazione, invalidazione dei riferimenti, verifica prima di scrivere |
| Ripetizione involontaria di operazioni non idempotenti | Giornale, read-back prima del retry, checkpoint, deduplicazione |
| Modello musicale incoerente con la DAW | Separare modello e materializzazione; evidenziare stato non osservabile; risolvere i conflitti |
| Output teoricamente valido ma musicalmente banale | Sviluppo motivico, profili di stile, alternative e valutazione umana |
| Crescita eccessiva del catalogo MCP | Contratti ad alto livello, riuso degli attuatori, moduli solo con comportamento verificabile |
| Dipendenze o modelli AI incompatibili con AOT e distribuzione | Confini modulari, soluzioni locali, valutazione separata prima di derogare |
| Perdita del lavoro del musicista | Copia di prova, perimetro autorizzato, preservazione di parti non coinvolte |
| Analisi audio troppo invasiva o non attendibile | SuperVision dove sufficiente; eventuale sonda qualificata; misurare e documentare |
| Confusione tra risultato artistico e conformità tecnica | Rubriche separate, osservazioni e limiti espliciti, confronto e ascolto |

Decisioni ancora aperte: strategia effettiva di identità del progetto; meccanismo più affidabile di accesso alle parti e alle note; supporto di tempo/metrica variabili; caricamento e gestione delle risorse sonore; salvataggio ed esportazione; portata della UI Automation; eventuale Audio Probe; rappresentazione definitiva di tempo, eventi e analisi; integrazione futura con generatori AI specializzati. Le scelte che cambiano i vincoli di AGENTS.md necessitano approvazione prima dell'implementazione.

## 14. Avvio dello sviluppo con Codex

Questo documento è la base per il futuro prompt operativo, non l'autorizzazione a sviluppare simultaneamente tutte le versioni.

### 14.1 Primo incarico: fase 1.1

1. Leggere AGENTS.md, README, i documenti 1.0 e il tag stabile. Rilevare lo stato effettivo del repository, dell'ambiente e di eventuali modifiche locali; non sovrascriverle.
2. Individuare i confini attuali fra protocollo, registro degli strumenti, trasporto WinMM, bridge, ComposerSession, StudioSession e AudioSession; riusare i comportamenti verificati.
3. Stabilire una baseline ripetibile: build, test xUnit, test di integrazione e publish Native AOT. Separare le prove che richiedono la workstation Artist; non affermare di averle eseguite quando l'host non è disponibile.
4. Analizzare le dichiarazioni MIDI Remote installate, documentazione Steinberg e comandi realmente esposti da Artist. Aggiornare una matrice di fattibilità per identità, inventario, parti, note, strumenti e salvataggio indicando via di accesso, fonte, esperimento e verifica indipendente.
5. Elaborare requisiti e architettura della 1.1, con esperimenti P0 isolati, test, rischi, dipendenze, criteri di stop e fallimenti attesi. Proporre la roadmap concreta delle versioni successive dopo i risultati.
6. Implementare una prima tranche di integrazione minima e verificabile soltanto entro il mandato ricevuto. Iniziare da discovery e associazione sicura del progetto, poi affrontare la timeline. Proteggere la baseline; usare una branch di sviluppo e commit piccoli secondo le regole del repository.
7. Documentare esiti e limiti reali, consegnare sorgenti e test della tranche, preparare il piano della tranche seguente. Non avanzare il numero di versione solo perché il codice compila.

### 14.2 Documenti di lavoro suggeriti

- Requisiti 2.0: obiettivi, requisiti funzionali/non funzionali, tracciabilità e criteri di accettazione.
- Roadmap 2.0: versioni intermedie, dipendenze, deliverable e gate.
- Architettura 2.0: responsabilità, confini, modello musicale e contratti del workflow, evoluti dai risultati.
- Matrice delle capacità e verbali di verifica: aggiornamenti incrementali con fonti, risultati e limiti.
- Decisioni architetturali: motivazioni, alternative, rischi e approvazioni delle eccezioni.

I nomi dei file e il livello di dettaglio verranno definiti nel mandato di avvio. Evitare di modificare retroattivamente i verbali della 1.0. Non occorre riscrivere il manuale prima di aver ottenuto le nuove capacità.

### 14.3 Contenuto del futuro prompt

Il prompt per Codex dovrà citare questa visione, fissare il traguardo immediato (1.1), richiamare AGENTS.md, indicare il perimetro autorizzato, gli esperimenti da eseguire, i test di regressione, il criterio di avanzamento, i documenti da aggiornare e le condizioni che richiedono confronto con il responsabile del progetto. Deve chiedere evidenze, non la sola generazione di codice.

## 15. Sintesi strategica

CubaseMCP 2.0 non deve essere semplicemente un controller con più comandi, né un generatore musicale che restituisce un file audio senza controllo compositivo. Deve unire conoscenza musicale computazionale, capacità generativa avanzata, orchestrazione affidabile e integrazione profonda con una DAW professionale.

La priorità immediata è rendere l'integrazione con Cubase più completa e verificabile. Su queste fondamenta si sviluppano il motore teorico, la composizione simbolica, l'arrangiamento e il workflow produttivo, preservando la libertà creativa del musicista e mantenendo aperta l'evoluzione verso modelli musicali AI più sofisticati.

**Il risultato desiderato è uno studio musicale programmabile attraverso il linguaggio naturale, capace di comprendere, comporre, arrangiare, produrre e rivedere musica con il musicista, e di realizzare autonomamente i compiti per cui dispone di capacità dimostrate.**
