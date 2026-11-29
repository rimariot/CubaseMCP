# Requisiti e ambiente

## Criteri di accettazione

Per la versione 1.0 la consegna comprende il pacchetto Windows x64, la licenza MIT, la guida e le impronte SHA-256. La verifica usa il binario estratto, il client Codex e una copia del progetto Artist con materiale audio/MIDI. Include interruzioni, lettura indipendente, ripristino e misure end-to-end. [Perimetro, risultati e limiti della workstation](VERIFICA_1.0.md)

| Area | Evidenza richiesta per la 0.1 |
| --- | --- |
| Distribuzione | Build Release e publish Native AOT Windows x64 con .NET 10. Esecuzione del solo CubaseMCP.exe sulla workstation. |
| Protocollo | Messaggi UTF-8 delimitati da LF, correlazione degli ID, gestione degli errori e delle notifiche, chiusura su EOF. Risposte MCP soltanto su STDOUT. |
| Strumenti | Lista esatta di cinque tool, input validati, chiamate riuscite. Stato del bridge esplicitamente indisponibile. |
| MIDI | Conteggio e nomi di ingressi e uscite tramite WinMM senza apertura delle porte. Errori di scansione distinguibili da un elenco vuoto. |
| Client | Collegamento con Codex e invocazione degli strumenti, con configurazione isolata durante il collaudo. |
| Qualità | Unit test xUnit eseguibili con `dotnet test` e collaudi di integrazione sul binario pubblicato. Il server usa esclusivamente dipendenze Microsoft e di sistema. |

Per la 0.2 il criterio di accettazione del bridge è una risposta SysEx correlata da Cubase Artist 16, osservabile tramite `cubase_status` sul binario Native AOT. Le capacità devono riflettere la selezione corrente. Chiudere e riaprire il progetto deve aggiornare lo stato nella stessa sessione MCP. [Riscontri della 0.2](CUBASE_INTEGRATION.md)

Per la 0.3 verificare su Cubase Artist il trasporto, il posizionamento del cursore e dei locatori, la navigazione del banco e la selezione e creazione di tracce tramite i dati restituiti dalla DAW. Per la registrazione acquisire il consenso esplicito e rileggere lo stato durante la prova e dopo Stop. Per la creazione tramite dialogo confrontare gli identificatori prima e dopo la conferma nativa. [Riscontri della 0.3](VERIFICA_0.3.md)

## Requisiti non funzionali

- Documentare i tipi e i loro contratti con i commenti XML standard di C# (`///`). Usare `<summary>`, `<param>`, `<returns>`, `<exception>` e `<inheritdoc/>` secondo il contratto del membro. Generare la documentazione XML durante la build. Usare l'inglese per i tipi `public` e l'italiano per quelli `internal`. La documentazione dei membri segue la lingua del tipo che li dichiara. I nomi nel codice restano in inglese.
- Indentare sorgenti e configurazioni con tre spazi per livello, come indicato nel file .editorconfig.
- Distribuire CubaseMCP con licenza MIT, copyright Riccardo Mariotti. Il testo integrale è in [LICENSE](../LICENSE).
- Aprire ogni file sorgente del progetto, inclusi i test, con i campi `Product: CubaseMCP`, `Author: Riccardo Mariotti`, `Created: YYYY-MM-DD` e `Last-Modified: YYYY-MM-DD`, una breve descrizione del contenuto e un richiamo alla licenza MIT. Conservare la data di creazione e aggiornare quella di modifica quando cambia il file.
- Usare xUnit per tutti gli unit test. I pacchetti di test appartengono al progetto di unit test. Il collaudo su STDIO, WinMM e Codex esercita separatamente l'eseguibile distribuito.

## Rilievo preliminare del 29 novembre 2026

Directory di lavoro vuota, priva di metadati Git. Git 2.55.0.windows.3 disponibile. Registro Windows e dotnet --info indicano Windows build 10.0.22000.2538, 21H2, x64. CPU Intel Core i9-7920X, 24 processori logici visibili. Il brief indica 12 core fisici e 32 GB RAM. SDK selezionato 10.0.302, MSBuild 18.6.11 e runtime x64 10.0.10. vswhere rileva Visual Studio 2022 e Visual Studio 18 con strumenti C++ x86/x64. Sono presenti più Windows SDK, incluso 10.0.26100.0. La CLI Codex riporta 0.171.0-alpha.13.2.

Windows 11 21H2 è fuori dalle versioni elencate per .NET 10. Il criterio locale è la prova del binario pubblicato su questa build. Per produrre l'EXE servono il linker C++, Windows SDK e i pack Microsoft per Native AOT. Per la distribuzione è sufficiente l'EXE e le API di sistema. [Sistemi Windows supportati](https://learn.microsoft.com/en-us/dotnet/core/install/windows) · [Prerequisiti Native AOT](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/)

Il file installato Cubase 16.exe riporta versione prodotto 16.0.5. Nel file ufficiale installato `midiremote_factory_scripts/.api/v1/midiremote_api_v1.d.ts` sono presenti makeCommandBinding, makeDirectAccess e getBaseObjectID. Il successivo collaudo della 0.2 ha confermato l’edizione Artist nell’interfaccia e verificato le capacità nel progetto aperto. [Esiti su Artist](CUBASE_INTEGRATION.md) · [Steinberg MIDI Remote](https://steinbergmedia.github.io/midiremote_api_doc/) · [Versioni API](https://steinbergmedia.github.io/midiremote_api_doc/versions/)

## Vincoli per le fasi successive

Il confronto ufficiale delle edizioni include Artist 16. La pagina specifica del manuale Artist 16 per MIDI Remote non è risultata accessibile durante questa consultazione. Per il disegno del bridge si usano il riferimento API Steinberg e le dichiarazioni locali, rinviando alla prova sulla licenza attiva tutte le operazioni della DAW. [Confronto edizioni Cubase 16](https://www.steinberg.net/cubase/compare-editions/)

Le operazioni musicali avvengono nel progetto aperto. Validare permessi dell'edizione, identità e capacità a runtime. Ogni attuatore richiede un riscontro appropriato. Una conferma MIDI indica ricezione o esecuzione secondo il contratto del bridge. La verifica del valore finale richiede un dato letto dalla DAW. La pubblicazione, le modifiche globali e le eccezioni allo stack seguono AGENTS.md.
