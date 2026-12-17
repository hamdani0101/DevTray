
@echo off
setlocal

REM ================= DEVTRAY ROOT =================
set "ROOT=%~dp0.."

echo.
echo =====================================
echo       DevTray - Stopping Services
echo =====================================
echo.

REM ================= NGINX =========================
echo Stopping Nginx...

"%ROOT%\bin\nginx\nginx.exe" -p "%ROOT%\bin\nginx" -c "%ROOT%\config\nginx\nginx.conf" -s stop

REM ================= PHP-CGI ======================
echo Stopping PHP-CGI...

taskkill /F /IM php-cgi.exe >nul 2>&1

REM ================= MYSQL ========================
echo Stopping MySQL...

taskkill /F /IM mysqld.exe >nul 2>&1

echo.
echo =====================================
echo        ALL SERVICES STOPPED
echo =====================================
echo.

pause

endlocal
