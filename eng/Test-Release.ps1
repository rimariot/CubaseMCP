# Product: CubaseMCP
# Author: Riccardo Mariotti
# Created: 2026-12-06
# Last-Modified: 2026-12-06
# Verifica lo ZIP e il manifesto, poi estrae il server da collaudare in una nuova directory.
# SPDX-License-Identifier: MIT
# Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

[CmdletBinding()]
param(
   [Parameter(Mandatory)][string]$Archive,
   [Parameter(Mandatory)][string]$Destination
)

$ErrorActionPreference = 'Stop'
$file = Get-Item -LiteralPath $Archive
$digest = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
if ([IO.File]::ReadAllText("$($file.FullName).sha256").TrimEnd() -cne "$digest  $($file.Name)") {
   throw 'Checksum esterno dello ZIP non valido.'
}
if (Test-Path -LiteralPath $Destination) { throw 'Usare una nuova directory di estrazione.' }
$targetPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($file.FullName)
try {
   $payload = @('CubaseMCP.exe', 'LEGGIMI.md', 'LICENSE')
   $expected = $payload + 'SHA256SUMS.txt'
   $entries = @($zip.Entries | ForEach-Object FullName)
   if ($entries.Count -ne $expected.Count -or (Compare-Object $entries $expected -CaseSensitive)) {
      throw 'Contenuto dello ZIP inatteso.'
   }
   $reader = [IO.StreamReader]::new($zip.GetEntry('SHA256SUMS.txt').Open())
   try { $lines = @($reader.ReadToEnd().TrimEnd() -split '\r?\n') } finally { $reader.Dispose() }
   if ($lines.Count -ne $payload.Count) { throw 'Numero di impronte errato nel manifesto.' }
   foreach ($name in $payload) {
      $stream = $zip.GetEntry($name).Open()
      try { $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash } finally { $stream.Dispose() }
      if ($lines -cnotcontains "$hash  $name") { throw "Impronta interna non valida per $name." }
   }
   [IO.Compression.ZipFileExtensions]::ExtractToDirectory($zip, $targetPath)
} finally {
   $zip.Dispose()
}
(Get-Item -LiteralPath (Join-Path $Destination 'CubaseMCP.exe')).FullName
