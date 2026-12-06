# Product: CubaseMCP
# Author: Riccardo Mariotti
# Created: 2026-11-29
# Last-Modified: 2026-12-06
# Pubblica il server Native AOT e prepara la distribuzione Windows con guida, licenza e hash.
# SPDX-License-Identifier: MIT
# Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

[CmdletBinding()]
param([switch]$NoRestore)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$settings = [xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)
$version = [version]$settings.Project.PropertyGroup.Version
$guide = Join-Path $root "docs/GUIDA_$($version.ToString(2)).md"
if (!(Test-Path -LiteralPath $guide -PathType Leaf)) { throw "Guida della versione mancante: $guide" }
$output = Join-Path $root "artifacts/$version"
$publish = Join-Path $output 'publish'
$package = Join-Path $output 'win-x64'
$zip = Join-Path $output "CubaseMCP-$version-win-x64.zip"
$buildArgs = @('publish', (Join-Path $root 'src/CubaseMCP/CubaseMCP.csproj'), '-c', 'Release', '-r', 'win-x64', '-o', $publish)
if ($NoRestore) { $buildArgs += '--no-restore' }
Push-Location $root
try {
   & dotnet @buildArgs
   if ($LASTEXITCODE -ne 0) { throw "dotnet publish ha restituito $LASTEXITCODE." }
} finally {
   Pop-Location
}
[void][IO.Directory]::CreateDirectory($package)
Copy-Item -LiteralPath (Join-Path $publish 'CubaseMCP.exe') -Destination $package -Force
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $package -Force
Copy-Item -LiteralPath $guide -Destination (Join-Path $package 'LEGGIMI.md') -Force
$names = @('CubaseMCP.exe', 'LICENSE', 'LEGGIMI.md')
$checks = foreach ($name in $names) {
   $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $package $name)).Hash
   "$hash  $name"
}
[IO.File]::WriteAllLines((Join-Path $package 'SHA256SUMS.txt'), [string[]]$checks)
$names += 'SHA256SUMS.txt'
$files = $names | ForEach-Object { Join-Path $package $_ }
$tempArchive = Join-Path $output ("package-" + [guid]::NewGuid().ToString('N') + ".zip")
try {
   Compress-Archive -LiteralPath $files -DestinationPath $tempArchive -CompressionLevel Optimal
   Move-Item -LiteralPath $tempArchive -Destination $zip -Force
} finally {
   if (Test-Path -LiteralPath $tempArchive) { Remove-Item -LiteralPath $tempArchive }
}
$archiveHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash
[IO.File]::WriteAllText("$zip.sha256", "$archiveHash  $([IO.Path]::GetFileName($zip))" + [Environment]::NewLine)
Write-Output $zip
