# Windows x64, PowerShell 7, Node.js, npm and 7-Zip
param([switch]$PackageOnly)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location $PSScriptRoot
$version=(Get-Content package.json -Raw|ConvertFrom-Json).version
$release="release/$version"
$cache='../vendor'
New-Item -ItemType Directory -Force $cache,$release | Out-Null
if(!$PackageOnly){
  npm ci --no-fund --no-audit --ignore-scripts
  $archive="$cache/ultima-7.32.0.exe"
  if(!(Test-Path $archive)){
    curl.exe --retry 2 -fsSL -H 'Accept: application/octet-stream' 'https://api.github.com/repos/sliva-name/ultimaVLESS/releases/assets/915146012' -o $archive
  }
  if((Get-FileHash $archive).Hash -ne 'a4573d1c88b328ade0049eb55f218d2c10f67b7a44e1fd86b0fd6bed8dd38441'){throw 'Upstream archive digest mismatch'}
  $stage="$cache/runtime"
  7z e $archive "-o$stage" '$PLUGINSDIR\app-64.7z' -y
  7z x "$stage/app-64.7z" "-o$stage/win" -y
  $runtime="$stage/electron"
  New-Item -ItemType Directory -Force $runtime,"$runtime/resources" |Out-Null
  Get-ChildItem "$stage/win" -Exclude resources,UltimaVLESS.exe,UltimaVLESS_wer.dll |Copy-Item -Destination $runtime -Recurse -Force
  Copy-Item "$stage/win/UltimaVLESS.exe" "$runtime/electron.exe" -Force
  Copy-Item "$stage/win/UltimaVLESS_wer.dll" "$runtime/electron_wer.dll" -Force
  Copy-Item "$stage/win/resources/bin/*" resources/bin -Exclude logo* -Force
  npm run build:shield
  node -e "const b=require('electron-builder'); b.build({targets:b.Platform.WINDOWS.createTarget(['dir'],b.Arch.x64),config:{electronDist:'../vendor/runtime/electron',win:{signAndEditExecutable:false},npmRebuild:false}})"
  node scripts/windows-brand.cjs
}
if(!(Test-Path "$release/win-unpacked/ShieldVPN.exe")){throw 'Missing Windows executable'}
if(!(Test-Path "$cache/inno/tools/ISCC.exe")){
  $pkg="$cache/inno.zip"
  curl.exe -fsSL https://api.nuget.org/v3-flatcontainer/tools.innosetup/6.7.3/tools.innosetup.6.7.3.nupkg -o $pkg
  if((Get-FileHash $pkg).Hash -ne 'F780898E402FF80612CC8D9FCB8C6E02932BD1CB4C900FFDAA31F9341CFB49F4'){throw 'Inno Setup digest mismatch'}
  Expand-Archive $pkg "$cache/inno" -Force
}
& "$cache/inno/tools/ISCC.exe" /Q Setup.iss
Push-Location "$release/win-unpacked"
try{
  $tmp="../portable-$([guid]::NewGuid()).zip"
  7z a -tzip -mx=5 -mmt4 $tmp '*'
  7z t $tmp
  Copy-Item $tmp ../ShieldVPN-Portable.zip -Force
}finally{Pop-Location}
Get-FileHash "$release/ShieldVPN-Portable.zip","$release/ShieldVPN-Setup.exe" | ForEach-Object {$_.Hash.ToLowerInvariant()+'  '+(Split-Path $_.Path -Leaf)}|Set-Content "$release/SHA256SUMS.txt" -Encoding ascii
