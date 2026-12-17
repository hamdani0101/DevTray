
@echo off
setlocal

REM ================= DEVTRAY ROOT =================
set "ROOT=%~dp0.."

set "MYSQL=%ROOT%\bin\mariadb\bin\mysqld.exe"
set "PHP=%ROOT%\bin\php\php84\php-cgi.exe"
set "NGINX=%ROOT%\bin\nginx\nginx.exe"

set "MYSQL_CONFIG=%ROOT%\bin\mariadb\my.ini"
set "NGINX_CONFIG=%ROOT%\bin\nginx\conf\nginx.conf"

echo.
echo =====================================
echo       DevTray - Starting Services
echo =====================================

REM ================= MYSQL =========================
echo.
echo Starting MariaDB...

if exist "%MYSQL%" (
    start "DevTray MySQL" "%MYSQL%" --defaults-file="%MYSQL_CONFIG%" --console
) else (
    echo ERROR: mysqld.exe not found
)

timeout /t 5 /nobreak >nul

REM ================= PHP ===========================
echo.
echo Starting PHP 8.4...

if exist "%PHP%" (
    start "DevTray PHP" "%PHP%" -b 127.0.0.1:9084
) else (
    echo ERROR: php-cgi.exe not found
)

timeout /t 2 /nobreak >nul

REM ================= NGINX =========================
echo.
echo Starting Nginx...

if exist "%NGINX%" (
    if exist "%NGINX_CONFIG%" (
        "%NGINX%" -p "%ROOT%\bin\nginx" -c "%NGINX_CONFIG%" -t

        if errorlevel 1 (
            echo ERROR: Nginx configuration test failed.
        ) else (
            start "DevTray Nginx" "%NGINX%" -p "%ROOT%\bin\nginx" -c "%NGINX_CONFIG%"
        )
    ) else (
        echo ERROR: nginx.conf not found
    )
) else (
    echo ERROR: nginx.exe not found
)

echo.
echo =====================================
echo       STARTUP COMMANDS COMPLETED
echo =====================================

pause
endlocal
