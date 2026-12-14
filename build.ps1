param([string]$Apk)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Path build -Force | Out-Null
& $csc /nologo /target:winexe /platform:x64 /win32icon:Dinbox.ico /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:System.Security.dll /out:build\DinboxLive.exe Player.cs Xtream.cs Live.cs
if ($LASTEXITCODE) { throw 'Dinbox Live compilation failed.' }
if ($Apk) {
    $file = (Resolve-Path -LiteralPath $Apk).Path
    if ((Get-FileHash -LiteralPath $file).Hash -ne '301F8F5A23287A5D40C51F3C3F774768B437CEB307913F0E8F4182A739FDB0B9') {
        throw 'Expected the Dinbox.TV STB 2.6.1 APK.'
    }
    & $csc /nologo /target:winexe /win32icon:Dinbox.ico /out:build\Dinbox.exe /resource:config.ini,config "/resource:$file,app" Dinbox.cs
    if ($LASTEXITCODE) { throw 'Launcher compilation failed.' }
}
