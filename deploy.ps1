param(
    [switch]$TestOnly,
    [string]$SeBin64 = 'C:\Program Files (x86)\Steam\steamapps\common\SpaceEngineers\Bin64',
    [string]$LocalScriptName = 'DUTC Cargo Bars'
)

$ErrorActionPreference = 'Stop'
$repoRoot = $PSScriptRoot
$scriptPath = Join-Path $repoRoot 'Script.cs'
$thumbPath = Join-Path $repoRoot 'thumb.png'
$testRunnerPath = Join-Path $repoRoot 'tests\TestRunner.cs'
$buildDir = Join-Path $repoRoot 'build'

if (-not (Test-Path $SeBin64)) {
    throw "Space Engineers Bin64 folder not found at '$SeBin64'. Pass -SeBin64 <path>."
}

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at '$csc'."
}

$byteLen = (Get-Item $scriptPath).Length
Write-Host "Script.cs size: $byteLen / 100000 bytes ($([math]::Round($byteLen / 1000, 1))%)"
if ($byteLen -ge 100000) {
    throw "Script.cs exceeds Space Engineers' 100,000-byte PB script limit!"
}

New-Item -ItemType Directory -Force -Path $buildDir | Out-Null
$scriptText = Get-Content $scriptPath -Raw

$usings = @"
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using SpaceEngineers.Game.ModAPI.Ingame;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Ingame.Utilities;
using VRage.Game.ObjectBuilders.Definitions;
using VRageMath;
"@

$refs = @(
    "$SeBin64\netstandard.dll",
    "$SeBin64\Sandbox.Common.dll",
    "$SeBin64\Sandbox.Game.dll",
    "$SeBin64\Sandbox.Graphics.dll",
    "$SeBin64\SpaceEngineers.Game.dll",
    "$SeBin64\SpaceEngineers.ObjectBuilders.dll",
    "$SeBin64\VRage.dll",
    "$SeBin64\VRage.Game.dll",
    "$SeBin64\VRage.Library.dll",
    "$SeBin64\VRage.Math.dll",
    "$SeBin64\VRage.Render.dll"
) | ForEach-Object { "/r:$_" }

# 1. Clean PB compile check (/warn:4 /warnaserror)
$wrappedClean = Join-Path $buildDir 'WrappedProgramClean.cs'
$cleanDll = Join-Path $buildDir 'ScriptCheck.dll'
Set-Content -Path $wrappedClean -Value ($usings + "`r`npublic sealed class Program : MyGridProgram {`r`n" + $scriptText + "`r`n}") -Encoding UTF8
& $csc /nologo /target:library "/out:$cleanDll" /warn:4 /warnaserror @refs $wrappedClean
if ($LASTEXITCODE -ne 0) { throw "Clean PB compile check failed (exit $LASTEXITCODE)." }
Write-Host "[OK] Clean PB compile check passed (0 warnings, 0 errors)."

# 2. Run automated test suite
if (Test-Path $testRunnerPath) {
    $wrappedTest = Join-Path $buildDir 'WrappedProgramTest.cs'
    $testHeader = $usings + @"

namespace SePbHarness {
public sealed class Program : MyGridProgram {
public void SetupTestHarness(IMyGridTerminalSystem gts, IMyProgrammableBlock me, IMyGridProgramRuntimeInfo rt, Action<string> echo) {
    GridTerminalSystem = gts; Me = me; Runtime = rt; Echo = echo;
}
"@
    Set-Content -Path $wrappedTest -Value ($testHeader + "`r`n" + $scriptText + "`r`n}`r`n}") -Encoding UTF8
    $testExe = Join-Path $buildDir 'TestRunner.exe'
    & $csc /nologo /target:exe "/out:$testExe" /main:SePbHarness.TestMain @refs $wrappedTest $testRunnerPath
    if ($LASTEXITCODE -ne 0) { throw "Test runner compile failed (exit $LASTEXITCODE)." }

    & $testExe
    if ($LASTEXITCODE -ne 0) { throw "Automated test suite failed (exit $LASTEXITCODE)." }
}

if ($TestOnly) {
    Write-Host "TestOnly specified; skipping deployment."
    exit 0
}

# 3. Deploy ONLY Script.cs and thumb.png to SE local scripts folder (keeps Steam publish folder spotless)
$destDir = Join-Path $env:APPDATA "SpaceEngineers\IngameScripts\local\$LocalScriptName"
New-Item -ItemType Directory -Force -Path $destDir | Out-Null
Copy-Item -Path $scriptPath -Destination (Join-Path $destDir 'Script.cs') -Force
if (Test-Path $thumbPath) {
    Copy-Item -Path $thumbPath -Destination (Join-Path $destDir 'thumb.png') -Force
}
Write-Host "[OK] Deployed Script.cs and thumb.png to: $destDir"
