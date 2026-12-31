[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Tag)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent $PSScriptRoot
Push-Location $root
try{
    if(-not $IsWindows){throw 'Official Windows installer releases must be built on a Windows runner.'}
    $project='src/TypeLingo.App/TypeLingo.csproj'
    [xml]$projectXml=Get-Content -Raw $project
    $version=[string]$projectXml.Project.PropertyGroup.Version
    if($version -notmatch '^\d+\.\d+\.\d+$' -or $Tag -ne "v$version"){throw "Tag $Tag does not match project version $version."}
    $sha=(& git rev-parse HEAD).Trim()
    if($LASTEXITCODE -ne 0 -or $sha -notmatch '^[0-9a-f]{40}$'){throw 'Missing exact source commit.'}
    $tagSha=(& git rev-list -n 1 $Tag).Trim()
    if($LASTEXITCODE -ne 0 -or $tagSha -ne $sha){throw 'Release tag does not point to the checked-out source commit.'}
    $tracked=@(& git ls-files)
    if($LASTEXITCODE -ne 0){throw 'Could not inspect source tree.'}
    foreach($path in $tracked){
        if($path -match '(^|/)(bin|obj|artifacts|build-cache|test-models)(/|$)|^engine/runtime/|\.tar\.gz$|\.(exe|dll|msi|zip|deb|rpm|pdb|pfx|p12)$'){
            throw "Binary or build output must not be tracked: $path"
        }
    }
    $publish=Join-Path $root 'artifacts/publish'
    $release=Join-Path $root 'artifacts/release'
    $cache=Join-Path $root 'build-cache'
    foreach($dir in @($publish,$release)){if(Test-Path $dir){Remove-Item $dir -Recurse -Force};New-Item -ItemType Directory -Path $dir | Out-Null}
    & python engine/prepare.py
    if($LASTEXITCODE -ne 0){throw 'Pinned offline runtime reconstruction failed.'}
    $modelDir=Join-Path $root 'test-models'
    & "$PSScriptRoot/prepare-model-tests.ps1" -Directory $modelDir
    $env:TYPELINGO_MODELS=$modelDir
    $env:TYPELINGO_PYTHON=Join-Path $root 'engine/runtime/python.exe'
    Remove-Item Env:TYPELINGO_DOWNLOAD,Env:TYPELINGO_RESUME -ErrorAction SilentlyContinue
    # The release gate runs deterministic tests plus real local inference on
    # Windows using the built runtime; unstable free online endpoints use mocks.
    & dotnet run --project tests/Tests.csproj -c Release
    if($LASTEXITCODE -ne 0){throw 'Regression or offline inference tests failed.'}
    $repoValue=''
    if($env:GITHUB_REPOSITORY){
        if($env:GITHUB_REPOSITORY -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$'){throw 'Invalid repository identity.'}
        $repoValue="https://github.com/$env:GITHUB_REPOSITORY"
    }
    & dotnet publish $project -c Release -r win-x64 --self-contained true -o $publish "-p:TypeLingoRepository=$repoValue" "-p:TypeLingoCommit=$sha" -p:ContinuousIntegrationBuild=true
    if($LASTEXITCODE -ne 0){throw 'Windows self-contained build failed.'}
    foreach($name in @('LICENSE','PRIVACY.md','SECURITY.md','COMPATIBILITY.md','CHANGELOG.md','FieldTest.html')){
        Copy-Item (Join-Path $root $name) (Join-Path $publish $name)
    }
    # Keep application packages lean and self-contained: the repository README
    # includes source-only marketing images/links, so ship a standalone guide.
    Copy-Item 'docs/BINARY-README.md' (Join-Path $publish 'README.md')
    Copy-Item 'docs/LINUX-PACKAGING.md' (Join-Path $publish 'LINUX-INSTALL.md')
    New-Item -ItemType Directory -Path (Join-Path $publish 'linux') -Force | Out-Null
    Copy-Item 'linux/README.md' (Join-Path $publish 'linux/README.md')
    New-Item -ItemType Directory -Path (Join-Path $publish 'Assets') -Force | Out-Null
    Copy-Item 'src/TypeLingo.App/Assets/OFL.txt' (Join-Path $publish 'Assets/OFL.txt')
    New-Item -ItemType Directory -Path (Join-Path $publish 'tools') -Force | Out-Null
    Copy-Item 'tools/Measure-TypeLingo.ps1' (Join-Path $publish 'tools/Measure-TypeLingo.ps1')
    # Include actual notices from the exact NuGet runtime packages used by restore.
    $assets=Get-Content 'src/TypeLingo.App/obj/project.assets.json' -Raw | ConvertFrom-Json
    $nuget=$assets.packageFolders.PSObject.Properties.Name | Select-Object -First 1
    $runtimeVersion=[string]$projectXml.Project.PropertyGroup.RuntimeFrameworkVersion
    Copy-Item (Join-Path $nuget "microsoft.netcore.app.runtime.win-x64/$runtimeVersion/LICENSE.TXT") (Join-Path $publish 'DOTNET-LICENSE.txt')
    Copy-Item (Join-Path $nuget "microsoft.netcore.app.runtime.win-x64/$runtimeVersion/THIRD-PARTY-NOTICES.TXT") (Join-Path $publish 'DOTNET-THIRD-PARTY-NOTICES.txt')
    Copy-Item (Join-Path $nuget "microsoft.windowsdesktop.app.runtime.win-x64/$runtimeVersion/LICENSE") (Join-Path $publish 'WINDOWSDESKTOP-LICENSE.txt')
    Get-ChildItem $publish -Recurse -Filter '*.pdb' -File | Remove-Item -Force
    @("TypeLingo $version","Source commit: $sha","Repository: $repoValue","Build run: $env:GITHUB_RUN_ID",
      "SDK: $(& dotnet --version)","Runtime: .NET $runtimeVersion","Platform: Windows x64 self-contained",
      "Authenticode: unsigned; public releases include GitHub provenance attestations when available.")|
        Set-Content -Path (Join-Path $publish 'BUILD-INFO.txt') -Encoding utf8
    $portable=Join-Path $release "TypeLingo-$version-Portable-x64.zip"
    [System.IO.Compression.ZipFile]::CreateFromDirectory($publish,$portable,[System.IO.Compression.CompressionLevel]::Optimal,$false)
    $source=Join-Path $release "TypeLingo-$version-Source.zip"
    & git archive --format=zip "--output=$source" HEAD
    if($LASTEXITCODE -ne 0){throw 'Source archive failed.'}
    $compiler=& "$PSScriptRoot/install-inno.ps1" -CacheDir $cache
    & $compiler "/DBuildVersion=$version" "/DPublishDir=$publish" "/DReleaseDir=$release" 'installer/TypeLingo.iss'
    if($LASTEXITCODE -ne 0){throw 'Inno Setup compilation failed.'}
    $setup=Join-Path $release "TypeLingo-$version-Setup-x64.exe"
    if(-not(Test-Path $setup -PathType Leaf)){throw 'Expected setup missing.'}
    if($env:GITHUB_ACTIONS -eq 'true'){
        & "$PSScriptRoot/installer-smoke.ps1" -Installer $setup -PublishDir $publish
    }
    $names=@($setup,$portable,$source) | Sort-Object
    $lines=foreach($f in $names){"$((Get-FileHash $f -Algorithm SHA256).Hash.ToLowerInvariant())  $([IO.Path]::GetFileName($f))"}
    $lines | Set-Content (Join-Path $release 'SHA256SUMS.txt') -Encoding ascii
    & "$PSScriptRoot/verify-release.ps1" -Directory $release -Version $version -Scope Windows
    Write-Host "Release artifacts verified in $release"
}finally{Pop-Location}
