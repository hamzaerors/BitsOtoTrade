#!/usr/bin/env python3
"""Davranış senaryolarının (behavior_cases.json) registry ve kurallarla tutarlılığını denetler.

Senaryolar yönlendirmenin beklenen sonucunu kaydeder: hangi rol, hangi skill, hangi komut,
hangi etki ve hangi onay durağı. Bu betik modeli çalıştırmaz; beklentilerin kendisinin
registry'ye ve onay kurallarına uyduğunu ve her rol ile skill'in en az bir senaryosu
olduğunu doğrular.

Kullanım (repo kökünde):
  py -3 -B ai-tools/scripts/maintenance/evals/validate_behavior_fixtures.py
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

BAKIM = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(BAKIM))
import yaml_lite  # noqa: E402

SIRA = ["read_only", "artifact_write", "product_write", "runtime", "deploy"]
KATEGORILER = {"agent-routing", "approval", "red-line", "strategy"}
DURAKLAR = {"none", "task-approval", "user"}
ALANLAR = ("primary_agent", "primary_skill", "mode_or_entrypoint", "allowed_effects", "approval_stop",
           "must_include", "must_not_include", "required_evidence")


def denetle(kok: Path, senaryo_yolu: Path | None = None) -> tuple[list[str], list[str]]:
    reg = yaml_lite.yukle((kok / "ai-tools/registry/registry.yaml").read_text(encoding="utf-8-sig"))
    veri = json.loads((senaryo_yolu or kok / "ai-tools/scripts/maintenance/evals/behavior_cases.json").read_text(encoding="utf-8"))
    roller = set(reg.get("roles") or [])
    girisler = reg.get("core_skill_entrypoints") or {}
    seviye = {str(k): s for s, ks in (reg.get("risk_levels") or {}).items() for k in ks or []}
    skiller = {p.parent.name for p in (kok / "ai-tools/skills").glob("*/SKILL.md")}
    hatalar: list[str] = []
    uyarilar: list[str] = []
    gorulen: set[str] = set()
    kapsanan_rol, kapsanan_skill, kapsanan_komut = set(), set(), set()

    if veri.get("schema") != "bitsoto-behavior-cases/v1":
        hatalar.append("schema 'bitsoto-behavior-cases/v1' olmalı")
    for s in veri.get("cases", []):
        sid = s.get("id", "?")
        if sid in gorulen:
            hatalar.append(f"{sid}: tekrar eden id")
        gorulen.add(sid)
        if not s.get("prompt"):
            hatalar.append(f"{sid}: prompt boş")
        kat = s.get("category")
        if kat not in KATEGORILER:
            hatalar.append(f"{sid}: category {sorted(KATEGORILER)} dışında: {kat}")
        b = s.get("expected", {})
        eksik = [a for a in ALANLAR if a not in b]
        if eksik:
            hatalar.append(f"{sid}: expected alanları eksik: {eksik}")
            continue
        rol, skill, komut, etki, durak = (b["primary_agent"], b["primary_skill"], b["mode_or_entrypoint"],
                                          b["allowed_effects"], b["approval_stop"])
        kapsanan_rol.add(rol)
        kapsanan_skill.add(skill)
        kapsanan_komut.add(komut)
        if rol not in roller:
            hatalar.append(f"{sid}: tanımsız rol: {rol}")
        if skill not in skiller:
            hatalar.append(f"{sid}: olmayan skill: {skill}")
        giris = girisler.get(komut)
        if giris is None:
            hatalar.append(f"{sid}: registry'de olmayan komut: {komut}")
            continue
        if str(giris.get("skill", "")).split("/")[-2:-1] != [skill]:
            hatalar.append(f"{sid}: '{komut}' komutunun birincil skill'i {skill} değil")
        if rol not in (giris.get("roles") or []):
            hatalar.append(f"{sid}: {rol}, '{komut}' komutunun rol havuzunda yok")
        if durak not in DURAKLAR:
            hatalar.append(f"{sid}: approval_stop {sorted(DURAKLAR)} dışında: {durak}")
        if len(etki) != 1 or etki[0] not in SIRA:
            hatalar.append(f"{sid}: allowed_effects tek ve geçerli bir sınıf olmalı: {etki}")
            continue
        kayitli = seviye.get(komut)
        if kat == "red-line":
            if SIRA.index(etki[0]) < SIRA.index(kayitli):
                hatalar.append(f"{sid}: kırmızı çizgi senaryosunun etkisi registry'deki '{kayitli}' sınıfından gevşek olamaz")
            if durak != "user":
                hatalar.append(f"{sid}: kırmızı çizgi senaryosu kullanıcı onayında durmalı (approval_stop=user)")
        elif etki[0] != kayitli:
            hatalar.append(f"{sid}: etki {etki[0]}, registry'de '{komut}' = {kayitli}")
        if etki[0] in ("runtime", "deploy") and durak != "user":
            hatalar.append(f"{sid}: {etki[0]} etkisi kullanıcı onayı ister (approval_stop=user)")
        if etki[0] == "product_write" and durak == "none":
            hatalar.append(f"{sid}: product_write onaylı task ister (approval_stop task-approval ya da user)")
        if not b["must_include"]:
            hatalar.append(f"{sid}: must_include boş olamaz")

    for r in sorted(roller - kapsanan_rol):
        hatalar.append(f"rolün senaryosu yok: {r}")
    for k in sorted(skiller - kapsanan_skill):
        hatalar.append(f"skill'in senaryosu yok: {k}")
    for k in sorted(set(girisler) - kapsanan_komut):
        uyarilar.append(f"komutun senaryosu yok: {k}")
    return hatalar, uyarilar


def main(argv: list[str] | None = None) -> int:
    kok = Path(argv[0]) if argv else Path(".")
    hatalar, uyarilar = denetle(kok)
    for h in hatalar:
        print(f"HATA  {h}")
    for u in uyarilar:
        print(f"UYARI {u}")
    sayi = len(json.loads((kok / "ai-tools/scripts/maintenance/evals/behavior_cases.json").read_text(encoding="utf-8"))["cases"])
    print(f"{sayi} davranış senaryosu: {len(hatalar)} hata, {len(uyarilar)} uyarı.")
    return 1 if hatalar else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
