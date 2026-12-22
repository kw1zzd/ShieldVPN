$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$framework="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$csc="$framework\csc.exe"
$core="sing-box-1.14.10-windows-amd64"
New-Item -ItemType Directory -Force out, out/ShieldVPN | Out-Null
if(!(Test-Path "vendor/$core/sing-box.exe")){
 Invoke-WebRequest "https://github.com/SagerNet/sing-box/releases/download/v1.14.10/$core.zip" -OutFile out/core.zip
 if((Get-FileHash out/core.zip).Hash -ne 'd7511909646e200c4e37ca518755d9c111d890eb41db7314e88c92c5f8005a77'){throw 'Checksum mismatch'}
 Expand-Archive out/core.zip vendor -Force
}
Copy-Item "vendor/$core/*" out/ShieldVPN -Force
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /out:out/ShieldVPN/ShieldVPN.exe /lib:"$framework\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.dll,System.Web.Extensions.dll,System.Net.Http.dll,System.Security.dll Client.cs Profiles.cs
if($LASTEXITCODE){throw 'Compile error'}
& $csc /nologo /codepage:65001 /out:out/Test.exe /r:System.Web.dll,System.Web.Extensions.dll Profiles.cs Test.cs
if($LASTEXITCODE){throw 'Test compile error'}
& ./out/Test.exe
if($LASTEXITCODE){throw 'Test failed'}
New-Item out/ShieldVPN/portable.flag -ItemType File -Force | Out-Null
Compress-Archive out/ShieldVPN/* out/ShieldVPN-Portable.zip -Force
& $csc /nologo /codepage:65001 /target:winexe /out:out/ShieldVPN-Setup.exe /resource:out/ShieldVPN-Portable.zip,payload /r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,System.Windows.Forms.dll Setup.cs
if($LASTEXITCODE){throw 'Setup compile error'}
