#!/usr/bin/env bash
# Çalışan gerçek uygulamanın ekran görüntüleri (PRJ-0004 T33). YAPAY veri, sanal para, dış veri kaynağına bağlanmaz.
# Önkoşul: ops/ci/test-veritabani-kur.sh bitsoto_ekran_test, Release derleme, PG* ortam değişkenleri. Kullanım: calistir.sh <çıktı klasörü>
set -euo pipefail
KOK="$(cd "$(dirname "$0")/../.." && pwd)"
CIKTI="$(mkdir -p "$1" && cd "$1" && pwd)"
export ConnectionStrings__BitsOto="Host=${PGHOST:-localhost};Database=bitsoto_ekran_test;Username=bitsoto_uygulama"
export ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development GeriTest__YapayVeri=true Veri__Kaynak=yapay
pidler=()
trap 'kill "${pidler[@]}" 2>/dev/null || true' EXIT
cd "$KOK"
for p in "Api --urls http://localhost:5080" "Worker" "Web --launch-profile http"; do
    # shellcheck disable=SC2086
    set -- $p; ad=$1; shift
    if [ "$ad" = Web ]; then dotnet run --no-build -c Release --project "src/BitsOtoTrade.$ad" "$@" > "/tmp/$ad.log" 2>&1 &
    else dotnet run --no-build -c Release --no-launch-profile --project "src/BitsOtoTrade.$ad" -- "$@" > "/tmp/$ad.log" 2>&1 & fi
    pidler+=($!)
done
for u in http://localhost:5080/api/v1/saglik http://localhost:5090/; do
    for _ in $(seq 60); do curl -fs -o /dev/null "$u" && break; sleep 2; done
done
(cd "$KOK/ops/ekran" && node cek.mjs "$CIKTI") || { tail -n 40 /tmp/Api.log /tmp/Worker.log /tmp/Web.log; exit 1; }
