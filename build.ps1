param([switch]$Install)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw '找不到 .NET Framework 4.x 的 csc.exe' }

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
$files = @('Program.cs', 'TimeParser.cs', 'TaskStore.cs', 'Config.cs', 'Ui.cs', 'TrayHost.cs', 'QuickAddForm.cs', 'ListForm.cs', 'ReminderPopup.cs') |
    ForEach-Object { Join-Path $here $_ }

& $csc /nologo /target:winexe /optimize+ /codepage:65001 "/out:$out" "/win32icon:$ico" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $files
if ($LASTEXITCODE -ne 0) { throw "编译失败 ($LASTEXITCODE)" }
Write-Host "已生成 $out"

if ($Install) {
    $shell = New-Object -ComObject WScript.Shell
    $lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'QuickReminder.lnk'
    $sc = $shell.CreateShortcut($lnk)
    $sc.TargetPath = $out
    $sc.WorkingDirectory = $here
    $sc.IconLocation = "$out,0"
    $sc.Description = '快速记录与提醒'
    $sc.Save()
    Write-Host "已创建开始菜单快捷方式 $lnk"
    Start-Process -FilePath $out
}
