// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Avvia il server MCP su STDIO e gestisce la chiusura della sessione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Midi;
using CubaseMCP.Protocol;
using CubaseMCP.Transport;
using System.Text;

namespace CubaseMCP;

/// <summary>Collega i flussi standard del processo alla sessione MCP.</summary>
internal static class Program
{
   /// <summary>Avvia la lettura delle richieste e attende la chiusura delle operazioni pendenti.</summary>
   /// <returns>Zero alla chiusura su EOF, uno in caso di errore di I/O.</returns>
   internal static int Main()
   {
      try
      {
         using var input = Console.OpenStandardInput();
         using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false))
         {
            NewLine = "\n",
            AutoFlush = true
         };
         var session = new McpSession(new ToolRegistry(new WinMmDeviceCatalog()), output);
         Console.Error.WriteLine($"CubaseMCP {ServerIdentity.Version} listening on stdio.");
         StdioReader.Read(input, session.Receive);
         session.Drain();
         return 0;
      }
      catch (IOException)
      {
         Console.Error.WriteLine("The stdio connection was closed.");
         return 1;
      }
   }
}
