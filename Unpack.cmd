@echo off
setlocal
cd /d "%~dp0"
if exist "ShieldVPN\ShieldVPN.exe" (
  echo ShieldVPN is already unpacked.
  exit /b 0
)
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $zip='ShieldVPN-Portable.zip'; $f=[IO.File]::Open($zip,[IO.FileMode]::CreateNew); try{foreach($i in 1..3){$s=[IO.File]::OpenRead(('ShieldVPN.zip.00'+$i));try{$s.CopyTo($f)}finally{$s.Dispose()}}}finally{$f.Dispose()}; $hash=[Security.Cryptography.SHA256]::Create();$inputFile=[IO.File]::OpenRead($zip);try{$actual=[BitConverter]::ToString($hash.ComputeHash($inputFile)).Replace('-','')}finally{$inputFile.Dispose();$hash.Dispose()}; if($actual -ne 'ea435b9d5de4024aec79a620ea902f2a0956178bce75b6eb13369c2f19fd57ca'){throw 'Checksum mismatch'}; Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::ExtractToDirectory($zip,'ShieldVPN')"
if errorlevel 1 (
  echo Could not unpack. Check the files or extract ShieldVPN.zip.001 with 7-Zip.
  pause
  exit /b 1
)
echo Done. Open ShieldVPN\ShieldVPN.exe
pause
