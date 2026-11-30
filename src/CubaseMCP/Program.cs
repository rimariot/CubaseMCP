// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-30
// Avvia il server MCP su STDIO e gestisce la chiusura della sessione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using CubaseMCP.Protocol;
using CubaseMCP.Transport;
using System.Text;
using System.Text.Json;

namespace CubaseMCP;

/// <summary>Collega i flussi standard del processo alla sessione MCP.</summary>
internal static class Program
{
   /// <summary>Serve richieste MCP o esegue un comando locale sul bridge o sul documento musicale.</summary>
   /// <param name="args">Nessun argomento per MCP, altrimenti il comando locale con i suoi argomenti.</param>
   /// <returns>Zero per successo, uno per errore, due per una sonda senza connessione verificata.</returns>
   internal static int Main(string[] args)
   {
      try
      {
         if (args is ["--validate-document", var path])
         {
            try
            {
               using var file = File.OpenRead(path);
               var document = MusicalDocument.Read(file);
               Console.Error.WriteLine($"{document.DocumentId} revision {document.Revision}: {document.Parts.Length} parts, {document.Notes.Length} notes.");
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         var midi = new WinMmDeviceCatalog();
         var bridge = new BridgeProbe(new WinMmBridgeTransport(midi));
         if (args is ["--install-bridge"])
         {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(documents)) throw new IOException("Documents folder unavailable.");
            Console.WriteLine(BridgeInstaller.Install(Path.Combine(documents, "Steinberg", "Cubase", "MIDI Remote", "Driver Scripts")));
            return 0;
         }
         if (args is ["--probe"])
         {
            var status = bridge.Read(CancellationToken.None);
            Console.WriteLine(status.ToJsonString());
            return (bool)status["connectionVerified"]! ? 0 : 2;
         }
         if (args.Length != 0)
         {
            Console.Error.WriteLine("Usage: CubaseMCP [--probe | --install-bridge | --validate-document <file.json>]");
            return 1;
         }
         using var input = Console.OpenStandardInput();
         using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false))
         {
            NewLine = "\n",
            AutoFlush = true
         };
         var session = new McpSession(new ToolRegistry(midi, bridge), output);
         Console.Error.WriteLine($"CubaseMCP {ServerIdentity.Version} listening on stdio.");
         StdioReader.Read(input, session.Receive);
         session.Drain();
         return 0;
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Console.Error.WriteLine(ex.Message);
         return 1;
      }
   }
}
