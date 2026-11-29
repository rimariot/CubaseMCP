// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Delimita i messaggi ricevuti su STDIN e limita la dimensione delle righe.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

namespace CubaseMCP.Transport;

/// <summary>Legge da STDIN righe delimitate da LF riutilizzando il buffer tra i messaggi.</summary>
internal static class StdioReader
{
   /// <summary>Dimensione massima in byte di un messaggio prima del terminatore LF.</summary>
   internal const int MaxFrameBytes = 1024 * 1024;

   /// <summary>Consegna al ricevente ogni riga e accetta un ultimo messaggio terminato da EOF.</summary>
   /// <param name="input">Flusso di byte da leggere fino a EOF.</param>
   /// <param name="receive">Callback sincrono. La memoria è valida fino al ritorno del callback. Un valore null segnala una riga troppo lunga.</param>
   internal static void Read(Stream input, Action<ReadOnlyMemory<byte>?> receive)
   {
      byte[] chunk = new byte[8192];
      using var line = new MemoryStream();
      bool dropping = false;
      int count;
      while ((count = input.Read(chunk)) != 0)
      {
         ReadOnlySpan<byte> remaining = chunk.AsSpan(0, count);
         while (!remaining.IsEmpty)
         {
            int lf = remaining.IndexOf((byte)'\n');
            var part = lf < 0 ? remaining : remaining[..lf];
            if (!dropping && line.Length + part.Length > MaxFrameBytes)
            {
               dropping = true;
               receive(null);
            }
            if (!dropping)
               line.Write(part);
            if (lf < 0)
               break;

            if (!dropping)
               receive(line.GetBuffer().AsMemory(0, (int)line.Length));
            line.SetLength(0);
            dropping = false;
            remaining = remaining[(lf + 1)..];
         }
      }
      if (!dropping && line.Length > 0)
         receive(line.GetBuffer().AsMemory(0, (int)line.Length));
   }
}
