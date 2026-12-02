<#
.SYNOPSIS
  Packs the libraries and runs a .NET Framework 4.8.1 x64 console app that consumes the .nupkg files.
.DESCRIPTION
  Validates restore, transitive dependencies (System.Memory, System.Collections.Immutable, ...), binding
  redirects and the QuestPDF native binaries exactly as an external net481 consumer would see them.
  Windows only. Run from the repository root:  pwsh eng/scripts/run-package-smoke.ps1
#>
param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$packages = Join-Path $root 'artifacts\packages'
if (Test-Path $packages) { Remove-Item $packages -Recurse -Force }
New-Item -ItemType Directory -Path $packages | Out-Null

foreach ($name in 'Abstractions', 'Core', 'QuestPdf') {
    dotnet pack (Join-Path $root "src\IATec.Shared.Net.Report.$name\IATec.Shared.Net.Report.$name.csproj") -c $Configuration -o $packages
    if ($LASTEXITCODE -ne 0) { throw "pack failed for $name" }
}

$versions = Get-Content (Join-Path $root 'eng\versions.json') -Raw | ConvertFrom-Json
$version = $versions.'IATec.Shared.Net.Report.Core'.version
$smoke = Join-Path $root 'tests\IATec.Shared.Net.Report.PackageSmoke\IATec.Shared.Net.Report.PackageSmoke.csproj'
dotnet restore $smoke -p:SmokePackageVersion=$version --force --no-cache
if ($LASTEXITCODE -ne 0) { throw 'restore failed' }
dotnet run --project $smoke -c $Configuration --no-restore -p:SmokePackageVersion=$version
exit $LASTEXITCODE
