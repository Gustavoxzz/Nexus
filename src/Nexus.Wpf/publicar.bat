@echo off
setlocal
cd /d "%~dp0"
rem Publicacao local de desenvolvimento. Use o ZIP validado do Actions para testes.
dotnet publish Nexus.Wpf.csproj -c Release -r win-x64 --self-contained true -p:DebugType=none
exit /b %errorlevel%
