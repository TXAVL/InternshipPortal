@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

set "BRANCH=feature/dashboard-stat-card-links"
set "COMMIT_MSG=feat(dashboard): Chuyen huong khi bam 4 the thong ke tren trang Tong quan"
set "PR_TITLE=feat(dashboard): Bam 4 the thong ke tren Tong quan chuyen thang toi trang tuong ung"
set "PR_BODY=## Thay doi\n\n- Chuyen 4 the thong ke tren Dashboard (Doanh nghiep, Tin tuyen dung, Ho so ung tuyen, Ty le co noi thuc tap) thanh lien ket dieu huong truc tiep toi /Company, /Job, /Application va /Application?status=Accepted\n- Them hieu ung hover va mui ten chi dan cho the thong ke trong site.css\n- Bo sung kiem tra duong dan trong SettingsDashboardTests"

echo ===================================================
echo [1/4] Kiem tra va Build du an (Release)...
echo ===================================================
dotnet build InternshipPortal.Web/InternshipPortal.Web.csproj --configuration Release
if %ERRORLEVEL% neq 0 (
    echo.
    echo [ERROR] Build that bai! Vui long kiem tra va sua loi truoc khi submit.
    exit /b %ERRORLEVEL%
)
echo [OK] Build Release thanh cong!

:: Dam bao git co the goi duoc neu chua co trong PATH
where git >nul 2>nul
if %ERRORLEVEL% neq 0 (
    if exist "C:\Program Files\Git\cmd\git.exe" (
        set "PATH=%PATH%;C:\Program Files\Git\cmd"
    ) else if exist "C:\Program Files (x86)\Git\cmd\git.exe" (
        set "PATH=%PATH%;C:\Program Files (x86)\Git\cmd"
    ) else if exist "%LOCALAPPDATA%\Programs\Git\cmd\git.exe" (
        set "PATH=%PATH%;%LOCALAPPDATA%\Programs\Git\cmd"
    )
)

:: Khoi tao git neu chua co
git rev-parse --is-inside-work-tree >nul 2>nul
if %ERRORLEVEL% neq 0 (
    echo [INFO] Khoi tao Git repository...
    git init -b main
)

echo.
echo ===================================================
echo [2/4] Chuyen / tao nhanh %BRANCH%...
echo ===================================================
git checkout -B %BRANCH%
if %ERRORLEVEL% neq 0 (
    echo [ERROR] Khong the tao/chuyen nhanh %BRANCH%!
    exit /b %ERRORLEVEL%
)

echo.
echo ===================================================
echo [3/4] Commit ma nguon...
echo ===================================================
git add InternshipPortal.Web/Views/Dashboard/Index.cshtml InternshipPortal.Web/wwwroot/css/site.css InternshipPortal.Tests/SettingsDashboardTests.cs submit-pr.py submit-pr.ps1 submit-work-dashboard-links.bat
git diff --cached --quiet
if !ERRORLEVEL! neq 0 (
    git commit -m "%COMMIT_MSG%"
    if !ERRORLEVEL! neq 0 (
        echo [ERROR] Commit that bai.
        exit /b !ERRORLEVEL!
    )
    echo [OK] Da commit code vao nhanh %BRANCH%.
) else (
    echo [INFO] Khong co thay doi moi de commit, giu nguyen commit hien tai tren nhanh %BRANCH%.
)

echo.
echo ===================================================
echo [4/4] Uy quyen GitHub ^& Tu dong tao Pull Request...
echo ===================================================

:: Tim trinh thong dich Python tren may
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

if defined PYTHON_EXE (
    "%PYTHON_EXE%" submit-pr.py %BRANCH%
    if !ERRORLEVEL! neq 0 exit /b !ERRORLEVEL!
) else (
    where powershell >nul 2>nul
    if !ERRORLEVEL! equ 0 (
        powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0submit-pr.ps1" "%BRANCH%"
        if !ERRORLEVEL! neq 0 exit /b !ERRORLEVEL!
    ) else (
        echo [THONG BAO] May nay chua cai Python/PowerShell. Chay truc tiep bang Git va mo trinh duyet:
        git push -u origin %BRANCH% --force
        set "REPO_URL="
        for /f "tokens=*" %%i in ('git config --get remote.origin.url 2^>nul') do set "REPO_URL=%%i"
        if defined REPO_URL (
            set "CLEAN_URL=!REPO_URL!"
            set "CLEAN_URL=!CLEAN_URL:git@github.com:=https://github.com/!"
            if "!CLEAN_URL:~-4!"==".git" set "CLEAN_URL=!CLEAN_URL:~0,-4!"
            set "PR_URL=!CLEAN_URL!/compare/main...%BRANCH%?expand=1"
            echo Dang mo link Pull Request: !PR_URL!
            start "" "!PR_URL!"
        )
    )
)

echo.
echo ===================================================
echo [HOAN TAT] Quy trinh hoan thanh!
echo ===================================================
