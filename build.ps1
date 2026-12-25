$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fw "csc.exe"
$wpf = Join-Path $fw "WPF"

if (-not (Test-Path $csc)) {
    Write-Error "C# compiler not found: $csc"
    exit 1
}

Write-Host "[ZenizApp] Compiling ZenizApp.exe..." -ForegroundColor Cyan

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/codepage:65001",
    "/utf8output",
    "/out:$root\ZenizApp.exe",
    "/win32icon:$root\assets\app.ico",
    "/win32manifest:$root\app.manifest",
    "/r:$fw\Microsoft.CSharp.dll",
    "/r:$fw\System.dll",
    "/r:$fw\System.Core.dll",
    "/r:$fw\System.Data.dll",
    "/r:$fw\System.Drawing.dll",
    "/r:$fw\System.Management.dll",
    "/r:$fw\System.Net.Http.dll",
    "/r:$fw\System.ServiceProcess.dll",
    "/r:$fw\System.Web.Extensions.dll",
    "/r:$fw\System.Xml.dll",
    "/r:$fw\System.Xaml.dll",
    "/r:$fw\System.IO.Compression.dll",
    "/r:$fw\System.IO.Compression.FileSystem.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\PresentationFramework.dll",
    "/resource:$root\src\Resources\Styles.xaml,ZenizApp.Styles.xaml",
    "/resource:$root\src\Resources\MainWindow.xaml,ZenizApp.MainWindow.xaml",
    "/resource:$root\assets\cursors.zip,ZenizApp.cursors.zip",
    "$root\src\Program.cs",
    "$root\src\Models.cs",
    "$root\src\SystemHelper.cs",
    "$root\src\InstallerEngine.cs",
    "$root\src\AppCatalog.cs",
    "$root\src\BypassManager.cs",
    "$root\src\CustomizationManager.cs",
    "$root\src\TweakManager.cs",
    "$root\src\OptimizerTools.cs",
    "$root\src\ActivationPage.cs",
    "$root\src\MainWindow.cs"
)

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    Write-Host "[ERROR] Build failed with exit code $LASTEXITCODE" -ForegroundColor Red
    exit $LASTEXITCODE
}

$exe = Get-Item (Join-Path $root "ZenizApp.exe")
$kb = [math]::Round($exe.Length / 1KB, 1)
Write-Host "[OK] Built $($exe.FullName) ($kb KB)" -ForegroundColor Green
