# Roadmap

| Versione | Risultato atteso | Prova per procedere |
| --- | --- | --- |
| 0.1 MCP Core | Un EXE, STDIO, cinque strumenti di consultazione e inventario WinMM | Build, publish, suite sul binario e client Codex |
| 0.2 Cubase Integration | Bridge ES5, handshake, discovery e nuova verifica a ogni lettura | Handshake verificato su Artist 16.0.5, nel progetto vuoto e con un canale audio selezionato. [Collaudo](CUBASE_INTEGRATION.md) |
| 0.3 Transport & Project | Trasporto, navigazione e tracce accessibili | Verificati su Artist 16.0.5 registrazione autorizzata e arresto, stato del trasporto, tempo, cursore, locatori, banco e creazione audio mono e MIDI. [Collaudo](VERIFICA_0.3.md) |
| 0.4 MixConsole | Canali, fader, pan, mute, solo, EQ, strip, send e meter | Verificati su Artist 16.0.5 con cinque moduli strip, mandata FX e riproduzione di un segnale audio. [Collaudo](VERIFICA_0.4.md) |
| 0.5 VST Intelligence | Plugin degli slot accessibili e relativi parametri | Collaudati insert, strip e strumento su Artist 16.0.5 con modifica e rilettura per istanza. [Collaudo](VERIFICA_0.5.md) |
| 0.6 MIDI & Composer | Sequencer C#, scale, progressioni e pattern per traccia | Due parti registrate in Artist 16.0.5, 40 note rilette con verifica di canale, altezza, velocity, attacco e durata. Rilascio su cancellazione coperto da xUnit. [Collaudo](VERIFICA_0.6.md) |
| 0.7 Automation & Arrangement | Automazione, arrangiamento, editing e Recording Assistant | Curve rilette con Write spento, marker di ciclo, salto della catena Arranger, duplicazione, spostamento, divisione e presa in ciclo su Artist 16.0.5. [Collaudo e capacità per comando](VERIFICA_0.7.md) |
| 0.8 Snapshot & Workflow | Snapshot selettivi, confronto A/B, ripristino e workflow persistenti | Dodici valori acquisiti su Artist 16.0.5. Ripristino selettivo e completo con rilettura, checkpoint e recupero dopo un conflitto tra due passi. [Collaudo](VERIFICA_0.8.md) |
| 0.9 Audio Intelligence | Mixing e mastering assistiti, valutazione di Audio Probe VST3 | Livelli MixConsole, piani reversibili e confronto A/B di loudness integrato e true peak misurati da SuperVision su Artist 16.0.5. [Collaudo](VERIFICA_0.9.md) |
| 1.0 AI Production Assistant | Consolidamento e distribuzione Native AOT | Collaudo di produzione, stabilità e prestazioni sul binario estratto. [Guida](GUIDA_1.0.md) e [verbale](VERIFICA_1.0.md) |
| 1.1 Advanced Cubase Integration | Discovery, associazione, inventario, timeline e recupero | Chiusa il 30 novembre 2026 nel perimetro assistito verificato su Artist. [Decisione](DECISIONS.md#chiusura-della-milestone-11-nel-perimetro-assistito) |
| 1.2 Deep MIDI & Audio Integration | Realizzare, correggere e riaprire una frase multitraccia su una copia | Chiusa il 30 novembre 2026 nel perimetro assistito verificato su Artist. Confermate 40/40 note dopo la riapertura. [Decisione](DECISIONS.md#chiusura-della-milestone-12-nel-perimetro-assistito) |
| 1.3 Musical Theory Engine | Rappresentare una frase e spiegare tonalità, accordi e movimento delle voci | Chiusa il 1° dicembre 2026 nel perimetro collaudato. Analisi offline via MCP e client Codex, 40/40 note confermate su Artist 16.0.5. [Decisione](DECISIONS.md#chiusura-della-milestone-13-nel-perimetro-collaudato) · [Collaudo](VERIFICA_1.3_MCP.md) |
