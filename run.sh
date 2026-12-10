#!/usr/bin/env bash
set -e
cd "$(dirname "$0")"

echo "=========================================="
echo "  تشغيل ديمو نظام السنتر"
echo "=========================================="

command -v dotnet >/dev/null 2>&1 || { echo "[x] محتاج .NET 10 SDK"; exit 1; }
command -v npm >/dev/null 2>&1 || { echo "[x] محتاج Node.js 22 LTS"; exit 1; }

if [ ! -d client/node_modules ]; then
  echo "[1/3] تنزيل مكتبات الانجلر..."
  (cd client && npm ci)
fi

echo "[2/3] بناء الواجهة..."
(cd client && npm run build)

echo "[3/3] تشغيل الموقع على http://127.0.0.1:5080"
dotnet run --project src/LessonCentre.Api
