$ErrorActionPreference = "Stop"

$Version = "5.1.0"
$Root = $PSScriptRoot
$IconsDir = Join-Path $Root "assets\icons"
$DistDir = Join-Path $Root "dist\WinZ"
$PayloadZip = Join-Path $Root "dist\WinZPayload.zip"
$PortableZip = Join-Path $Root "dist\WinZ-v$Version-Portable.zip"
$FinalSetupExe = Join-Path $Root "dist\WinZ-Setup.exe"
$ShaFile = Join-Path $Root "dist\SHA256SUMS.txt"
$CppDir = Join-Path $Root "cpp"
$ObjDir = Join-Path $Root "cpp\obj"
$DepsInc = Join-Path $Root "cpp\deps\install\include"
$DepsLib = Join-Path $Root "cpp\deps\install\lib"

New-Item -ItemType Directory -Path $ObjDir -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $Root "dist") -Force | Out-Null

# Ensure static libarchive + codecs (zlib, liblzma, zstd) are built
if (-not (Test-Path (Join-Path $DepsLib "archive.lib"))) {
    Write-Host "libarchive not built yet; running scripts\build-libarchive.ps1..." -ForegroundColor Yellow
    powershell -ExecutionPolicy Bypass -File (Join-Path $Root "scripts\build-libarchive.ps1")
    if ($LASTEXITCODE -ne 0) { throw "libarchive dependency build failed." }
}

# Locate MSVC vcvars64.bat
$vcvars = "C:\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if (-not (Test-Path $vcvars)) {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $vsPath = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
        $vcvars = Join-Path $vsPath "VC\Auxiliary\Build\vcvars64.bat"
    }
}
if (-not (Test-Path $vcvars)) { throw "MSVC vcvars64.bat not found!" }

Write-Host "=== [1/5] Checking 60 multi-resolution WinZ icons ===" -ForegroundColor Cyan
if (-not (Test-Path (Join-Path $IconsDir "WinZ.ico")) -or (Get-ChildItem "$IconsDir\*.ico").Count -lt 60) {
    dotnet run --project (Join-Path $Root "src\WinZ.IconGen\WinZ.IconGen.csproj") -c Release -- $IconsDir
    if ($LASTEXITCODE -ne 0) { throw "Icon generation failed." }
} else {
    Write-Host "  60 icons ready."
}

Write-Host "`n=== [2/5] Compiling WinZ.exe (Pure C++20 Win32 + Static libarchive) ===" -ForegroundColor Cyan
$libs = "`"$DepsLib\archive.lib`" `"$DepsLib\zlibstatic.lib`" `"$DepsLib\lzma.lib`" `"$DepsLib\zstd_static.lib`" bcrypt.lib"
$cmdApp = "call `"$vcvars`" >nul && rc /nologo /fo `"$ObjDir\winz.res`" `"$CppDir\res\winz.rc`" && cl /nologo /utf-8 /std:c++20 /O2 /MT /EHsc /W3 /I`"$DepsInc`" /Fe:`"$ObjDir\WinZ.exe`" /Fo:`"$ObjDir\\`" `"$CppDir\src\main.cpp`" `"$ObjDir\winz.res`" $libs /link /SUBSYSTEM:WINDOWS /DYNAMICBASE /NXCOMPAT /HIGHENTROPYVA /MANIFEST:NO"
cmd /c $cmdApp
if ($LASTEXITCODE -ne 0) { throw "C++ WinZ.exe build failed." }

Write-Host "`n=== [3/5] Assembling dist\WinZ (Zero external EXE/DLL — WinZ.exe + 60 Icons) ===" -ForegroundColor Cyan
if (Test-Path $DistDir) { Remove-Item $DistDir -Recurse -Force }
New-Item -ItemType Directory -Path (Join-Path $DistDir "Icons") -Force | Out-Null

Copy-Item (Join-Path $ObjDir "WinZ.exe") -Destination $DistDir -Force
Copy-Item (Join-Path $IconsDir "*.ico") -Destination (Join-Path $DistDir "Icons") -Force

Write-Host "`n=== [4/5] Packing Portable ZIP & Installer Payload ===" -ForegroundColor Cyan
if (Test-Path $PayloadZip) { Remove-Item $PayloadZip -Force }
if (Test-Path $PortableZip) { Remove-Item $PortableZip -Force }
Compress-Archive -Path (Join-Path $DistDir "*") -DestinationPath $PayloadZip -CompressionLevel Optimal
Copy-Item $PayloadZip -Destination $PortableZip -Force

Write-Host "`n=== [5/5] Compiling clean WinZ-Setup.exe (Zero shell spawns + VERSIONINFO) ===" -ForegroundColor Cyan
$cmdSetup = "call `"$vcvars`" >nul && rc /nologo /fo `"$ObjDir\setup.res`" `"$CppDir\res\setup.rc`" && cl /nologo /utf-8 /std:c++20 /O2 /MT /EHsc /W3 /Fe:`"$FinalSetupExe`" /Fo:`"$ObjDir\\`" `"$CppDir\src\setup_main.cpp`" `"$ObjDir\setup.res`" /link /SUBSYSTEM:WINDOWS /DYNAMICBASE /NXCOMPAT /HIGHENTROPYVA /MANIFEST:NO"
cmd /c $cmdSetup
if ($LASTEXITCODE -ne 0) { throw "C++ WinZ-Setup.exe build failed." }

Remove-Item $PayloadZip -Force

$h1 = (Get-FileHash $FinalSetupExe -Algorithm SHA256).Hash.ToLower()
$h2 = (Get-FileHash $PortableZip -Algorithm SHA256).Hash.ToLower()
$h3 = (Get-FileHash (Join-Path $DistDir "WinZ.exe") -Algorithm SHA256).Hash.ToLower()
@(
    "$h1  WinZ-Setup.exe"
    "$h2  WinZ-v$Version-Portable.zip"
    "$h3  WinZ.exe"
) | Set-Content -Path $ShaFile -Encoding ASCII

$appSizeMB = [Math]::Round((Get-Item (Join-Path $DistDir "WinZ.exe")).Length / 1MB, 2)
$setupSizeMB = [Math]::Round((Get-Item $FinalSetupExe).Length / 1MB, 2)
$zipSizeMB = [Math]::Round((Get-Item $PortableZip).Length / 1MB, 2)
Write-Host "`nPure C++20 Win32 + libarchive Build v$Version completed successfully!" -ForegroundColor Green
Write-Host "  Self-contained App : $DistDir\WinZ.exe ($appSizeMB MB — zero external EXE/DLL!)"
Write-Host "  Portable ZIP       : $PortableZip ($zipSizeMB MB)"
Write-Host "  Installer EXE      : $FinalSetupExe ($setupSizeMB MB)"
Write-Host "  SHA256SUMS         : $ShaFile"
