#!/usr/bin/env bash
set -e
cd "$(dirname "$0")"

echo "=========================================="
echo "  تجهيز ملفات النشر على MonsterASP"
echo "=========================================="

if [ ! -d client/node_modules ]; then
  (cd client && npm ci)
fi

(cd client && npm run build)

rm -rf publish
dotnet publish src/LessonCentre.Api -c Release -o publish

echo ""
echo "[ok] الملفات جاهزة في مجلد publish"
echo "     ارفع محتوى المجلد ده نفسه جوه wwwroot على الموقع"
echo "     اضبط ConnectionStrings__Default في لوحة الاستضافة"
