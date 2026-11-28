$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.Drawing
$bmp=New-Object Drawing.Bitmap 64,64
$g=[Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode='AntiAlias'
$g.Clear([Drawing.Color]::Transparent)
$g.FillEllipse([Drawing.Brushes]::Black,1,1,62,62)
$pen=New-Object Drawing.Pen ([Drawing.Color]::WhiteSmoke),5
$pen.StartCap='Round'
$pen.EndCap='Round'
$g.DrawArc($pen,14,16,25,30,55,260)
$g.DrawArc($pen,25,18,25,30,235,260)
$icon=[Drawing.Icon]::FromHandle($bmp.GetHicon())
$stream=[IO.File]::Create("$PSScriptRoot\hopper.ico")
try{$icon.Save($stream)}finally{$stream.Dispose();$g.Dispose();$bmp.Dispose();$pen.Dispose()}
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:hopper.ico /out:ServerHopper.exe /r:System.Net.Http.dll /r:System.Web.Extensions.dll SoftButton.cs Window.cs State.cs Servers.cs
if($LASTEXITCODE){throw 'Build failed'}
Compress-Archive ServerHopper.exe -DestinationPath ServerHopper-Windows.zip -Force
