function Format-NormalizedJson {
    param(
        [Parameter(Mandatory = $true)]
        [object]$InputObject,

        [int]$Depth = 6
    )

    $rawJson = ConvertTo-Json -InputObject $InputObject -Depth $Depth
    $indent = 0
    $lines = foreach ($rawLine in ($rawJson -split "\r?\n")) {
        $trimmed = $rawLine.Trim()
        if (-not $trimmed) {
            continue
        }
        if ($trimmed -match '^[\}\]]') {
            $indent = [Math]::Max(0, $indent - 1)
        }
        $clean = $trimmed -replace '^("[^"]+"):\s+', '$1: '
        $out = ('  ' * $indent) + $clean
        if ($trimmed -match '[\{\[]$') {
            $indent++
        }
        $out
    }

    return ($lines -join "`r`n") + "`r`n"
}
