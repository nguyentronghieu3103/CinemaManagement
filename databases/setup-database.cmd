@echo off
chcp 65001 >nul
echo Dang tao database CinemaManagement tu cac script 01..12...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0setup-database.ps1"
echo.
echo Xong. Ket qua chi tiet trong setup-database.log. Nhan phim bat ky de dong.
pause >nul
