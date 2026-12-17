
@echo off
setlocal

REM ================= DEVTRAY ROOT =================
set "ROOT=%~dp0.."

echo.
echo =====================================
echo       DevTray - Starting Services
echo =====================================
echo.

REM ================= MYSQL =========================
echo Starting MySQL...

start "MySQL" cmd /k ""%ROOT%\bin\mariadb\bin\mysqld.exe" --console --defaults-file="%ROOT%\config\mariadb\my.ini""

timeout /t 5 /nobreak >nul

REM ================= PHP ===========================
echo Starting PHP-CGI...

start "PHP 8.4" cmd /k ""%ROOT%\bin\php\php84\php-cgi.exe" -b 127.0.0.1:9084"

timeout /t 2 /nobreak >nul

REM ================= NGINX =========================
echo Starting Nginx...

start "Nginx" cmd /k ""%ROOT%\bin\nginx\nginx.exe" -p "%ROOT%\bin\nginx" -c "%ROOT%\config\nginx\nginx.conf""

echo.
echo =====================================
echo       ALL SERVICES STARTED
echo =====================================
echo.

pause

endlocal
