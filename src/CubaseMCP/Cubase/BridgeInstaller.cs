// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-30
// Estrae in modo atomico la risorsa ES5 nella directory Local del MIDI Remote.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Security.Cryptography;

namespace CubaseMCP.Cubase;

/// <summary>Installa solo il driver CubaseMCP nella directory degli script personali.</summary>
internal static class BridgeInstaller
{
   /// <summary>Installa il driver o aggiorna atomicamente una copia ufficiale della versione precedente.</summary>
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
            using var existing = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var candidate = File.OpenRead(temporary);
            var installed = Convert.ToHexString(SHA256.HashData(existing));
            if (installed == Convert.ToHexString(SHA256.HashData(candidate))) return target;
            const string version020 = "B36C9FD9156BBA2DF219772B498F139F1BC89D3C55646C960A963B1A66994EC4";
            const string version030 = "AA39B6578B26D5827572E48EEC35426D000F16150A4A7D850F671510C011DFAD";
            const string version040 = "1B06DD26F366198F1FD655B567F20F018356254448A5A51E8049651C49816DEB";
            const string version050 = "69F9F8F578FB62F50516E7AF05FC01B998AD58A4E54F57490EC8D7F9225B11B9";
            const string version060 = "CEA1373C49975E549C6640A2165227389ED82D75C5132618CDFC33B71A884EF8";
            const string version070 = "3823CF09D24106F1C2A2B626BD0F4A04B3994B9CCF693535944D6DF846EE473B";
            const string version080 = "A7AA8E8017861A272AF17D4D6073BC2370504129F31BC652AA1BAA81555E40F1";
            if (installed is not (version020 or version030 or version040 or version050 or version060 or version070 or version080))
               throw new IOException($"A different bridge already exists: {target}");
            candidate.Close();
            existing.Close();
            File.Replace(temporary, target, null);
         }
         return target;
      }
      finally { File.Delete(temporary); }
   }
}
