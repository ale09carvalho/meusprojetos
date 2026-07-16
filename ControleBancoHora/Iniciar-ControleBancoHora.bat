@echo off
cd /d "%~dp0"
start "" http://localhost:5273
dotnet run --launch-profile http
