#!/usr/bin/env bash
# GitHub Actions ішінде: build → миграция → қосымшаны іске қосу → Playwright тесттері мен скриншоттар.
# Барлық шығыс tests/ci-log.txt файлына да жазылады (қате болса, себебін көру үшін).
set -uo pipefail
cd "$(dirname "$0")/.."
LOG=tests/ci-log.txt
exec > >(tee "$LOG") 2>&1

echo "== dotnet ef =="
dotnet tool install --global dotnet-ef --version 8.0.11 || true
export PATH="$PATH:$HOME/.dotnet/tools"

echo "== build =="
dotnet build -c Debug || exit 1

echo "== migration =="
if ! ls Migrations/*_StudentAvatarAndSearch.cs >/dev/null 2>&1; then
  dotnet ef migrations add StudentAvatarAndSearch || exit 1
  dotnet build -c Debug || exit 1
fi

echo "== run app =="
# Тест үшін уақытша Admin; құпиясөз әр іске қосылғанда кездейсоқ жасалады және ешқайда сақталмайды
export ADMIN_EMAIL="admin@uniportal.kz"
export ADMIN_PASSWORD="Ci$(openssl rand -hex 6)A1"
export Seed__AdminEmail="$ADMIN_EMAIL" Seed__AdminPassword="$ADMIN_PASSWORD"
export ASPNETCORE_ENVIRONMENT=Development
dotnet run --no-build --no-launch-profile --urls http://localhost:5155 > tests/tmp-app.log 2>&1 &
APP=$!
for i in $(seq 1 60); do curl -s -o /dev/null http://localhost:5155 && break; sleep 1; done

echo "== playwright =="
cd tests
npm init -y >/dev/null 2>&1
npm install --no-audit --no-fund playwright@1 >/dev/null 2>&1
npx playwright install --with-deps chromium >/dev/null 2>&1
APP_URL=http://localhost:5155 node screenshots.mjs
cd ..

kill $APP 2>/dev/null || true
echo "== app log (соңғы 40 жол) =="
tail -n 40 tests/tmp-app.log
rm -f tests/tmp-app.log tests/package.json
