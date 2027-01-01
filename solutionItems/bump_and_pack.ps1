param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+\.\d+$')]
    [string]$Version,

    [string[]]$Changelog,

    [string]$Owner = 'kirichenec',
    [string]$Repo = 'Jellyfin.Plugin',
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'

$bumpScript = Join-Path $PSScriptRoot 'bump.ps1'
$packScript = Join-Path $PSScriptRoot 'pack.ps1'

$bumpParams = @{
    Version = $Version
}
if ($PSBoundParameters.ContainsKey('Changelog')) {
    $bumpParams['Changelog'] = $Changelog
}

& $bumpScript @bumpParams

if (-not $DryRun) {
    $repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
    $versionFiles = @(
        'src/Jellyfin.Plugin.UserStats/meta.json',
        'src/Jellyfin.Plugin.UserStats/Jellyfin.Plugin.UserStats.csproj'
    )

    Push-Location $repoRoot
    try {
        git add -- $versionFiles
        git diff --cached --quiet -- $versionFiles
        if ($LASTEXITCODE -ne 0) {
            git commit -m "chore: bump version to $Version"
            if ($LASTEXITCODE -ne 0) {
                throw 'git commit failed'
            }
        }
    }
    finally {
        Pop-Location
    }
}

& $packScript -Owner $Owner -Repo $Repo -DryRun:$DryRun
