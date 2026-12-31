# Hosted CI setup/reinstall/uninstall acceptance. Never modifies a developer's
# profile. This checks installed bytes and data retention, not interactive UIA.
param([Parameter(Mandatory=$true)][string]$Installer,[Parameter(Mandatory=$true)][string]$PublishDir)
$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true' -or -not $env:RUNNER_TEMP){throw 'Installer smoke test requires an ephemeral GitHub-hosted Windows runner.'}
$dest=Join-Path $env:RUNNER_TEMP "typelingo-install-$([Guid]::NewGuid())"
$data=Join-Path $env:LOCALAPPDATA 'TypeLingo'
$run='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$uninstall='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{F8E721C6-B0F2-4A77-99FF-0A4C261D584E}_is1'
# Missing startup property is the expected clean-profile state. The provider
# Get-ItemPropertyValue cmdlet can throw even with SilentlyContinue on Windows.
function Get-StartupValue {
    $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Microsoft\Windows\CurrentVersion\Run')
    if($null -eq $key){return $null}
    try { return $key.GetValue('TypeLingo',$null) } finally { $key.Dispose() }
}
if((Test-Path $data) -or (Test-Path $uninstall) -or $null -ne (Get-StartupValue)){
    throw 'Unexpected existing TypeLingo data or install; refusing to touch an existing profile.'
}
function Run-Checked([string]$Exe,[string[]]$Arguments){
    $p=Start-Process -FilePath $Exe -ArgumentList $Arguments -PassThru -Wait
    if($p.ExitCode -ne 0){throw "Process failed with exit code $($p.ExitCode): $Exe"}
}
function Assert-Install {
    foreach($name in @('TypeLingo.exe','TypeLingo.dll','engine\runtime\python.exe','engine\worker.py')){
        $target=Join-Path $dest $name
        $original=Join-Path $PublishDir $name
        if(-not(Test-Path $target -PathType Leaf) -or (Get-FileHash $target).Hash -ne (Get-FileHash $original).Hash){throw "Installed file mismatch: $name"}
    }
    & (Join-Path $dest 'engine\runtime\python.exe') -I -B -c "import ctranslate2, numpy, sentencepiece, yaml"
    if($LASTEXITCODE -ne 0){throw 'Installed offline runtime cannot import its dependencies.'}
}
$installArgs=@('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-',"/DIR=`"$dest`"",'/TASKS=""')
$createdData=$false
try{
    Run-Checked $Installer $installArgs
    Assert-Install
    if((Test-Path $data) -or $null -ne (Get-StartupValue)){
        throw 'Fresh silent setup unexpectedly created preferences or startup.'
    }
    New-Item -ItemType Directory -Path (Join-Path $data 'Models') -Force | Out-Null
    $createdData=$true
    $pref=Join-Path $data 'preferences.json'
    '{"Enabled":false,"Selected":0,"OnlineConsent":1,"StartEnabled":false,"Delay":1000,"Hotkeys":true,"ExcludedApps":["chrome"],"BatterySaver":true}' | Set-Content -Encoding utf8 $pref
    $marker=Join-Path $data 'Models\ci-retention-marker.txt'
    'synthetic installer test' | Set-Content -Encoding utf8 $marker
    $prefHash=(Get-FileHash $pref).Hash;$modelHash=(Get-FileHash $marker).Hash
    if(-not(Test-Path $run)){New-Item -Path $run | Out-Null}
    $command='"'+(Join-Path $dest 'TypeLingo.exe')+'" --background'
    Set-ItemProperty -Path $run -Name TypeLingo -Value $command
    # Same-version reinstall verifies retention logic. No prior setup existed
    # before 0.9.0, so this is not a cross-version Windows upgrade claim.
    Run-Checked $Installer $installArgs
    Assert-Install
    if((Get-FileHash $pref).Hash -ne $prefHash -or (Get-FileHash $marker).Hash -ne $modelHash -or
       (Get-StartupValue) -ne $command){throw 'Reinstall failed to preserve user data or startup choice.'}
    $uninstaller=Get-ChildItem $dest -Filter 'unins*.exe' | Select-Object -First 1
    if($null -eq $uninstaller){throw 'Uninstaller missing.'}
    Run-Checked $uninstaller.FullName @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART')
    if((Test-Path (Join-Path $dest 'TypeLingo.exe')) -or (Test-Path $uninstall) -or
       $null -ne (Get-StartupValue) -or
       (Get-FileHash $pref).Hash -ne $prefHash -or (Get-FileHash $marker).Hash -ne $modelHash){
        throw 'Uninstall did not remove application/startup cleanly while retaining data.'
    }
    Write-Host 'Windows CI installer, installed runtime, same-version reinstall and silent uninstall checks passed.'
} finally {
    # Remove only synthetic artifacts created inside this isolated runner profile.
    if($createdData){
        if($null -ne (Get-StartupValue)){Remove-ItemProperty -Path $run -Name TypeLingo}
        if(Test-Path $data){Remove-Item $data -Recurse -Force}
    }
}
