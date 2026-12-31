$ErrorActionPreference = "Stop"

$Root = $PSScriptRoot
$IconsDir = Join-Path $Root "assets\icons"
$DistDir = Join-Path $Root "dist\WinZ"
$PayloadZip = Join-Path $Root "dist\WinZPayload.zip"
$SetupOutDir = Join-Path $Root "dist\setup_build"
$FinalSetupExe = Join-Path $Root "dist\WinZ-Setup.exe"

Write-Host "=== [1/6] Generating multi-resolution WinZ & format icons ===" -ForegroundColor Cyan
dotnet run --project (Join-Path $Root "src\WinZ.IconGen\WinZ.IconGen.csproj") -c Release -- $IconsDir
if ($LASTEXITCODE -ne 0) { throw "Icon generation failed." }

Write-Host "`n=== [2/6] Building & publishing WinZ v2 (WPF .NET 9 Fluent, Release) ===" -ForegroundColor Cyan
if (Test-Path $DistDir) { Remove-Item $DistDir -Recurse -Force }
dotnet publish (Join-Path $Root "src\WinZ.App\WinZ.App.csproj") -c Release -o $DistDir
if ($LASTEXITCODE -ne 0) { throw "WinZ build failed." }

Write-Host "`n=== [3/6] Bundling open-source 7-Zip engine ===" -ForegroundColor Cyan
$SevenZipOut = Join-Path $DistDir "7z"
New-Item -ItemType Directory -Path $SevenZipOut -Force | Out-Null

$SevenZipCandidates = @("C:\Program Files\7-Zip", "C:\Program Files (x86)\7-Zip")
$SevenZipSrc = $SevenZipCandidates | Where-Object { Test-Path (Join-Path $_ "7z.exe") } | Select-Object -First 1

if ($SevenZipSrc) {
    foreach ($file in @("7z.exe", "7z.dll", "License.txt")) {
        $srcFile = Join-Path $SevenZipSrc $file
        if (Test-Path $srcFile) {
            Copy-Item $srcFile -Destination $SevenZipOut -Force
            Write-Host "  Bundled $file"
        }
    }
}

Write-Host "`n=== [4/6] Copying CLI installer/uninstaller scripts into dist\WinZ ===" -ForegroundColor Cyan
Copy-Item (Join-Path $Root "installer\*") -Destination $DistDir -Force

Write-Host "`n=== [5/6] Packing WinZPayload.zip for single-file installer ===" -ForegroundColor Cyan
if (Test-Path $PayloadZip) { Remove-Item $PayloadZip -Force }
Compress-Archive -Path (Join-Path $DistDir "*") -DestinationPath $PayloadZip -CompressionLevel Optimal

Write-Host "`n=== [6/6] Building single-file graphical installer WinZ-Setup.exe ===" -ForegroundColor Cyan
if (Test-Path $SetupOutDir) { Remove-Item $SetupOutDir -Recurse -Force }
dotnet publish (Join-Path $Root "src\WinZ.Setup\WinZ.Setup.csproj") -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o $SetupOutDir
if ($LASTEXITCODE -ne 0) { throw "WinZ-Setup build failed." }

Copy-Item (Join-Path $SetupOutDir "WinZ-Setup.exe") -Destination $FinalSetupExe -Force
Remove-Item $SetupOutDir -Recurse -Force
Remove-Item $PayloadZip -Force

$setupSizeMB = [Math]::Round((Get-Item $FinalSetupExe).Length / 1MB, 2)
Write-Host "`nBuild completed successfully!" -ForegroundColor Green
Write-Host "  Portable App : $DistDir\WinZ.exe"
Write-Host "  Installer EXE: $FinalSetupExe ($setupSizeMB MB)"
