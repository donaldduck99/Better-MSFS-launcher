# Builds "MSFS Flight Launcher Setup.exe" from Setup.cs. See BUILD.txt.
#
# Release builds are deterministic: the same Setup.cs, app.manifest and icon.ico,
# compiled with the same compiler version, give a byte-identical .exe, so anyone
# can rebuild it and compare the SHA-256 with the published one.
#
#   Compiler:   Roslyn csc from the .NET SDK (default SDK 8.0.423), with /deterministic
#   References: the .NET Framework 4.x assemblies already in Windows
#               (%WINDIR%\Microsoft.NET\Framework64\v4.0.30319)
#   No NuGet packages, no downloads, nothing else is needed.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File build.ps1                 (release build into ..\package)
#   powershell -ExecutionPolicy Bypass -File build.ps1 -OutDir C:\x     (build into another folder, e.g. to compare)
#   The file is always named "MSFS Flight Launcher Setup.exe": the name is stored inside the
#   .exe, so a different name would give a different checksum.
#   -Legacy      use the old csc.exe in Windows instead (works without the .NET SDK, NOT reproducible)
#   -Screenshot  developer test build that can save screenshots of the window (never shipped)
param(
    [string]$OutDir,
    [string]$SdkVersion = '8.0.423',
    [switch]$Legacy,
    [switch]$Screenshot
)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw   = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$src  = Join-Path $here 'Setup.cs'
$ico  = Join-Path $here 'icon.ico'
$man  = Join-Path $here 'app.manifest'

foreach ($f in $src, $ico, $man) { if (-not (Test-Path $f)) { throw "Missing $f" } }

if (-not $OutDir) {
    if ($Screenshot) { $OutDir = Join-Path $env:TEMP 'FlightLauncherSetup_test' }
    else { $OutDir = Join-Path (Split-Path $here) 'package' }
}
New-Item -ItemType Directory -Force $OutDir | Out-Null
$Out = Join-Path ([IO.Path]::GetFullPath($OutDir)) 'MSFS Flight Launcher Setup.exe'
$def = if ($Screenshot) { '/define:SCREENSHOT' } else { '/define:RELEASE' }

$common = @('/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/debug-', '/warn:4',
    $def, "/out:$Out", "/win32icon:$ico", "/win32manifest:$man")

if ($Legacy) {
    $csc = "$fw\csc.exe"
    & $csc @common /r:System.Windows.Forms.dll /r:System.Drawing.dll $src
    if ($LASTEXITCODE -ne 0) { throw "Build failed" }
    $compiler = "legacy csc.exe " + (Get-Item $csc).VersionInfo.FileVersion + " (not deterministic)"
} else {
    $dotnet = (Get-Command dotnet.exe -ErrorAction SilentlyContinue).Source
    if (-not $dotnet) { throw "The .NET SDK is not installed. Install .NET SDK $SdkVersion, or use -Legacy (not reproducible)." }
    $cscDll = Join-Path (Split-Path $dotnet) "sdk\$SdkVersion\Roslyn\bincore\csc.dll"
    if (-not (Test-Path $cscDll)) { throw "csc.dll for .NET SDK $SdkVersion not found at $cscDll. Install that SDK version, or pass -SdkVersion (the hash may then differ)." }
    $refs = 'mscorlib.dll', 'System.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll' | ForEach-Object { "/r:$fw\$_" }
    & $dotnet $cscDll @common /deterministic+ /noconfig /nostdlib+ /langversion:5 /filealign:512 /highentropyva+ `
        "/pathmap:$here=src" @refs $src
    if ($LASTEXITCODE -ne 0) { throw "Build failed" }
    $ver = (& $dotnet $cscDll -version | Out-String).Trim()
    $compiler = "Roslyn csc $ver (.NET SDK $SdkVersion), /deterministic"
}

$hash = (Get-FileHash $Out -Algorithm SHA256).Hash
Write-Output "Built     $Out"
Write-Output "Compiler  $compiler"
Write-Output "Framework $((Get-Item "$fw\System.Windows.Forms.dll").VersionInfo.FileVersion) (System.Windows.Forms.dll)"
Write-Output "Inputs    Setup.cs $((Get-FileHash $src).Hash)"
Write-Output "          app.manifest $((Get-FileHash $man).Hash)"
Write-Output "          icon.ico $((Get-FileHash $ico).Hash)"
Write-Output "SHA256    $hash"
