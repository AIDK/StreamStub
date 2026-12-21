@echo off
cd /d "%~dp0"
if exist publish rmdir /s /q publish
dotnet publish StreamStub.Worker -c Release -r win-x64 --self-contained true -o publish
if errorlevel 1 (
  echo Publish failed.
  exit /b 1
)
if exist StreamStub.Worker\appsettings.Production.json copy /y StreamStub.Worker\appsettings.Production.json publish\ >nul
echo Done. Run publish\StreamStub.Worker.exe
