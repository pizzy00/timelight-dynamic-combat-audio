# Run the 1.4.1 diagnostic fixture against the stock 0.46.2 Windows assemblies (or any -GameDir override).
# Simulates host inputs and checks production code in a temporary process.
[CmdletBinding()]
param(
    [string]$GameDir = ''
)

$ErrorActionPreference = 'Stop'
if (-not $GameDir) {
    $GameDir = Join-Path $PSScriptRoot '..\..\timelight-mod-studio\meitou-0.46.2-win-x64\Meitou-0.46.2-win-x64'
}
$game = (Resolve-Path -LiteralPath $GameDir).Path
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$version = (Get-Item -LiteralPath (Join-Path $game 'MeitouClient.dll')).VersionInfo.ProductVersion
if ($version -notmatch '^0\.(43\.3|45\.\d+|46\.\d+)(\+|$)') { throw "Expected verified MeitouClient 0.43.3/0.45.x/0.46.x, found $version" }

$sdk = dotnet --list-sdks | Where-Object { $_ -match '^9\.\d+\.\d+ \[' } | Select-Object -Last 1
if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw 'Install the .NET 9 SDK for the C# compiler.' }
$compiler = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$source = Join-Path $root 'src'
$project = [xml](Get-Content -LiteralPath (Join-Path $root 'TimeLightDynamicCombatAudio.csproj') -Raw)
$refs = @($project.SelectNodes('//Reference') | ForEach-Object { "/r:$($_.Include).dll" })
$refs += '/r:System.Reflection.Emit.dll'

$base = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path
$name = 'DCA-offline-' + [Guid]::NewGuid().ToString('N')
$temp = (New-Item -Path (Join-Path $base $name) -ItemType Directory).FullName
$previousTiering = $env:DOTNET_TieredCompilation
Push-Location -LiteralPath $temp
try {
    # Meitou ships its own runtime. No assemblies are installed in the project.
    Get-ChildItem -LiteralPath $game -Filter '*.dll' -File | Copy-Item -Destination $temp
    Copy-Item -LiteralPath (Join-Path $game 'MeitouClient.runtimeconfig.json') -Destination .\Probe.runtimeconfig.json
    Get-ChildItem -LiteralPath $source -Filter '*.cs' -File | Copy-Item -Destination $temp
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'RuntimeAudit.csx') -Destination .\Probe.cs
    $files = @(Get-ChildItem -LiteralPath $temp -Filter '*.cs' -Name)
    dotnet $compiler -nologo -noconfig -nostdlib -langversion:13 -target:exe -optimize+ -out:Probe.dll @refs @files
    if ($LASTEXITCODE) { throw 'Could not compile the diagnostic fixture.' }
    $env:DOTNET_TieredCompilation = '0'
    dotnet .\Probe.dll
    if ($LASTEXITCODE) { throw 'The diagnostic fixture did not complete.' }
    Write-Output "`nPreset differences (C# value, WebGUI value)"
    $guiCheck = @'
import json, pathlib, runpy, sys
gui = runpy.run_path(sys.argv[1])
for name, web in gui["PRESETS"].items():
    native = json.loads(pathlib.Path(name + ".json").read_text(encoding="utf-8"))
    keys = sorted(native.keys() | web.keys())
    diff = {k: (native.get(k), web.get(k)) for k in keys if native.get(k) != web.get(k)}
    print(name, diff)
    if diff: raise SystemExit(1)
'@
    $guiCheck | python -B - (Join-Path $root 'webgui\audio_webgui.py')
    if ($LASTEXITCODE) { throw 'The preset comparison failed.' }
}
finally {
    $env:DOTNET_TieredCompilation = $previousTiering
    Pop-Location
    $resolved = (Resolve-Path -LiteralPath $temp).Path
    if ($resolved -eq (Join-Path $base $name) -and $name -match '^DCA-offline-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
