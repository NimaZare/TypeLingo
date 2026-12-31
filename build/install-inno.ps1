param([Parameter(Mandatory=$true)][string]$CacheDir)
$ErrorActionPreference = 'Stop'
$version = '6.7.4'
$url = 'https://github.com/jrsoftware/issrc/releases/download/is-6_7_4/innosetup-6.7.4.exe'
$sha256 = 'a549929319f9120716677c685535ca4671e4b937b5fdc87e2585f32d8eb30e8c'
New-Item -ItemType Directory -Path $CacheDir -Force | Out-Null
$download = Join-Path $CacheDir "innosetup-$version.exe"
$location = Join-Path $CacheDir "inno-$version"
if (-not (Test-Path $download)) {
    Invoke-WebRequest -Uri $url -OutFile $download -MaximumRetryCount 3 -RetryIntervalSec 2
}
if ((Get-FileHash $download -Algorithm SHA256).Hash.ToLowerInvariant() -ne $sha256) {
    throw 'The Inno Setup compiler download does not match the pinned official SHA-256.'
}
$signature = Get-AuthenticodeSignature $download
if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'Pyrsys B\.V\.') {
    throw "The Inno Setup compiler signature is not valid: $($signature.Status)"
}
if (Test-Path $location) { Remove-Item $location -Recurse -Force }
$args = @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-','/CURRENTUSER',"/DIR=`"$location`"")
$p = Start-Process -FilePath $download -ArgumentList $args -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "Inno Setup compiler installation failed: $($p.ExitCode)" }
$compiler = Join-Path $location 'ISCC.exe'
if (-not (Test-Path $compiler -PathType Leaf)) { throw 'ISCC.exe was not found after installation.' }
Write-Output $compiler
