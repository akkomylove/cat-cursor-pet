# 一键从源码构建 Cat Cursor 桌面小猫（无需安装 Visual Studio，使用 Windows 自带 .NET Framework 编译器）
# 用法：在 PowerShell 中运行  .\build.ps1

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$desktop = Join-Path $root "desktop"
$srcDir = Join-Path $desktop "src"
$instSrcDir = Join-Path $root "installer_src"

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw "未找到 .NET Framework 4.x csc.exe 编译器" }

Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

Write-Host "1/4 编译 Uninstall.exe ..."
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
    "/win32icon:$instSrcDir\cat.ico" /r:System.dll /r:System.Windows.Forms.dll `
    "/out:$desktop\Uninstall.exe" (Join-Path $instSrcDir "Uninstall.cs") (Join-Path $root "VersionInfo.cs")
if ($LASTEXITCODE -ne 0) { throw "Uninstall.exe 编译失败" }

Write-Host "2/4 编译 CatCursorPet.exe ..."
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
    "/win32icon:$instSrcDir\cat.ico" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    "/out:$desktop\CatCursorPet.exe" `
    (Join-Path $srcDir "Native.cs") (Join-Path $srcDir "PetModels.cs") `
    (Join-Path $srcDir "PetMain.cs") (Join-Path $srcDir "SettingsForm.cs") `
    (Join-Path $srcDir "ActionFx.cs") (Join-Path $srcDir "BioPet.cs") (Join-Path $srcDir "PortalFx.cs") `
    (Join-Path $srcDir "GuideForm.cs") `
    (Join-Path $srcDir "HeadAnchors.cs") (Join-Path $srcDir "PetAudio.cs") (Join-Path $srcDir "PlaygroundControls.cs") `
    (Join-Path $root "VersionInfo.cs")
if ($LASTEXITCODE -ne 0) { throw "CatCursorPet.exe 编译失败" }

Write-Host "3/4 打包安装资源 payload.zip ..."
$stage = Join-Path $env:TEMP ("CatCursorPayload_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $stage -Force | Out-Null
foreach ($fn in @("CatCursorPet.exe", "Uninstall.exe", "使用说明.txt", "启动小猫光标.cmd", "恢复默认鼠标.cmd", "restore-cursor.ps1")) {
    Copy-Item -LiteralPath (Join-Path $desktop $fn) -Destination (Join-Path $stage $fn)
}
Copy-Item -LiteralPath (Join-Path $desktop "frames") -Destination (Join-Path $stage "frames") -Recurse
if (Test-Path (Join-Path $desktop "sounds")) { Copy-Item -LiteralPath (Join-Path $desktop "sounds") -Destination (Join-Path $stage "sounds") -Recurse }
$payloadZip = Join-Path $instSrcDir "payload.zip"
if (Test-Path $payloadZip) { Remove-Item -LiteralPath $payloadZip -Force }
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $payloadZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Remove-Item -LiteralPath $stage -Recurse -Force

Write-Host "4/4 编译单文件安装器 CatCursor_Setup.exe ..."
$res1 = "/resource:$payloadZip,payload.zip"
$res2 = "/resource:$instSrcDir\preview.png,preview.png"
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
    "/win32icon:$instSrcDir\cat.ico" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    $res1 $res2 "/out:$root\CatCursor_Setup.exe" (Join-Path $instSrcDir "Installer.cs") (Join-Path $root "VersionInfo.cs")
if ($LASTEXITCODE -ne 0) { throw "安装器编译失败" }

Write-Host "构建完成：$root\CatCursor_Setup.exe" -ForegroundColor Green

