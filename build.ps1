#Requires -Version 7.0
[CmdletBinding()]
param([switch]$SkipPublish)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$project = 'KeepCodexForCode.csproj'
$version = ([xml](Get-Content -Raw -LiteralPath $project)).Project.PropertyGroup.Version
$dist = Join-Path $PSScriptRoot 'dist'
$checks = Join-Path $PSScriptRoot 'test-results'
New-Item -ItemType Directory -Force -Path $dist, $checks | Out-Null
$archives = @()

foreach ($variant in @('portable','standalone')) {
    $out = Join-Path $dist $variant
    $bundled = $variant -eq 'standalone'
    if (!$SkipPublish) {
        dotnet publish $project -c Release -r win-x64 --self-contained $bundled.ToString().ToLowerInvariant() -o $out
        if ($LASTEXITCODE -ne 0) { throw "Build failed for $variant" }
    }
    $exe = Join-Path $out 'KeepCodexForCode.exe'
    if ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion.Split('+')[0] -ne $version) {
        throw "Wrong executable version for $variant"
    }
    $report = Join-Path $checks "settings-$variant.txt"
    $run = Start-Process -FilePath $exe -WindowStyle Hidden -Wait -PassThru -ArgumentList @('--self-test',('"' + $report + '"'))
    if ($run.ExitCode -ne 0) { throw "Settings test failed. See $report" }
    Get-Content -LiteralPath $report
    $include = @($exe)
    foreach ($language in @('ko','zh-CN','en','ja')) {
        $include += (Get-Item -LiteralPath (Join-Path $PSScriptRoot "USAGE.$language.txt")).FullName
    }
    $flavor = '-lite'
    if ($bundled) {
        $flavor = ''
        $config = Get-Content -Raw -LiteralPath 'bin\Release\net10.0-windows\win-x64\KeepCodexForCode.runtimeconfig.json' | ConvertFrom-Json
        if (!$config.runtimeOptions.includedFrameworks) { throw 'Publish standalone last to collect the runtime licenses.' }
        $cache = (Get-Content -Raw -LiteralPath 'obj\project.assets.json' | ConvertFrom-Json -AsHashtable).project.restore.packagesPath
        $notices = Join-Path $out 'licenses'
        New-Item -ItemType Directory -Force -Path $notices | Out-Null
        foreach ($framework in $config.runtimeOptions.includedFrameworks) {
            $package = $framework.name.ToLowerInvariant() + '.runtime.win-x64'
            $path = Join-Path $cache $package $framework.version
            $licenseFiles = Get-ChildItem -LiteralPath $path -File | Where-Object { $_.Name -match '^(LICENSE(\.TXT)?|THIRD-PARTY-NOTICES\.TXT)$' }
            if (!$licenseFiles) { throw "Missing runtime license for $package" }
            foreach ($source in $licenseFiles) {
                $name = $framework.name + '-' + $source.Name
                $target = Join-Path $notices $name
                Copy-Item -LiteralPath $source.FullName -Destination $target
                $include += $target
            }
        }
    }
    $zip = Join-Path $dist "KeepCodexForCode-$version-win-x64$flavor.zip"
    Compress-Archive -LiteralPath $include -DestinationPath $zip -Force
    $archives += $zip
}
$lines = foreach ($zip in $archives) {
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $([IO.Path]::GetFileName($zip))"
}
$lines | Set-Content -LiteralPath (Join-Path $dist 'SHA256SUMS.txt') -Encoding ascii
$lines
