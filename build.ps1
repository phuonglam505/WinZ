$ErrorActionPreference = "Stop"

$Root = $PSScriptRoot
$IconsDir = Join-Path $Root "assets\icons"
$DistDir = Join-Path $Root "dist\WinZ"
$PayloadZip = Join-Path $Root "dist\WinZPayload.zip"
$FinalSetupExe = Join-Path $Root "dist\WinZ-Setup.exe"
$RustDir = Join-Path $Root "rust"

Write-Host "=== [1/5] Generating 60 multi-resolution WinZ icons ===" -ForegroundColor Cyan
if (-not (Test-Path (Join-Path $IconsDir "WinZ.ico")) -or (Get-ChildItem "$IconsDir\*.ico").Count -lt 60) {
    dotnet run --project (Join-Path $Root "src\WinZ.IconGen\WinZ.IconGen.csproj") -c Release -- $IconsDir
    if ($LASTEXITCODE -ne 0) { throw "Icon generation failed." }
} else {
    Write-Host "  60 icons already up to date in $IconsDir"
}

Write-Host "`n=== [2/5] Building WinZ.exe (Rust Native Release, LTO, zero .NET) ===" -ForegroundColor Cyan
Push-Location $RustDir
try {
    cargo build --release -p winz-app
    if ($LASTEXITCODE -ne 0) { throw "Rust winz-app build failed." }
} finally { Pop-Location }

Write-Host "`n=== [3/5] Assembling dist\WinZ (WinZ.exe + 7-Zip engine + 60 Icons) ===" -ForegroundColor Cyan
if (Test-Path $DistDir) { Remove-Item $DistDir -Recurse -Force }
New-Item -ItemType Directory -Path (Join-Path $DistDir "7z") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $DistDir "Icons") -Force | Out-Null

Copy-Item (Join-Path $RustDir "target\release\WinZ.exe") -Destination $DistDir -Force
Copy-Item (Join-Path $IconsDir "*.ico") -Destination (Join-Path $DistDir "Icons") -Force

$SevenZipSrc = @("C:\Program Files\7-Zip", "C:\Program Files (x86)\7-Zip") | Where-Object { Test-Path (Join-Path $_ "7z.exe") } | Select-Object -First 1
if ($SevenZipSrc) {
    foreach ($file in @("7z.exe", "7z.dll", "License.txt")) {
        $srcFile = Join-Path $SevenZipSrc $file
        if (Test-Path $srcFile) { Copy-Item $srcFile -Destination (Join-Path $DistDir "7z") -Force }
    }
}

Write-Host "`n=== [4/5] Packing WinZPayload.zip ===" -ForegroundColor Cyan
if (Test-Path $PayloadZip) { Remove-Item $PayloadZip -Force }
Compress-Archive -Path (Join-Path $DistDir "*") -DestinationPath $PayloadZip -CompressionLevel Optimal

Write-Host "`n=== [5/5] Building single-file WinZ-Setup.exe (Rust Native, zero .NET) ===" -ForegroundColor Cyan
Push-Location $RustDir
try {
    cargo build --release -p winz-setup
    if ($LASTEXITCODE -ne 0) { throw "Rust winz-setup build failed." }
} finally { Pop-Location }

Copy-Item (Join-Path $RustDir "target\release\WinZ-Setup.exe") -Destination $FinalSetupExe -Force
Remove-Item $PayloadZip -Force

$appSizeMB = [Math]::Round((Get-Item (Join-Path $DistDir "WinZ.exe")).Length / 1MB, 2)
$setupSizeMB = [Math]::Round((Get-Item $FinalSetupExe).Length / 1MB, 2)
Write-Host "`nRust Native Build completed successfully!" -ForegroundColor Green
Write-Host "  Portable App : $DistDir\WinZ.exe ($appSizeMB MB, zero .NET runtime!)"
Write-Host "  Installer EXE: $FinalSetupExe ($setupSizeMB MB, zero .NET runtime!)"
