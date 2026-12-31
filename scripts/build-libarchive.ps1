$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot
$DepsDir = Join-Path $Root "cpp\deps"
$SrcDir = Join-Path $DepsDir "src"
$BuildDir = Join-Path $DepsDir "build"
$InstallDir = Join-Path $DepsDir "install"

$Cmake = "C:\BuildTools\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe"
$Ninja = "C:\BuildTools\Common7\IDE\CommonExtensions\Microsoft\CMake\Ninja\ninja.exe"
$Vcvars = "C:\BuildTools\VC\Auxiliary\Build\vcvars64.bat"

New-Item -ItemType Directory -Path $SrcDir, $BuildDir, $InstallDir -Force | Out-Null

function Get-AndExtract($Name, $Url, $ArchiveName) {
    $arc = Join-Path $DepsDir $ArchiveName
    if (-not (Test-Path $arc)) {
        Write-Host "Downloading $Name..." -ForegroundColor Cyan
        Invoke-WebRequest -Uri $Url -OutFile $arc -UseBasicParsing
    }
    $target = Join-Path $SrcDir $Name
    if (-not (Test-Path $target)) {
        New-Item -ItemType Directory -Path $target -Force | Out-Null
        Write-Host "Extracting $Name..." -ForegroundColor Cyan
        tar.exe -xf $arc -C $target --strip-components=1
    }
    return $target
}

$zlibSrc = Get-AndExtract "zlib" "https://github.com/madler/zlib/releases/download/v1.3.1/zlib-1.3.1.tar.gz" "zlib-1.3.1.tar.gz"
$xzSrc   = Get-AndExtract "xz"   "https://github.com/tukaani-project/xz/releases/download/v5.6.3/xz-5.6.3.tar.gz" "xz-5.6.3.tar.gz"
$zstdSrc = Get-AndExtract "zstd" "https://github.com/facebook/zstd/releases/download/v1.5.6/zstd-1.5.6.tar.gz" "zstd-1.5.6.tar.gz"
$laSrc   = Get-AndExtract "libarchive" "https://github.com/libarchive/libarchive/releases/download/v3.7.7/libarchive-3.7.7.tar.gz" "libarchive-3.7.7.tar.gz"

$prefix = $InstallDir -replace '\\', '/'
$ninjaFwd = $Ninja -replace '\\', '/'

function Invoke-CmakeBuild($Name, $SourceDir, $ExtraArgs) {
    Write-Host "`n=== Building $Name (MSVC x64 /MT) ===" -ForegroundColor Green
    $bdir = Join-Path $BuildDir $Name
    if (Test-Path $bdir) { Remove-Item $bdir -Recurse -Force }
    $srcFwd = $SourceDir -replace '\\', '/'
    $bdirFwd = $bdir -replace '\\', '/'
    $cmd = "call `"$Vcvars`" >nul && `"$Cmake`" -G Ninja -DCMAKE_MAKE_PROGRAM=`"$ninjaFwd`" -DCMAKE_BUILD_TYPE=Release -DCMAKE_POLICY_DEFAULT_CMP0091=NEW -DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded -DCMAKE_INSTALL_PREFIX=`"$prefix`" -DCMAKE_PREFIX_PATH=`"$prefix`" $ExtraArgs -S `"$srcFwd`" -B `"$bdirFwd`" && `"$Cmake`" --build `"$bdirFwd`" --target install -j"
    cmd /c $cmd
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $Name" }
}

# 1. zlib (static)
Invoke-CmakeBuild "zlib" $zlibSrc "-DBUILD_SHARED_LIBS=OFF -DZLIB_BUILD_EXAMPLES=OFF"

# 2. xz / liblzma (static)
Invoke-CmakeBuild "xz" $xzSrc "-DBUILD_SHARED_LIBS=OFF -DXZ_TOOL_XZ=OFF -DXZ_TOOL_XZDEC=OFF -DXZ_TOOL_LZMADEC=OFF -DXZ_TOOL_LZMAINFO=OFF -DXZ_TOOL_SCRIPTS=OFF -DXZ_NLS=OFF -DBUILD_TESTING=OFF"

# 3. zstd (static)
Invoke-CmakeBuild "zstd" (Join-Path $zstdSrc "build\cmake") "-DZSTD_BUILD_STATIC=ON -DZSTD_BUILD_SHARED=OFF -DZSTD_BUILD_PROGRAMS=OFF -DZSTD_BUILD_TESTS=OFF -DZSTD_USE_STATIC_RUNTIME=ON"

# 4. libarchive (static, with zlib + liblzma + zstd + Windows bcrypt!)
$zLibFile = "$prefix/lib/zlibstatic.lib"
if (-not (Test-Path $zLibFile)) { $zLibFile = "$prefix/lib/zs.lib" }
$lzmaLib = "$prefix/lib/liblzma.lib"
if (-not (Test-Path $lzmaLib)) { $lzmaLib = "$prefix/lib/lzma.lib" }
$zstdLib = "$prefix/lib/zstd_static.lib"
if (-not (Test-Path $zstdLib)) { $zstdLib = "$prefix/lib/zstd.lib" }

Invoke-CmakeBuild "libarchive" $laSrc "-DBUILD_SHARED_LIBS=OFF -DENABLE_TEST=OFF -DENABLE_TAR=OFF -DENABLE_CPIO=OFF -DENABLE_CAT=OFF -DENABLE_UNZIP=OFF -DENABLE_WERROR=OFF -DENABLE_CNG=ON -DENABLE_OPENSSL=OFF -DENABLE_BZip2=OFF -DENABLE_ICONV=OFF -DENABLE_LIBXML2=OFF -DENABLE_EXPAT=OFF -DENABLE_ZLIB=ON -DZLIB_INCLUDE_DIR=`"$prefix/include`" -DZLIB_LIBRARY=`"$zLibFile`" -DENABLE_LZMA=ON -DLIBLZMA_INCLUDE_DIR=`"$prefix/include`" -DLIBLZMA_LIBRARY=`"$lzmaLib`" -DENABLE_ZSTD=ON -DZSTD_INCLUDE_DIR=`"$prefix/include`" -DZSTD_LIBRARY=`"$zstdLib`""

Write-Host "`n=== libarchive static build complete! ===" -ForegroundColor Green
Get-ChildItem (Join-Path $InstallDir "lib") | Select-Object Name, Length
