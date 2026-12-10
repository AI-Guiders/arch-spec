param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
)

$ErrorActionPreference = 'Stop'

$core = Join-Path $RepoRoot 'src/ArchSpec.Core/ArchSpec.Core.csproj'
$docGen = Join-Path $RepoRoot 'src/ArchSpec.DocGen/ArchSpec.DocGen.csproj'

Write-Host 'Building ArchSpec.Core (Release)...'
dotnet build $core -c Release | Out-Null

Write-Host 'Generating docs/authoring/generated/AUTHORING.md...'
dotnet run --project $docGen -- $RepoRoot
