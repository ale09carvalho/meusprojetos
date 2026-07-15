@echo off
cd /d "C:\Users\DOC\Desktop\meusprojetos\ControleBancoHora"
start "" http://localhost:5273
dotnet run --launch-profile http
