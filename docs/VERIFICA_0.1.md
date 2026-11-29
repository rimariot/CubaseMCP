# Verifica di CubaseMCP 0.1.0

Collaudo del 29 novembre 2026 sulla workstation Windows 11 21H2 x64, build 22000.2538. Sul progetto aggiornato sono passati tre unit test xUnit e 49 controlli di integrazione, incluse le chiamate di Codex all'EXE Native AOT. Le fasi A–F documentano lo sviluppo iniziale. L'ultima sezione riporta la verifica dopo l'adozione dei requisiti non funzionali.

## Fase A · Analisi

La directory iniziale era vuota. I risultati dell'ispezione dell'ambiente sono raccolti in [REQUIREMENTS.md](REQUIREMENTS.md) e [CAPABILITIES.md](CAPABILITIES.md). Le prove comprendevano dotnet --info, git --version, vswhere, lettura del registro Windows, versione del binario Cubase e consultazione delle dichiarazioni MIDI Remote distribuite con il prodotto. Il registro identifica anche la scheda madre ASUSTeK WS X299 PRO_SE.

Sono state consultate le specifiche ufficiali MCP correnti e con handshake, la documentazione Microsoft Native AOT e WinMM, le guide Steinberg MIDI Remote e DirectAccess e il confronto delle edizioni. La revisione corrente del protocollo richiede una negoziazione diversa da quella del brief. Sono state selezionate entrambe le revisioni. La verifica della toolchain completa è stata demandata alla pubblicazione effettiva in fase E. Le dichiarazioni presenti su disco non certificano l'edizione attiva né le operazioni eseguibili su una traccia.

## Fase B · Documentazione

Creati AGENTS.md, README.md e i documenti ARCHITECTURE, REQUIREMENTS, ROADMAP, CAPABILITIES, MCP_PROTOCOL e DECISIONS nella cartella docs. Questo registro raccoglie i riscontri emersi durante lo sviluppo. La matrice è stata aggiornata con gli esiti di Codex e WinMM. Nessun file preesistente dell'utente è stato sovrascritto. La roadmap identifica per ogni versione una prova da effettuare prima di promuovere la capacità a collaudata.

## Fase C · Core

Creati CubaseMCP.slnx, global.json, Directory.Build.props, NuGet.Config, .gitignore e il progetto src/CubaseMCP. Program.cs collega i flussi standard, Transport/StdioReader.cs implementa il framing e Protocol/McpSession.cs gestisce envelope, ID, ciclo di vita, concorrenza e cancellazione. Protocol/ServerIdentity.cs contiene revisioni e identità. Il registro e la diagnostica utilizzano un DOM JSON esplicito. Il repository Git è stato inizializzato localmente sul ramo main.

Il ripristino iniziale è stato bloccato dalla rete della sandbox. Il ripristino consentito ha segnalato NU1903 sul pack ILCompiler 10.0.10. Si è mantenuto l'SDK 10.0.302 e sono stati selezionati i pack Microsoft 10.0.14 nella workspace. L'analisi AOT ha rilevato un overload generico di JsonArray.Add inadatto al trimming, anche nell'espressione di collezione per le versioni. Le chiamate sono state corrette senza sopprimere avvisi. Il build Release finale dell'intera soluzione è terminato con **zero avvisi e zero errori**.

## Fase D · Strumenti

Creati Protocol/ToolRegistry.cs, Midi/WinMmDeviceCatalog.cs e Native/WinMm.cs. L'interfaccia del catalogo MIDI consente di verificare gli errori parziali e la cancellazione indipendentemente dallo stato fisico delle porte. Si è aggiornato system_info dopo aver misurato la differenza tra CPUID e gli intrinsics abilitati nella pubblicazione.

| Strumento | Esito osservato |
| --- | --- |
| server_info | CubaseMCP 0.1.0, X64, Release, NativeAOT, .NET 10.0.14. Revisione dipendente dal percorso MCP |
| system_info | Windows build 22000, 24 processori logici, timer a 10 MHz. SSE4.2, AVX2 e AVX-512F visibili da CPUID. Intrinsics SSE4.2 utilizzabili nel binario pubblicato |
| diagnostics | Motore MCP attivo, STDIO, WinMM disponibile, bridge non implementato |
| midi_list_devices | 4 ingressi e 5 uscite, nessun errore WinMM. Presenti Steinberg UR22 e porte Automap. Conteggio confrontato con WinMM dal runner |
| cubase_status | Connessione indisponibile, verifica falsa, progetto attivo sconosciuto |

