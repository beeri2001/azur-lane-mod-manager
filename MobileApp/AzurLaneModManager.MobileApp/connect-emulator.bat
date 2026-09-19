@echo off
REM Connect MuMu emulator to ADB
REM This script reconnects the MuMu emulator when Visual Studio loses connection

echo Connecting to MuMu emulator on localhost:7555...
echo.

set ADB_PATH=C:\Program Files\Netease\MuMuPlayer\nx_device\15.0\shell\adb.exe

REM Kill ADB server
echo Stopping ADB server...
"%ADB_PATH%" kill-server

REM Wait a moment
timeout /t 1 /nobreak

REM Start ADB server
echo Starting ADB server...
"%ADB_PATH%" start-server

REM Wait a moment
timeout /t 1 /nobreak

REM Connect to emulator
echo Connecting to emulator...
"%ADB_PATH%" connect localhost:7555

REM Wait for connection to establish
timeout /t 2 /nobreak

REM List devices
echo.
echo Connected devices:
echo.
"%ADB_PATH%" devices

echo.
echo Done! The emulator should now appear in Visual Studio.
echo If not, restart Visual Studio.
echo.
pause
