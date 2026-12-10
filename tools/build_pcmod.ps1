$ErrorActionPreference = "Stop"

$toolsDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir  = Split-Path -Parent $toolsDir
$managed  = Join-Path $rootDir "dist\TempleRun_Data\Managed"
$origDir  = Join-Path $toolsDir "orig_managed"
$csc35    = "C:\Windows\Microsoft.NET\Framework64\v3.5\csc.exe"
$csc40    = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path (Join-Path $origDir "Assembly-CSharp.dll"))) {
    throw "Missing clean backup in $origDir"
}

Write-Host "[1/5] Restoring clean Assembly-CSharp*.dll from orig_managed..."
Copy-Item (Join-Path $origDir "Assembly-CSharp.dll") (Join-Path $managed "Assembly-CSharp.dll") -Force
Copy-Item (Join-Path $origDir "Assembly-CSharp-firstpass.dll") (Join-Path $managed "Assembly-CSharp-firstpass.dll") -Force

Write-Host "[2/5] Compiling AndroidStubs.dll..."
& $csc35 /nologo /target:library /nostdlib /noconfig /codepage:65001 /utf8output `
    /r:"$managed\mscorlib.dll" `
    /r:"$managed\System.dll" `
    /r:"$managed\UnityEngine.dll" `
    /out:"$managed\AndroidStubs.dll" `
    "$toolsDir\AndroidStubs.cs"
if ($LASTEXITCODE -ne 0) { throw "AndroidStubs compile failed ($LASTEXITCODE)" }

Write-Host "[3/5] Compiling TempleRunPCMod.dll..."
$pcmodSources = Get-ChildItem (Join-Path $toolsDir "pcmod") -Filter "*.cs" | Select-Object -ExpandProperty FullName
& $csc35 /nologo /target:library /nostdlib /noconfig /codepage:65001 /utf8output `
    /r:"$managed\mscorlib.dll" `
    /r:"$managed\System.dll" `
    /r:"$managed\System.Core.dll" `
    /r:"$managed\UnityEngine.dll" `
    /r:"$origDir\Assembly-CSharp.dll" `
    /r:"$origDir\Assembly-CSharp-firstpass.dll" `
    /out:"$managed\TempleRunPCMod.dll" `
    "$toolsDir\TempleRunPCMod.cs" @pcmodSources
if ($LASTEXITCODE -ne 0) { throw "TempleRunPCMod compile failed ($LASTEXITCODE)" }

Write-Host "[4/5] Compiling PatchManaged.exe..."
& $csc40 /nologo /target:exe /codepage:65001 `
    /r:"$toolsDir\Mono.Cecil.dll" `
    /out:"$toolsDir\PatchManaged.exe" `
    "$toolsDir\PatchManaged.cs"
if ($LASTEXITCODE -ne 0) { throw "PatchManaged compile failed ($LASTEXITCODE)" }

Write-Host "[5/5] Injecting IL hooks into Managed assemblies..."
& "$toolsDir\PatchManaged.exe" "$managed"
if ($LASTEXITCODE -ne 0) { throw "PatchManaged execution failed ($LASTEXITCODE)" }

$checkRefs = "C:\Users\Administrator\.gemini\antigravity\brain\8095343c-a8b3-4e9e-a489-7a0389350df4\scratch\CheckRefs.exe"
if (Test-Path $checkRefs) {
    Write-Host "[Verify] Running CheckRefs.exe..."
    & $checkRefs "$managed\UnityEngine.dll" "$managed\Assembly-CSharp.dll" "$managed\Assembly-CSharp-firstpass.dll" "$managed\TempleRunPCMod.dll"
    if ($LASTEXITCODE -ne 0) { throw "CheckRefs failed ($LASTEXITCODE)" }
}

Write-Host "ALL PCMOD BUILD STEPS SUCCEEDED."
