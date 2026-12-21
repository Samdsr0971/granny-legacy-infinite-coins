# Fetches the pinned offline bundle that gets embedded into the trainer EXE.
# MelonLoader normally downloads Cpp2IL + Unity dependencies from GitHub on
# first launch; that download died on Reza's PC (connection aborted), so the
# trainer carries the exact same files inside itself instead.
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

# Get-FileHash is not available in the PowerShell host MSBuild launches on
# the GitHub runner, so hash with .NET directly instead.
function Get-Sha256Hex($path) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $stream = [IO.File]::OpenRead($path)
        try { return ([BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-', '').ToLowerInvariant() }
        finally { $stream.Dispose() }
    } finally { $sha.Dispose() }
}

$files = @(
    @{ Name = 'MelonLoader.x64.zip'
       Url  = 'https://github.com/LavaGang/MelonLoader/releases/download/v0.7.3/MelonLoader.x64.zip'
       Sha  = '5b2b2f3d1cd42b59ec886c5bdc2663edae87a0097a4f4a8f58c0965a99dda416' },
    @{ Name = 'Cpp2IL.exe'
       Url  = 'https://github.com/SamboyCoding/Cpp2IL/releases/download/2022.1.0-pre-release.21/Cpp2IL-2022.1.0-pre-release.21-Windows.exe'
       Sha  = '663fb432433b4371fd1ee0ebc321a8fff2a9aac5ac4230c843f9e03ddee4e04c' },
    @{ Name = 'Cpp2IL.Plugin.StrippedCodeRegSupport.dll'
       Url  = 'https://github.com/SamboyCoding/Cpp2IL/releases/download/2022.1.0-pre-release.21/Cpp2IL.Plugin.StrippedCodeRegSupport.dll'
       Sha  = '2cc4f8c66541f18b4daed5410149ee7859c3190454d30bda5ccd0895d2989ee6' },
    @{ Name = 'UnityDependencies_2022.3.62.zip'
       Url  = 'https://github.com/LavaGang/MelonLoader.UnityDependencies/releases/download/2022.3.62/Managed.zip'
       Sha  = 'e56a9f20544d4b79560da04bf7745377ec52a3406a62f744b3b41e256e34caa6' }
)

$stage = Join-Path $PSScriptRoot 'offline-stage'
New-Item -ItemType Directory -Force $stage | Out-Null

foreach ($f in $files) {
    $dest = Join-Path $stage $f.Name
    if (-not (Test-Path $dest) -or
        (Get-Sha256Hex $dest) -ne $f.Sha) {
        Write-Host "Downloading $($f.Name) ..."
        Invoke-WebRequest -Uri $f.Url -OutFile $dest -UseBasicParsing
    }
    $actual = Get-Sha256Hex $dest
    if ($actual -ne $f.Sha) {
        throw "SHA-256 mismatch for $($f.Name): $actual"
    }
    Write-Host "$($f.Name) OK ($((Get-Item $dest).Length) bytes)"
}

$zip = Join-Path $PSScriptRoot 'offline-deps.zip'
if (Test-Path $zip) { Remove-Item $zip }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
Write-Host "offline-deps.zip: $((Get-Item $zip).Length) bytes"
