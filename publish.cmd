@echo off
setlocal
cd /d "%~dp0"
chcp 65001 >nul
echo ==========================================
echo   تجهيز ملفات النشر على MonsterASP
echo ==========================================

if not exist "client\node_modules" (
  pushd client
  call npm ci
  if errorlevel 1 (popd & exit /b 1)
  popd
)

pushd client
call npm run build
if errorlevel 1 (popd & exit /b 1)
popd

if exist publish rmdir /s /q publish
dotnet publish src\LessonCentre.Api -c Release -o publish
if errorlevel 1 exit /b 1

echo.
echo [ok] الملفات جاهزة في مجلد publish
echo      ارفع محتوى المجلد ده نفسه جوه wwwroot على الموقع
echo      متنساش تاضبط ConnectionStrings__Default في لوحة الاستضافة
