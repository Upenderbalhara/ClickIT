@echo off
REM Needs the .NET 8 SDK (https://dotnet.microsoft.com/download). Output: publish\ClickIT.exe
dotnet publish ClickIT.csproj -c Release -o publish
pause
