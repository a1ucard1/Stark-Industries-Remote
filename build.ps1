$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$compiler="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if(!(Test-Path client.msi)){Invoke-WebRequest https://github.com/rustdesk/rustdesk/releases/download/1.5.5/rustdesk-1.5.5-x86_64.msi -OutFile client.msi}
if((Get-FileHash client.msi).Hash -ne 'ce62a2b8a9071c295eb7a8661854005caeca502a27d99fee377ebc5e775efa8b'){throw "Unexpected MSI"}
& $compiler /nologo Mark.cs
if($LASTEXITCODE){throw "Icon compilation failed"}
.\Mark.exe
if($LASTEXITCODE){throw "Icon creation failed"}
if(!(Test-Path dist)){New-Item -ItemType Directory dist}
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:Stark.ico /resource:Stark.ico /resource:Stark.png /resource:RustDesk-LICENCE.txt /resource:client.msi /reference:System.ServiceProcess.dll /out:dist\StarkRemote-Setup-x64.exe /reference:System.Web.Extensions.dll Setup.cs Update.cs Interface.cs Design.cs Artwork.cs
if($LASTEXITCODE){throw "Setup compilation failed"}
Get-FileHash dist\StarkRemote-Setup-x64.exe
& $compiler /nologo /platform:x64 Verify.cs
if($LASTEXITCODE){throw "Verification compilation failed"}
.\Verify.exe
if($LASTEXITCODE){throw "Verification failed"}
(Get-FileHash dist\StarkRemote-Setup-x64.exe).Hash+"  StarkRemote-Setup-x64.exe" | Set-Content -Encoding ascii dist\SHA256.txt
