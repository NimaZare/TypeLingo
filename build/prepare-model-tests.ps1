param([Parameter(Mandatory=$true)][string]$Directory)
$ErrorActionPreference = 'Stop'
New-Item -Path $Directory -ItemType Directory -Force | Out-Null
$models = @(
    @{ Name='fa_en'; Hash='ee79b584708fefff1cf61181fcb89b9c207b3bfeb2287c5610c3399dd034074c'; Bytes=118419119 },
    @{ Name='en_fa'; Hash='9960466e7c3ea1732ef8a2260e8f25581498e9b4c3319b442ee1ea8ba0264466'; Bytes=124013736 }
)
foreach ($model in $models) {
    $file = Join-Path $Directory "$($model.Name).argosmodel"
    if (-not (Test-Path $file)) {
        Invoke-WebRequest -Uri "https://argos-net.com/v1/translate-$($model.Name)-1_5.argosmodel" -OutFile $file -MaximumRetryCount 3 -RetryIntervalSec 2
    }
    if ((Get-Item $file).Length -ne $model.Bytes -or (Get-FileHash $file -Algorithm SHA256).Hash.ToLowerInvariant() -ne $model.Hash) {
        throw "Pinned offline-model verification failed: $($model.Name)"
    }
}
