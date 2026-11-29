// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Estrae in modo atomico la risorsa ES5 nella directory Local del MIDI Remote.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Security.Cryptography;

namespace CubaseMCP.Cubase;

/// <summary>Installa solo il driver CubaseMCP nella directory degli script personali.</summary>
internal static class BridgeInstaller
{
   /// <summary>Estrae la risorsa e accetta un file già installato solo se ha contenuto identico.</summary>
   /// <param name="scriptsRoot">Directory Driver Scripts nel profilo personale di Cubase.</param>
   /// <returns>Percorso completo del driver installato.</returns>
   internal static string Install(string scriptsRoot)
   {
      const string name = "CubaseMCP_Bridge.js";
      string directory = Path.Combine(scriptsRoot, "Local", "CubaseMCP", "Bridge");
      string target = Path.Combine(directory, name);
      using var resource = typeof(BridgeInstaller).Assembly.GetManifestResourceStream(name)
         ?? throw new InvalidDataException("Embedded bridge is missing.");
      Directory.CreateDirectory(directory);
      string temporary = Path.Combine(directory, Path.GetRandomFileName());
      try
      {
         using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            resource.CopyTo(file);
         try { File.Move(temporary, target); }
         catch (IOException) when (File.Exists(target))
         {
            using var existing = File.OpenRead(target);
            using var candidate = File.OpenRead(temporary);
            if (!SHA256.HashData(existing).AsSpan().SequenceEqual(SHA256.HashData(candidate)))
               throw new IOException($"A different bridge already exists: {target}");
         }
         return target;
      }
      finally { File.Delete(temporary); }
   }
}
