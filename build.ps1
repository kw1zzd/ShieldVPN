param([switch]$Quick)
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
function Get-PackageArchive($name,$url,$hash){
 if(Test-Path "vendor/$name"){return}
 Invoke-WebRequest $url -OutFile "out/$name.zip"
 if((Get-FileHash "out/$name.zip").Hash -ne $hash){throw 'Checksum mismatch'}
 Expand-Archive "out/$name.zip" "vendor/$name" -Force
}
Get-PackageArchive qr https://api.nuget.org/v3-flatcontainer/zxing.net/0.16.11/zxing.net.0.16.11.nupkg 7D39234D668E558B3D374D18116ED57021D7C0DF482801F1E1DB4F1DB9314EC3
Copy-Item vendor/qr/lib/net48/zxing.dll,ZXing-LICENSE.txt out/ShieldVPN -Force
Copy-Item LICENSE out/ShieldVPN/ShieldVPN-LICENSE.txt -Force
& $csc /nologo /codepage:65001 /define:ICON /out:out/Icon.exe /lib:"$framework\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll Orbit.cs
if($LASTEXITCODE){throw 'Icon compile error'}
& ./out/Icon.exe
if($LASTEXITCODE){throw 'Icon error'}
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /out:out/ShieldVPN/ShieldVPN.exe /lib:"$framework\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.dll,System.Web.Extensions.dll,System.Net.Http.dll,System.Security.dll /win32icon:ShieldVPN.ico /r:System.Drawing.dll,System.Windows.Forms.dll,out/ShieldVPN/zxing.dll Client.cs Profiles.cs Glass.cs Orbit.cs Tools.cs
if($LASTEXITCODE){throw 'Compile error'}
& $csc /nologo /codepage:65001 /out:out/Test.exe /r:System.Web.dll,System.Web.Extensions.dll Profiles.cs Test.cs
if($LASTEXITCODE){throw 'Test compile error'}
& ./out/Test.exe
if($LASTEXITCODE){throw 'Test failed'}
New-Item out/ShieldVPN/portable.flag -ItemType File -Force | Out-Null
& $csc /nologo /codepage:65001 /target:winexe /define:TEST /platform:x64 /out:out/ShieldVPN/Verify.exe /lib:"$framework\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.dll,System.Web.Extensions.dll,System.Net.Http.dll,System.Security.dll /win32icon:ShieldVPN.ico /r:System.Drawing.dll,System.Windows.Forms.dll,out/ShieldVPN/zxing.dll Client.cs Profiles.cs Glass.cs Orbit.cs Tools.cs ServiceTest.cs
if($LASTEXITCODE){throw 'QA compile error'}
$test=Start-Process ./out/ShieldVPN/Verify.exe -ArgumentList '--smoke' -WindowStyle Hidden -Wait -PassThru
if($test.ExitCode){Get-Content out/smoke.log;throw 'Service test failed'}
Write-Output 'UI, QR, email, Telegram and refresh fixtures passed'
& $csc /nologo /out:out/Loopback.exe /r:System.Web.dll,System.Web.Extensions.dll Profiles.cs Loopback.cs
if($LASTEXITCODE){throw 'Loopback compile error'}
if($Quick){return}
$payload='ShieldVPN.exe','sing-box.exe','LICENSE','ShieldVPN-LICENSE.txt','ZXing-LICENSE.txt','zxing.dll','libcronet.dll','portable.flag' | ForEach-Object {"out/ShieldVPN/$_"}
Compress-Archive -LiteralPath $payload -DestinationPath out/ShieldVPN-Portable.zip -Force
Get-PackageArchive inno https://api.nuget.org/v3-flatcontainer/tools.innosetup/6.7.3/tools.innosetup.6.7.3.nupkg F780898E402FF80612CC8D9FCB8C6E02932BD1CB4C900FFDAA31F9341CFB49F4
& ./vendor/inno/tools/ISCC.exe /Q Setup.iss
if($LASTEXITCODE){throw 'Installer compile error'}
