<#
  Upgrades every package that NuGet Audit reports as vulnerable (direct OR transitive)
  to the newest stable version that has the same major version as your target framework.

  Run from the solution root:
      .\tools\update-security-packages.ps1

  If something is still reported afterwards, try the next major version:
      .\tools\update-security-packages.ps1 -Major 11
#>
param([int]$Major = 10)

$ErrorActionPreference = 'Stop'

$projects = @(
    'src/Perfume.Domain',
    'src/Perfume.Application',
    'src/Perfume.Infrastructure',
    'src/Perfume.Web',
    'tests/Perfume.Tests'
)

function Get-LatestStable([string]$Id, [int]$Major) {
    $url = "https://api.nuget.org/v3-flatcontainer/$($Id.ToLowerInvariant())/index.json"
    $versions = (Invoke-RestMethod -Uri $url).versions |
        Where-Object { $_ -match "^$Major\.\d+\.\d+$" } |
        Sort-Object { [version]$_ }
    $versions | Select-Object -Last 1
}

foreach ($project in $projects) {
    Write-Host "`n== $project ==" -ForegroundColor Cyan

    $report = dotnet list $project package --vulnerable --include-transitive 2>&1 | Out-String
    $names = [regex]::Matches($report, '>\s+(\S+)\s+[^\r\n]*https://github\.com/advisories') |
        ForEach-Object { $_.Groups[1].Value } |
        Sort-Object -Unique

    if (-not $names) {
        Write-Host 'No vulnerable packages.' -ForegroundColor Green
        continue
    }

    foreach ($name in $names) {
        $version = Get-LatestStable $name $Major
        if (-not $version) {
            Write-Warning "No stable $Major.x version of $name was found. Skipping."
            continue
        }

        Write-Host "Upgrading $name -> $version"
        dotnet add $project package $name --version $version | Out-Null
    }
}

Write-Host "`n== Verification ==" -ForegroundColor Cyan
foreach ($project in $projects) {
    dotnet list $project package --vulnerable --include-transitive 2>&1 | Select-String -Pattern 'no vulnerable|>\s+\S+'
}
Write-Host "`nDone. Now run: dotnet build" -ForegroundColor Green
