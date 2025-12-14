@echo off
echo Kompiliere PHPBB2PDF...
dotnet build -c Release
echo.
echo Fertig! Die EXE befindet sich in:
echo bin\Release\net48\PHPBB2PDF.exe
echo.
pause
