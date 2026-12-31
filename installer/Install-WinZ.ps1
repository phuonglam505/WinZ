param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA "Programs\WinZ"),
    [switch]$Silent
)

$ErrorActionPreference = "Stop"
$SourceDir = $PSScriptRoot

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "   Cai dat WinZ Archiver (7-Zip Core)   " -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Thu muc cai dat: $InstallDir"

if (-not (Test-Path (Join-Path $SourceDir "WinZ.exe"))) {
    throw "Khong tim thay WinZ.exe trong $SourceDir. Vui long chay build.ps1 truoc."
}

# 1. Copy application files
New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
Get-ChildItem -Path $SourceDir -Force | ForEach-Object {
    Copy-Item $_.FullName -Destination $InstallDir -Recurse -Force
}
Write-Host "[1/4] Da sao chep chuong trinh, loi 7-Zip va bo Icon." -ForegroundColor Green

$ExePath = Join-Path $InstallDir "WinZ.exe"
$IconPath = Join-Path $InstallDir "Icons\WinZ.ico"
$UninstallBat = Join-Path $InstallDir "Uninstall-WinZ.bat"

# 2. Register file associations, reset icons for all popular archive formats, and refresh Explorer
Write-Host "[2/4] Dang dang ky lien ket file nen va dat lai Icon trong Windows..." -ForegroundColor Cyan
$regProc = Start-Process -FilePath $ExePath -ArgumentList "--register-icons", "--silent" -Wait -PassThru
if ($regProc.ExitCode -ne 0) {
    Write-Warning "Canh bao: Khong the dang ky tu dong mot so dinh dang."
} else {
    Write-Host "      Da dat lai icon cho cac dinh dang: .zip, .rar, .7z, .tar, .gz, .bz2, .xz, .tgz, .iso, .cab, .wim, .zst, .lzma, .arj, .lzh, .dmg, .deb, .rpm" -ForegroundColor Green
}

# 3. Create Desktop & Start Menu shortcuts
Write-Host "[3/4] Dang tao shortcut tren Desktop va Start Menu..." -ForegroundColor Cyan
$WshShell = New-Object -ComObject WScript.Shell

$DesktopShortcut = Join-Path ([Environment]::GetFolderPath("Desktop")) "WinZ.lnk"
$sc = $WshShell.CreateShortcut($DesktopShortcut)
$sc.TargetPath = $ExePath
$sc.WorkingDirectory = $InstallDir
$sc.IconLocation = "$IconPath,0"
$sc.Description = "WinZ Archiver - Nen va giai nen tep tin (7-Zip Engine)"
$sc.Save()

$StartMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "WinZ"
New-Item -ItemType Directory -Path $StartMenuDir -Force | Out-Null
$StartShortcut = Join-Path $StartMenuDir "WinZ.lnk"
$sc2 = $WshShell.CreateShortcut($StartShortcut)
$sc2.TargetPath = $ExePath
$sc2.WorkingDirectory = $InstallDir
$sc2.IconLocation = "$IconPath,0"
$sc2.Description = "WinZ Archiver"
$sc2.Save()

$UninstallShortcut = Join-Path $StartMenuDir "Go cai dat WinZ.lnk"
$sc3 = $WshShell.CreateShortcut($UninstallShortcut)
$sc3.TargetPath = $UninstallBat
$sc3.WorkingDirectory = $InstallDir
$sc3.IconLocation = "$IconPath,0"
$sc3.Save()

# 4. Register in Windows Apps & Features (Add/Remove Programs - HKCU)
Write-Host "[4/4] Dang dang ky WinZ trong Windows Apps & Features..." -ForegroundColor Cyan
$UninstReg = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\WinZ"
New-Item -Path $UninstReg -Force | Out-Null
Set-ItemProperty -Path $UninstReg -Name "DisplayName" -Value "WinZ Archiver"
Set-ItemProperty -Path $UninstReg -Name "DisplayVersion" -Value "1.0.0"
Set-ItemProperty -Path $UninstReg -Name "Publisher" -Value "WinZ Open Source"
Set-ItemProperty -Path $UninstReg -Name "DisplayIcon" -Value $IconPath
Set-ItemProperty -Path $UninstReg -Name "InstallLocation" -Value $InstallDir
Set-ItemProperty -Path $UninstReg -Name "UninstallString" -Value "`"$UninstallBat`""
Set-ItemProperty -Path $UninstReg -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $UninstReg -Name "NoRepair" -Value 1 -Type DWord

Write-Host "`nCai dat WinZ hoan tat! Cac icon tep nen da duoc dat lai." -ForegroundColor Green
if (-not $Silent) {
    Write-Host "Ban co the mo WinZ tu Desktop hoac Start Menu."
}
