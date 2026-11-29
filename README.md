# CubaseMCP 0.2

Server MCP locale per Codex su Windows x64. La versione 0.2 interroga il bridge MIDI Remote in Cubase Artist e restituisce l’identità dell’host, lo stato del collegamento e le capacità osservate nel progetto aperto. Il collaudo è stato eseguito con Cubase Artist 16.0.5.

## Avvio rapido con Codex

Dalla radice del progetto, in PowerShell, la pubblicazione produce il server nativo.

```powershell
dotnet build -c Release
dotnet publish src/CubaseMCP -c Release -r win-x64
$server = (Resolve-Path '.\src\CubaseMCP\bin\Release\net10.0\win-x64\publish\CubaseMCP.exe').Path
```

È possibile copiare il solo `CubaseMCP.exe` in una posizione stabile. Il runtime .NET e lo script del bridge sono incorporati nell’eseguibile. Il PDB generato dal linker serve per il debug. La cartella di consegna è `artifacts\0.2.0\win-x64`. [Pubblicazione Native AOT](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/)

Per registrare **in modo persistente** il server nel proprio profilo Codex, impostare `$server` sul percorso definitivo dell'EXE ed eseguire i seguenti comandi. Il primo scrive la configurazione del profilo. La forma con il doppio trattino è stata verificata con `codex mcp add --help` e con una registrazione temporanea sulla CLI installata.

```powershell
codex mcp add cubase-local -- "$server"
codex mcp get cubase-local
```

Aprire una nuova sessione Codex e chiedere «Usa midi_list_devices di cubase-local ed elenca gli ingressi e le uscite». Per rimuovere la registrazione usare `codex mcp remove cubase-local`. Il collaudo automatico usa un profilo temporaneo. [Configurazione MCP in Codex](https://developers.openai.com/codex/mcp/)

## Strumenti

Tutti accettano un oggetto vuoto o l'omissione di `arguments`.

| Nome | Informazioni restituite |
| --- | --- |
| `server_info` | Identità, versione, protocollo negoziato, architettura, modalità di compilazione e runtime incorporato o in uso |
| `system_info` | Windows, architetture, processori logici disponibili, frequenza del timer, capacità CPU da CPUID e intrinsics utilizzabili dal processo |
| `diagnostics` | Stato del protocollo, trasporto, verifica WinMM, conteggi leggibili ed eventuali errori, stato del bridge |
| `midi_list_devices` | Ingressi e uscite WinMM, con nomi Unicode, indici di scansione ed eventuali codici di errore per indice |
| `cubase_status` | Esito di un nuovo handshake, applicazione e versione, porte MIDI, capacità della mapping page e leggibilità del canale selezionato |

## Collegare Cubase Artist

1. Avviare loopMIDI e creare le due porte virtuali `CubaseMCP Control In` e `CubaseMCP Control Out`.
2. Eseguire `& $server --install-bridge` nel profilo Windows usato da Cubase.
3. Avviare Cubase Artist e aprire un progetto di prova. Nella zona MIDI Remote controllare che compaiano il controller **CubaseMCP – Bridge** e la pagina **Bridge**.
4. Eseguire `& $server --probe`, oppure invocare `cubase_status` da Codex. Una risposta con `connectionVerified: true` include le capacità rilevate durante quella richiesta. Selezionando una traccia audio si può verificare l’accesso al canale. [Installazione e collaudo](docs/CUBASE_INTEGRATION.md)

## Riprodurre il collaudo

Occorrono l'SDK .NET 10.0.302 o una patch della stessa feature band, MSVC x64 con il carico di lavoro C++ desktop e Windows SDK. Il ripristino della soluzione acquisisce i pack Microsoft e xUnit per gli unit test. La diagnostica e l’inventario funzionano anche a DAW chiusa. Il test con il client richiede Codex CLI.

```powershell
dotnet build -c Release
dotnet test -c Release --no-build
dotnet publish src/CubaseMCP -c Release -r win-x64
$server = (Resolve-Path '.\src\CubaseMCP\bin\Release\net10.0\win-x64\publish\CubaseMCP.exe').Path
dotnet run --project tests/CubaseMCP.Tests -c Release --no-build -- "$server" --expect-aot --require-bridge --codex
```

`dotnet test` individua gli unit test xUnit in `tests/CubaseMCP.UnitTests`. Coprono anche il formato SysEx, le risposte obsolete o incompatibili, la perdita e il ripristino della connessione e l’installazione del driver. La suite di integrazione accetta `--require-bridge` per richiedere una risposta da un progetto aperto in Cubase 16. Omettere il flag per verificare il comportamento del server anche offline.

Il runner in `tests/CubaseMCP.Tests` esegue i test di integrazione su pipe reali e confronta i conteggi con chiamate WinMM indipendenti. Con `--codex` registra il server in una directory temporanea e lo invoca tramite l'app-server in una sessione effimera. [Interfaccia app-server](https://developers.openai.com/codex/app-server/)

## Sorgenti e licenza

I sorgenti adottano tre spazi per livello e i commenti XML standard di C#. La build genera il file di documentazione accanto a ciascun assembly. I tipi pubblici sono documentati in inglese e quelli interni in italiano. [Requisiti non funzionali](docs/REQUIREMENTS.md#requisiti-non-funzionali)

CubaseMCP è distribuito con licenza MIT. Copyright © 2026 Riccardo Mariotti. [Testo della licenza](LICENSE)

## Documentazione

- [Architettura](docs/ARCHITECTURE.md) e [decisioni](docs/DECISIONS.md)
- [Requisiti e rilievo della workstation](docs/REQUIREMENTS.md)
- [Protocollo e messaggi di esempio](docs/MCP_PROTOCOL.md)
- [Protocollo MIDI](docs/MIDI_PROTOCOL.md) e [collaudo su Cubase Artist 16.0.5](docs/CUBASE_INTEGRATION.md)
- [Matrice delle capacità](docs/CAPABILITIES.md) e [roadmap](docs/ROADMAP.md)
- [Esiti delle fasi A–F](docs/VERIFICA_0.1.md)
- [Regole del progetto](AGENTS.md)
