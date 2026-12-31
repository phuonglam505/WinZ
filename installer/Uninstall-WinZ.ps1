param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA "Programs\WinZ")
)

$ErrorActionPreference = "SilentlyContinue"

Write-Host "Dang go cai dat WinZ Archiver..." -ForegroundColor Yellow

$ExePath = Join-Path $InstallDir "WinZ.exe"
if (Test-Path $ExePath) {
    Start-Process -FilePath $ExePath -ArgumentList "--unregister-icons" -Wait | Out-Null
    Write-Host "[1/3] Da go lien ket dinh dang tep nen va lam moi Icon Windows." -ForegroundColor Green
}

# Remove shortcuts
$DesktopShortcut = Join-Path ([Environment]::GetFolderPath("Desktop")) "WinZ.lnk"
if (Test-Path $DesktopShortcut) { Remove-Item $DesktopShortcut -Force }

$StartMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "WinZ"
if (Test-Path $StartMenuDir) { Remove-Item $StartMenuDir -Recurse -Force }
Write-Host "[2/3] Da xoa shortcut tren Desktop va Start Menu." -ForegroundColor Green

# Remove Uninstall entry
Remove-Item -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\WinZ" -Recurse -Force

# Remove install folder (if not currently running inside it, delete directly; otherwise schedule cleanup)
if (Test-Path $InstallDir) {
    Start-Process cmd.exe -ArgumentList "/c timeout /t 2 /nobreak >nul & rmdir /s /q `"$InstallDir`"" -WindowStyle Hidden
}

Write-Host "[3/3] Go cai dat WinZ hoan tat!" -ForegroundColor Green
