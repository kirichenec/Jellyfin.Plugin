param(
    [string]$Owner = 'kirichenec',
    [string]$Repo = 'Jellyfin.Plugin',
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'

if (-not $DryRun -and -not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw 'GitHub CLI (gh) is not installed or not in PATH.'
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
$proj = Join-Path $repoRoot 'src\Jellyfin.Plugin.UserStats'
$meta = Get-Content (Join-Path $proj 'meta.json') -Raw -Encoding UTF8 | ConvertFrom-Json

$tag = "v$($meta.version)"
$zipName = "Jellyfin.Plugin.UserStats_$($meta.version).zip"
$zip = Join-Path $PSScriptRoot $zipName
$stage = Join-Path $PSScriptRoot 'stage'
$manifestPath = Join-Path $PSScriptRoot 'manifest.json'

try {
    if (Test-Path $stage) {
        Remove-Item -Path $stage -Recurse -Force
    }

    dotnet publish (Join-Path $proj 'Jellyfin.Plugin.UserStats.csproj') -c Release -o $stage | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE"
    }

    Compress-Archive `
        -Path (Join-Path $stage 'Jellyfin.Plugin.UserStats.dll'),
              (Join-Path $stage 'SQLitePCL.pretty.dll'),
              (Join-Path $stage 'meta.json'),
              (Join-Path $stage 'thumb.png') `
        -DestinationPath $zip `
        -Force

    $md5 = (Get-FileHash -Path $zip -Algorithm MD5).Hash.ToLowerInvariant()
    $parsed = Get-Content $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $plugin = if ($parsed -is [System.Array]) { $parsed[0] } else { $parsed }

    $plugin.name = $meta.name
    $plugin.overview = $meta.overview
    $plugin.description = $meta.description

    $sourceUrl = @(
        'https:/',
        'github.com',
        $Owner,
        $Repo,
        'releases',
        'download',
        $tag,
        $zipName
    ) -join '/'

    $entry = [ordered]@{
        version = $meta.version
        changelog = $meta.changelog
        targetAbi = $meta.targetAbi
        sourceUrl = $sourceUrl
        checksum = $md5
        timestamp = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
    }

    $plugin.versions = @($entry) + @($plugin.versions | Where-Object { $_.version -ne $meta.version })
    $rawJson = ConvertTo-Json -InputObject @($plugin) -Depth 6
    $depth = 0
    $lines = foreach ($rawLine in ($rawJson -split "\r?\n")) {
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
    $formatted = ($lines -join "`r`n") + "`r`n"
    [IO.File]::WriteAllText($manifestPath, $formatted, (New-Object Text.UTF8Encoding $false))

    if ($DryRun) {
        Write-Host "DryRun: skipped git commit/push and GitHub release for $tag ($zipName, MD5: $md5)"
        Write-Host "Source URL: $sourceUrl"
    }
    else {
        Push-Location $repoRoot
        try {
            git add -- 'solutionItems/manifest.json'
            git diff --cached --quiet -- 'solutionItems/manifest.json'
            if ($LASTEXITCODE -ne 0) {
                git commit -m "chore: update manifest for $tag"
                if ($LASTEXITCODE -ne 0) {
                    throw 'git commit failed'
                }
                git push
                if ($LASTEXITCODE -ne 0) {
                    throw 'git push failed'
                }
            }
        }
        finally {
            Pop-Location
        }

        $ghRepo = "$Owner/$Repo"
        $prevEap = $ErrorActionPreference
        $ErrorActionPreference = 'Continue'
        try {
            $null = & gh release view $tag --repo $ghRepo 2>&1
            $releaseExists = ($LASTEXITCODE -eq 0)
        }
        finally {
            $ErrorActionPreference = $prevEap
        }

        if ($releaseExists) {
            gh release upload $tag $zip --repo $ghRepo --clobber
        }
        else {
            gh release create $tag $zip --repo $ghRepo --title $tag --notes $meta.changelog
        }

        if ($LASTEXITCODE -ne 0) {
            throw "gh release failed with exit code $LASTEXITCODE"
        }

        Write-Host "Released $tag ($zipName, MD5: $md5)"
        Write-Host "Source URL: $sourceUrl"
    }
}
finally {
    if (Test-Path $stage) {
        Remove-Item -Path $stage -Recurse -Force
    }
    if (Test-Path $zip) {
        Remove-Item -Path $zip -Force
    }
}
