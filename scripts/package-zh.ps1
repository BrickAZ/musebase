#Requires -Version 7.2
[CmdletBinding()]
param(
    [string]$Vpk = 'vpk',
    [string]$OutputRoot = (Join-Path $PSScriptRoot '..\Releases')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'src\Musebase.Windows\Musebase.Windows.csproj'
$icon = Join-Path $root 'src\Musebase.Windows\assets\app.ico'
$tool = (Get-Command $Vpk -CommandType Application).Source
$work = Join-Path $root ('artifacts\zh-' + [guid]::NewGuid().ToString('N'))
$nu = Join-Path $work 'updates'
$installed = Join-Path $work 'installed'
$portable = Join-Path $work 'portable\Musebase-ZH'

function Confirm-ToolExit([string]$Step) {
    if ($LASTEXITCODE -ne 0) { throw "$Step failed ($LASTEXITCODE)" }
}
function Add-PackageNotices([string]$Folder, [string]$Build) {
    $assets = Get-Content -Raw -LiteralPath "$Build\obj\Musebase.Windows\project.assets.json" | ConvertFrom-Json -AsHashtable
    $licenses = New-Item -ItemType Directory -Path "$Folder\licenses"
    $packages = @($assets.libraries.Values | Where-Object type -eq 'package' | ForEach-Object { $_.path })
    foreach ($dep in $assets.project.frameworks.Values.downloadDependencies) {
        $version = $dep.version.TrimStart('[').Split(',')[0]
        $packages += "$($dep.name.ToLowerInvariant())/$version"
    }
    foreach ($pkg in ($packages | Sort-Object -Unique)) {
        $id = $pkg.Split('/')[0]
        foreach ($cache in $assets.packageFolders.Keys) {
            $dir = Join-Path $cache $pkg
            if (!(Test-Path -LiteralPath $dir)) { continue }
            foreach ($notice in 'LICENSE','LICENSE.TXT','THIRD-PARTY-NOTICES.TXT') {
                $file = Join-Path $dir $notice
                if (Test-Path -LiteralPath $file -PathType Leaf) {
                    Copy-Item -LiteralPath $file -Destination (Join-Path $licenses.FullName "$id-$notice")
                }
            }
            break
        }
    }
    foreach ($name in 'THIRD-PARTY.txt','使用说明.txt') {
        Copy-Item -LiteralPath "$root\packaging\zh\$name" -Destination $Folder
    }
    foreach ($name in 'Musebase.ZH.exe','LICENSE.txt','OpenCC\LICENSE','licenses\microsoft.netcore.app.runtime.win-x64-LICENSE.TXT') {
        if (!(Test-Path -LiteralPath "$Folder\$name" -PathType Leaf)) { throw "Required file missing: $name" }
    }
    $unwanted = Get-ChildItem -LiteralPath $Folder -Force -Recurse |
        Where-Object Name -Match '^(?:Profile|settings\.json|ArtistAliases\.json|SpotifyTracks\.json|RecordingAliases\.json|.+\.(?:db|pdb|log|pfx|pem|sqlite|key))$'
    if ($unwanted) { throw "Unexpected files: $($unwanted.Name)" }
}

Push-Location $root
try {
    $dirty = git status --porcelain
    Confirm-ToolExit 'git status'
    if ($dirty) { throw 'Build from a clean checkout to keep the source archive and binaries in sync.' }
    $version = (dotnet msbuild $project -nologo -p:MusebaseEdition=Installed -getProperty:Version | Select-Object -Last 1).Trim()
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid release version $version" }
    $dest = [IO.Path]::GetFullPath((Join-Path $OutputRoot $version))
    if (Test-Path -LiteralPath $dest) { throw "Select a new output directory. Already exists: $dest" }
    $prefix = "Musebase-ZH-$version-win-x64"
    Write-Host "Workspace $work"
    $null = New-Item -ItemType Directory -Path $nu
    dotnet test tests/Musebase.Core.Tests/Musebase.Core.Tests.csproj -c Release -m:1 -v:q -p:UseSharedCompilation=false --artifacts-path "$work\tests" --results-directory "$work\results" --logger 'trx;LogFileName=windows-zh.trx'
    Confirm-ToolExit 'Tests'

    foreach ($edition in 'Installed','Portable') {
        $build = "$work\build-$edition"
        $out = if ($edition -eq 'Installed') { $installed } else { $portable }
        $extra = @()
        if ($edition -eq 'Portable') {
            $extra = @('-p:PublishSingleFile=true','-p:IncludeNativeLibrariesForSelfExtract=true','-p:EnableCompressionInSingleFile=true')
        }
        dotnet publish $project -c Release -r win-x64 --self-contained true "-p:MusebaseEdition=$edition" -p:DebugType=None -p:UseSharedCompilation=false -m:1 -v:minimal --artifacts-path $build -o $out @extra
        Confirm-ToolExit "Publish $edition"
        # Browser display is hosted by the main process. Do not ship the separate demo host.
        foreach ($name in 'Musebase.Browser.exe','Musebase.Browser.runtimeconfig.json','Musebase.Browser.deps.json') {
            $artifact = Join-Path $out $name
            if (Test-Path -LiteralPath $artifact -PathType Leaf) {
                Move-Item -LiteralPath $artifact -Destination (Join-Path $build $name)
            }
        }
        Add-PackageNotices $out $build
        $exe = Get-Item -LiteralPath "$out\Musebase.ZH.exe"
        if ($exe.VersionInfo.ProductVersion.Split('+')[0] -ne $version) { throw 'Version mismatch' }
        if ($edition -eq 'Portable' -and $exe.Length -lt 40MB) { throw 'Missing runtime bundle' }
    }

    & $tool pack --packId Musebase.ZH --packTitle 'Musebase 中文增强版' --packAuthors 'BrickAZ' --packVersion $version --packDir $installed --mainExe Musebase.ZH.exe --icon $icon --noPortable true --outputDir $nu
    Confirm-ToolExit 'Velopack'
    $setup = Join-Path $nu 'Musebase.ZH-win-Setup.exe'
    foreach ($name in $setup,"$nu\releases.win.json","$nu\Musebase.ZH-$version-full.nupkg") {
        if (!(Test-Path -LiteralPath $name)) {throw "Missing Velopack output: $name"}
    }

    $bundle = Join-Path $work 'bundle'
    $null = New-Item -ItemType Directory -Path $bundle
    Copy-Item -LiteralPath $setup -Destination "$bundle\$prefix-Setup.exe"
    [IO.Compression.ZipFile]::CreateFromDirectory($portable, "$bundle\$prefix-Portable.zip", [IO.Compression.CompressionLevel]::Optimal, $true)
    git archive --format=zip --prefix="Musebase-ZH-$version/" --output="$bundle\Musebase-ZH-$version-Source.zip" HEAD
    Confirm-ToolExit 'Source archive'
    $files = Get-ChildItem -LiteralPath $bundle -File | Sort-Object Name
    $files | ForEach-Object {
        "$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"
    } | Set-Content -LiteralPath "$bundle\SHA256SUMS.txt" -Encoding ascii

    $null = New-Item -ItemType Directory -Path $dest
    Get-ChildItem -LiteralPath $bundle -File | Copy-Item -Destination $dest
    Write-Host "Packages: $dest"
    Write-Host "Update feed for the same build: $nu"
    Write-Host "Test report: $work\results\windows-zh.trx"
} finally {
    Pop-Location
}
