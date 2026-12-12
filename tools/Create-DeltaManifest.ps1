param(
    [Parameter(Mandatory = $true)][string]$BuildDirectory,
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$Repository,
    [Parameter(Mandatory = $true)][string]$OutputDirectory
)

$ErrorActionPreference = "Stop"
$buildRoot = (Resolve-Path $BuildDirectory).Path
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$releaseFiles = @()
$uniqueAssets = @{}

Get-ChildItem -LiteralPath $buildRoot -File -Recurse | Sort-Object FullName | ForEach-Object {
    $file = $_
    $relative = [System.IO.Path]::GetRelativePath($buildRoot, $file.FullName).Replace("\", "/")
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $assetName = "$hash.bin"
    $assetPath = Join-Path $OutputDirectory $assetName

    if (-not $uniqueAssets.ContainsKey($hash)) {
        Copy-Item -LiteralPath $file.FullName -Destination $assetPath -Force
        $uniqueAssets[$hash] = $assetName
    }

    $releaseFiles += [ordered]@{
        path = $relative
        sha256 = $hash
        download_url = "https://github.com/$Repository/releases/download/v$Version/$assetName"
    }
}

$manifest = [ordered]@{
    version = $Version
    files = $releaseFiles
}
$manifestPath = Join-Path $OutputDirectory "files-manifest.json"
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath -Encoding utf8
Write-Host "Created delta manifest for $($releaseFiles.Count) files and $($uniqueAssets.Count) unique payloads."