## Fase E · Build, publish e test

Creati tests/CubaseMCP.Tests/CubaseMCP.Tests.csproj, Program.cs, JsonProcess.cs, SessionTests.cs e CodexIntegration.cs. È un runner console con esito di processo. I test controllati usano un catalogo bloccabile e una scansione parziale esclusivamente nel progetto di test. Il collaudo dell'inventario reale avvia l'eseguibile separatamente.

| Prova eseguita | Risultato |
| --- | --- |
| dotnet build -c Release | Superata per entrambi i progetti |
| dotnet publish src/CubaseMCP -c Release -r win-x64 | Generazione del codice nativo e link completati |
| Suite sul server managed Release | 46 controlli superati |
| Suite finale con EXE Native AOT e client Codex | 53 controlli superati, inclusi i controlli del client descritti in fase F |
| Test da directory di distribuzione con il solo EXE | Avvio, comunicazione UTF-8 su pipe e uscita su EOF verificati |
| dumpbin /dependents sul binario consegnato | Dipendenze PE dirette dalle DLL Windows e Universal CRT. WinMM viene caricata al momento della chiamata |

I test comprendono handshake e fallback, discovery e chiamata moderna diretta, ping, correlazione ID, chiamate inviate in parallelo, schemi, cinque invocazioni, errori, JSON e UTF-8 malformati, frame oltre limite, notifiche, cancellazione effettiva di una scansione controllata, scansione parziale, separazione STDOUT/STDERR e recupero dopo errore. L'esecuzione su Windows 11 21H2 conferma la compatibilità per questa workstation. Altri driver e altre workstation richiedono il proprio collaudo.

Il primo binario collaudato misurava 1 767 424 byte. L'identificativo della pubblicazione aggiornata è riportato sotto.

## Fase F · Codex

Verificato l'help della CLI 0.171.0-alpha.13.2 e il suo schema app-server. La prova ha registrato l'EXE con `codex mcp add cubase-local -- <percorso>` in un profilo temporaneo. In una sessione effimera il client ha completato discovery e invocazioni con mcpServerStatus/list e mcpServer/tool/call. La revisione negoziata dal client installato è stata **2025-11-25**. La revisione 2026-07-28 è stata verificata dal runner STDIO. README.md contiene il comando per la registrazione persistente, che resta a scelta dell'utente.

La sandbox ha impedito inizialmente l'avvio di processi figli di MSBuild e dell'app-server. Il collaudo finale usa la toolchain e il client locali con l'esecuzione autorizzata. Il test elimina il profilo temporaneo al termine. La versione 0.1 soddisfa i criteri previsti. La prossima prova in roadmap riguarda l'handshake tra bridge MIDI Remote e Cubase Artist.

## Verifica dei requisiti non funzionali

Le intestazioni richieste sono presenti negli 11 sorgenti C#. Il controllo dell'indentazione ha verificato multipli di tre spazi e assenza di tab iniziali nei sorgenti e nei sette file di progetto e configurazione. La build Release dei tre progetti ha prodotto zero avvisi e zero errori. I file di documentazione XML generati includono tutti i 21 tipi dichiarati nei sorgenti del server e dei test.

`dotnet test` ha scoperto e superato tre unit test xUnit per cancellazione, risultati parziali e diagnostica. Il runner di integrazione ha superato 49 controlli sul publish Native AOT, compresa l'invocazione dei cinque strumenti tramite Codex. Il grafo dei pacchetti del server contiene esclusivamente i pack Microsoft di compilazione.

**Binario consegnato** `artifacts/0.1.0/win-x64/CubaseMCP.exe`, 1 768 448 byte. Il suo hash coincide con quello del publish collaudato. È stata verificata la presenza del testo integrale di LICENSE nel binario. SHA-256 `1D5C705BC8913BEC6EF6D088B22789720A5365EF3BC3D15BB67DBA7A19A0E627`.
