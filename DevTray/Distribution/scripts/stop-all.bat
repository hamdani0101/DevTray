
@echo off
setlocal

REM ================= DEVTRAY ROOT =================
set "ROOT=%~dp0.."

REM ================= PHP ==========================
echo Stopping PHP...

taskkill /f /im php-cgi.exe >nul 2>&1

REM ================= NGINX ========================
echo Stopping Nginx...

"%ROOT%\bin\nginx\nginx.exe" -p "%ROOT%\bin\nginx" -c "%ROOT%\config\nginx\nginx.conf" -s stop

REM ================= MYSQL ========================
echo Stopping MySQL...

net stop MySQL-Dev

echo.
echo All DevTray services stopped.

endlocal
