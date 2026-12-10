@echo off
setlocal
cd /d "%~dp0"
chcp 65001 >nul
echo ==========================================
echo   تشغيل ديمو نظام السنتر
echo ==========================================

where dotnet >nul 2>nul
if errorlevel 1 (
  echo [x] محتاج .NET 10 SDK: https://dotnet.microsoft.com/download
  exit /b 1
)

where npm >nul 2>nul
if errorlevel 1 (
  echo [x] محتاج Node.js 22 LTS: https://nodejs.org
  exit /b 1
)

if not exist "client\node_modules" (
  echo [1/3] تنزيل مكتبات الانجلر...
  pushd client
  call npm ci
  if errorlevel 1 (popd & exit /b 1)
  popd
)

echo [2/3] بناء الواجهة...
pushd client
call npm run build
if errorlevel 1 (popd & exit /b 1)
popd

echo [3/3] تشغيل الموقع على http://127.0.0.1:5080
dotnet run --project src\LessonCentre.Api
