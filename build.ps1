param([switch]$Install, [switch]$Test)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw 'csc.exe from .NET Framework 4.x not found' }

$versionFile = Join-Path $here 'VERSION'
if (-not (Test-Path -LiteralPath $versionFile)) { throw 'VERSION file not found' }
$version = ([System.IO.File]::ReadAllText($versionFile)).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid VERSION: $version" }

$objDir = Join-Path $here 'obj'
if (-not (Test-Path -LiteralPath $objDir)) { New-Item -ItemType Directory -Path $objDir | Out-Null }
$buildVersion = Join-Path $objDir 'BuildVersion.cs'
$vi = @"
using System.Reflection;
[assembly: AssemblyVersion("$version.0")]
[assembly: AssemblyFileVersion("$version.0")]
namespace QuickReminder.Core { public static class BuildInfo { public const string Version = "$version"; } }
"@
[System.IO.File]::WriteAllText($buildVersion, $vi, (New-Object System.Text.UTF8Encoding($false)))

$ico = Join-Path $here 'app.ico'
if (-not (Test-Path -LiteralPath $ico)) {
    Add-Type -AssemblyName System.Drawing
    $bmp = New-Object System.Drawing.Bitmap 32, 32
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $rect = New-Object System.Drawing.Rectangle 0, 0, 32, 32
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 14
    $path.AddArc(0, 0, $d, $d, 180, 90)
    $path.AddArc(32 - $d, 0, $d, $d, 270, 90)
    $path.AddArc(32 - $d, 32 - $d, $d, $d, 0, 90)
    $path.AddArc(0, 32 - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $c1 = [System.Drawing.Color]::FromArgb(255, 79, 70, 229)
    $c2 = [System.Drawing.Color]::FromArgb(255, 124, 58, 237)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, $c1, $c2, 45.0
    $g.FillPath($grad, $path)

    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 3.6
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $pts = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF 8.5, 17.0),
        (New-Object System.Drawing.PointF 13.5, 22.0),
        (New-Object System.Drawing.PointF 23.5, 10.5)
    )
    $g.DrawLines($pen, $pts)
    $g.Dispose()

    $hIcon = $bmp.GetHicon()
    $icon = [System.Drawing.Icon]::FromHandle($hIcon)
    $fs = [System.IO.File]::Create($ico)
    $icon.Save($fs)
    $fs.Close()
    $icon.Dispose()
    $bmp.Dispose()
}

$out = Join-Path $here 'QuickReminder.exe'
$coreFiles = @('TimeParser.cs', 'TaskStore.cs', 'Config.cs', 'Log.cs', 'WebhookNotifier.cs', 'NotificationSink.cs', 'UpgradeBackup.cs', 'BackupManager.cs') |
    ForEach-Object { Join-Path (Join-Path $here 'src\Core') $_ }
$uiFiles = @('Ui.cs', 'TrayHost.cs', 'QuickAddForm.cs', 'ListForm.cs', 'ReminderPopup.cs', 'TaskEditDialog.cs', 'ManageForm.cs') |
    ForEach-Object { Join-Path (Join-Path $here 'src\UI') $_ }
$files = @((Join-Path $here 'src\Program.cs')) + $coreFiles + $uiFiles + $buildVersion

& $csc /nologo /target:winexe /optimize+ /codepage:65001 "/out:$out" "/win32icon:$ico" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $files
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
Write-Host "Built $out (v$version)"

if ($Test) {
    $testOut = Join-Path $objDir 'QuickReminder.Tests.exe'
    $testFiles = @((Join-Path $here 'tests\UnitTests.cs')) + $coreFiles + $buildVersion
    & $csc /nologo /target:exe /optimize+ /codepage:65001 "/out:$testOut" `
        /r:System.dll /r:System.Core.dll $testFiles
    if ($LASTEXITCODE -ne 0) { throw "Test build failed ($LASTEXITCODE)" }
    & $testOut
    if ($LASTEXITCODE -ne 0) { throw "Unit tests failed ($LASTEXITCODE)" }
}

$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $out).Hash.ToLowerInvariant()
$sumFile = Join-Path $here 'SHA256SUMS.txt'
[System.IO.File]::WriteAllText($sumFile, "$hash  QuickReminder.exe`n", (New-Object System.Text.UTF8Encoding($false)))
Write-Host "SHA256 $hash"

if ($Install) {
    $shell = New-Object -ComObject WScript.Shell
    $lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'QuickReminder.lnk'
    $sc = $shell.CreateShortcut($lnk)
    $sc.TargetPath = $out
    $sc.WorkingDirectory = $here
    $sc.IconLocation = "$out,0"
    $sc.Description = 'QuickReminder - quick capture and reminders'
    $sc.Save()
    Write-Host "Start menu shortcut created: $lnk"
    Start-Process -FilePath $out
}
