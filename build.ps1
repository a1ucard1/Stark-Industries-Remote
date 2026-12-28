param([switch]$Online)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$compiler="$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
function Get-StarkPackage($local,$name,$digest) {
    if(!(Test-Path -LiteralPath $local)) {
        Invoke-WebRequest "https://github.com/rustdesk/rustdesk/releases/download/1.5.5/$name" -OutFile $local -UseBasicParsing
    }
    if((Get-FileHash -LiteralPath $local).Hash -ne $digest){throw "Unexpected file $local"}
}
Get-StarkPackage 'client.msi' 'rustdesk-1.5.5-x86_64.msi' 'ce62a2b8a9071c295eb7a8661854005caeca502a27d99fee377ebc5e775efa8b'
Get-StarkPackage 'client-x86.exe' 'rustdesk-1.5.5-x86-sciter.exe' 'dca7952826f226cded9840240f47064acfa851dcfaadfb7d34db6cc46617b1d2'
& $compiler /nologo Mark.cs
if($LASTEXITCODE){throw "Icon compilation failed"}
.\Mark.exe
if($LASTEXITCODE){throw "Icon creation failed"}
if(!(Test-Path dist)){New-Item -ItemType Directory dist}
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /win32manifest:launch.manifest /win32icon:Stark.ico /out:StarkRemote.exe Launcher.cs
if($LASTEXITCODE){throw "Desktop launcher compilation failed"}
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /win32manifest:app.manifest /win32icon:Stark.ico /resource:Stark.ico /resource:Stark.png /resource:RussoOne-Regular.ttf /resource:PT_Sans-Web-Regular.ttf /resource:RussoOne-OFL.txt /resource:PTSans-OFL.txt /resource:RustDesk-LICENCE.txt /resource:client.msi /resource:client-x86.exe /resource:StarkRemote.exe /reference:System.ServiceProcess.dll /out:dist\StarkRemote-Setup.exe /reference:System.Web.Extensions.dll Setup.cs Update.cs Interface.cs Design.cs Artwork.cs Compatibility.cs PackageTrust.cs WssProbe.cs
if($LASTEXITCODE){throw "Setup compilation failed"}
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /win32manifest:check.manifest /win32icon:Stark.ico /out:dist\StarkRemote-Verbindungstest.exe Diagnostic.cs WssProbe.cs
if($LASTEXITCODE){throw "Diagnostic compilation failed"}
$checks=@()
if($Online){$checks+='--online'}
$targets=@('x86')
if([Environment]::Is64BitOperatingSystem){$targets+='x64'}
foreach($arch in $targets){
    $verify="Verify-$arch.exe"
    & $compiler /nologo "/platform:$arch" "/out:$verify" /win32manifest:check.manifest Verify.cs CompatibilityTests.cs ProbeTests.cs
    if($LASTEXITCODE){throw "$arch verification compilation failed"}
    & ".\$verify" @checks
    if($LASTEXITCODE){throw "$arch verification failed"}
}
Get-FileHash dist\StarkRemote-Setup.exe,dist\StarkRemote-Verbindungstest.exe | ForEach-Object {$_.Hash+"  "+(Split-Path $_.Path -Leaf)} | Set-Content -Encoding ascii dist\SHA256.txt
Get-Content dist\SHA256.txt
