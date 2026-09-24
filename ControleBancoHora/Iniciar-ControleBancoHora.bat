@echo off
cd /d "%~dp0"
taskkill /IM ControleBancoHora.exe /F >nul 2>&1
start "" /min powershell -NoProfile -WindowStyle Hidden -Command "for($i=0;$i -lt 120;$i++){try{Invoke-WebRequest http://localhost:5273 -UseBasicParsing -TimeoutSec 2 | Out-Null; Start-Process 'http://localhost:5273'; break}catch{Start-Sleep 1}}"
dotnet run --launch-profile http
