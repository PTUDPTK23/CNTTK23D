@echo off
setlocal
cd /d "%~dp0"
title KTTX2 - De 05 - Client
if not defined RABBITMQ_PORT (
    for /f "tokens=2 delims=:" %%P in ('docker port kttx2-rabbitmq-1 5672/tcp 2^>nul') do if "%%P"=="5673" set "RABBITMQ_PORT=5673"
)
if not defined RABBITMQ_PORT set "RABBITMQ_PORT=5672"
echo Dang bien dich KTTX2...
dotnet build KTTX2.slnx -m:1 --nologo -v:q > "%TEMP%\KTTX2-build.log" 2>&1
if errorlevel 1 (
    echo Bien dich that bai. Xem KTTX2-build.log trong thu muc TEMP.
    pause
    exit /b 1
)
start "KTTX2 - Worker" cmd /c "dotnet Worker\bin\Debug\net10.0\Worker.dll"
start "KTTX2 - Server" cmd /c "dotnet Server\bin\Debug\net10.0\Server.dll"
cls
echo Cho Server san sang roi nhap thong tin phieu.
:order
dotnet Client\bin\Debug\net10.0\Client.dll
echo.
choice /C YN /M "Dat them phieu (Y/N)"
if not errorlevel 2 goto order
echo Dung Server va Worker bang Ctrl+C trong tung cua so.
pause
