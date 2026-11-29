// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Avvia il server MCP su STDIO e gestisce la chiusura della sessione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Midi;
using CubaseMCP.Protocol;
using CubaseMCP.Transport;
using System.Text;

namespace CubaseMCP;

/// <summary>Collega i flussi standard del processo alla sessione MCP.</summary>
internal static class Program
{
   /// <summary>Serve richieste MCP su STDIO o esegue un comando locale sul bridge.</summary>
   /// <param name="args">Nessun argomento per MCP, --probe per lo stato o --install-bridge per l’installazione.</param>
   /// <returns>Zero per successo, uno per errore, due per una sonda senza connessione verificata.</returns>
   internal static int Main(string[] args)
   {
      try
      {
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
            Console.Error.WriteLine("Usage: CubaseMCP [--probe | --install-bridge]");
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
