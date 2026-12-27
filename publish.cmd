@echo off
cd /d "%~dp0"
rem Empty publish\ but keep its settings file: the first-run prompt saves your answers there.
if exist publish (
  for /d %%D in (publish\*) do rmdir /s /q "%%D"
  for %%F in (publish\*) do if /i not "%%~nxF"=="appsettings.Production.json" del /q "%%F"
)
dotnet publish StreamStub.Worker -c Release -r win-x64 --self-contained true -o publish
if errorlevel 1 (
  echo Publish failed.
  exit /b 1
)
if exist StreamStub.Worker\appsettings.Production.json copy /y StreamStub.Worker\appsettings.Production.json publish\ >nul
echo Done. Run publish\StreamStub.Worker.exe
