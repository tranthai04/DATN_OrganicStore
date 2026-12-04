@echo off
rem ============================================================
rem  Nap co so du lieu organic_chain vao MySQL tren may nay.
rem  Chay 01_schema.sql roi 02_seed.sql (chay lai nhieu lan khong tao trung du lieu).
rem  Cach dung: nhap dup chuot vao file nay roi nhap mat khau root cua MySQL khi duoc hoi.
rem ============================================================
chcp 65001 >nul
cd /d "%~dp0"

set "MYSQL=C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe"
if not exist "%MYSQL%" set "MYSQL=mysql"

(
  type 01_schema.sql
  type 02_seed.sql
) | "%MYSQL%" -u root -p --default-character-set=utf8mb4

if errorlevel 1 (echo Nap du lieu THAT BAI - hay kiem tra lai mat khau.) else (echo Nap du lieu xong. Mat khau cac tai khoan mau: 123456)
pause
