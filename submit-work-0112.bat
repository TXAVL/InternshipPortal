@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion
cd /d "%~dp0"

:: ============================================================
::  NOP BAI NGAY 01/12 - chinh giao dien va tao Pull Request
::  1. Build Release   2. Tao nhanh   3. Commit (message tu sinh theo file thay doi)
::  4. Dang nhap GitHub bang ma thiet bi (device code) va tao Pull Request vao main
:: ============================================================
set "BRANCH=feature/ui-01-12"
if not "%~1"=="" set "BRANCH=%~1"

echo ===================================================
echo [1/4] Kiem tra va Build du an (Release)...
echo ===================================================
taskkill /F /IM InternshipPortal.Web.exe >nul 2>nul
dotnet build InternshipPortal.Web/InternshipPortal.Web.csproj --configuration Release
if %ERRORLEVEL% neq 0 (
    echo.
    echo [ERROR] Build that bai! Vui long sua loi truoc khi nop.
    exit /b 1
)
echo [OK] Build Release thanh cong!

:: Dam bao goi duoc git neu chua co trong PATH
where git >nul 2>nul
if %ERRORLEVEL% neq 0 (
    if exist "C:\Program Files\Git\cmd\git.exe" (
        set "PATH=%PATH%;C:\Program Files\Git\cmd"
    ) else if exist "%LOCALAPPDATA%\Programs\Git\cmd\git.exe" (
        set "PATH=%PATH%;%LOCALAPPDATA%\Programs\Git\cmd"
    )
)

:: Tim Python (dung de sinh commit message va tao PR)
set "PYTHON_EXE="
where python >nul 2>nul
if %ERRORLEVEL% equ 0 (
    set "PYTHON_EXE=python"
) else if exist "C:\Program Files\Python314\python.exe" (
    set "PYTHON_EXE=C:\Program Files\Python314\python.exe"
) else if exist "C:\Program Files\Python312\python.exe" (
    set "PYTHON_EXE=C:\Program Files\Python312\python.exe"
) else if exist "%LOCALAPPDATA%\Programs\Python\Python312\python.exe" (
    set "PYTHON_EXE=%LOCALAPPDATA%\Programs\Python\Python312\python.exe"
)

echo.
echo ===================================================
echo [2/4] Chuyen / tao nhanh %BRANCH% (giu nguyen cac file dang sua)...
echo ===================================================
git checkout -B %BRANCH%
if %ERRORLEVEL% neq 0 (
    echo [ERROR] Khong the tao/chuyen nhanh %BRANCH%.
    exit /b 1
)

echo.
echo ===================================================
echo [3/4] Commit ma nguon...
echo ===================================================
git add -A
git diff --cached --quiet
if !ERRORLEVEL! equ 0 (
    echo [INFO] Khong co thay doi moi, dung commit hien tai tren nhanh %BRANCH%.
) else (
    set "MSG_FILE=.git\SUBMIT_MSG"
    if defined PYTHON_EXE (
        "%PYTHON_EXE%" make-commit-msg.py > "!MSG_FILE!"
    ) else (
        > "!MSG_FILE!" echo style^(ui^): cap nhat giao dien ^(01/12^)
    )
    echo Commit message:
    type "!MSG_FILE!"
    git commit -q -F "!MSG_FILE!"
    if !ERRORLEVEL! neq 0 (
        echo [ERROR] Commit that bai.
        exit /b 1
    )
    echo [OK] Da commit vao nhanh %BRANCH%.
)

echo.
echo ===================================================
echo [4/4] Dang nhap GitHub (ma thiet bi) va tao Pull Request...
echo ===================================================
:: Tieu de va noi dung PR lay tu commit moi nhat (submit-pr tu doc)
if defined PYTHON_EXE (
    "%PYTHON_EXE%" submit-pr.py %BRANCH%
    if !ERRORLEVEL! neq 0 exit /b 1
) else (
    for /f "usebackq delims=" %%s in (`git log -1 --format^=%%s`) do set "PR_TITLE=%%s"
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0submit-pr.ps1" "%BRANCH%"
    if !ERRORLEVEL! neq 0 exit /b 1
)

echo.
echo ===================================================
echo [HOAN TAT] Da nop bai! Chu repo se xem va merge Pull Request.
echo ===================================================
endlocal
