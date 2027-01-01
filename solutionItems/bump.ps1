param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+\.\d+$')]
    [string]$Version,

    [string[]]$Changelog
)

$ErrorActionPreference = 'Stop'

if (-not $Changelog -or $Changelog.Count -eq 0) {
    Write-Host 'Enter changelog lines (empty line to finish):'
    $lines = @()
    while ($true) {
        $line = Read-Host
        if ([string]::IsNullOrEmpty($line)) {
            break
        }
        $lines += $line
    }
    $changelogText = ($lines -join "`n").Trim()
}
else {
    $changelogText = (($Changelog -join "`n") -replace "\r\n", "`n").Trim()
}

if (-not $changelogText) {
    throw 'Changelog cannot be empty.'
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
$projDir = Join-Path $repoRoot 'src\Jellyfin.Plugin.UserStats'
$metaPath = Join-Path $projDir 'meta.json'
$csprojPath = Join-Path $projDir 'Jellyfin.Plugin.UserStats.csproj'
$utf8NoBom = New-Object Text.UTF8Encoding $false

$meta = Get-Content $metaPath -Raw -Encoding UTF8 | ConvertFrom-Json
$currentVersion = [version]$meta.version
$nextVersion = [version]$Version
if ($nextVersion -lt $currentVersion) {
    throw "New version ($Version) must be greater than or equal to current version ($($meta.version))."
}
$meta.version = $Version
$meta.changelog = $changelogText

$rawJson = ConvertTo-Json -InputObject $meta -Depth 4
$depth = 0
$formattedLines = foreach ($rawLine in ($rawJson -split "\r?\n")) {
    $trimmed = $rawLine.Trim()
    if (-not $trimmed) {
        continue
    }
    if ($trimmed -match '^[\}\]]') {
        $depth = [Math]::Max(0, $depth - 1)
    }
    $clean = $trimmed -replace '^("[^"]+"):\s+', '$1: '
    $out = ('  ' * $depth) + $clean
    if ($trimmed -match '[\{\[]$') {
        $depth++
    }
    $out
}
$metaOut = ($formattedLines -join "`r`n") + "`r`n"
[IO.File]::WriteAllText($metaPath, $metaOut, $utf8NoBom)

$csprojRaw = [IO.File]::ReadAllText($csprojPath, [Text.Encoding]::UTF8)
$csprojUpdated = [regex]::Replace(
    $csprojRaw,
    '<Version>[^<]*</Version>',
    "<Version>$Version</Version>",
    1
)
if ($csprojUpdated -eq $csprojRaw -and $csprojRaw -notmatch "<Version>$([regex]::Escape($Version))</Version>") {
    throw 'Tag <Version>...</Version> not found in Jellyfin.Plugin.UserStats.csproj.'
}
[IO.File]::WriteAllText($csprojPath, $csprojUpdated, $utf8NoBom)

Write-Host "Bumped version to $Version"
