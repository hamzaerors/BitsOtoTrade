#!/usr/bin/env python3
"""ai-tools yapısal validator'ı: fiziksel yapıyı registry ve kurallarla karşılaştırır.

Kullanım (repo kökünde):
  py -3 -B ai-tools/scripts/maintenance/validate_ai_tools.py .
  py -3 -B ai-tools/scripts/maintenance/validate_ai_tools.py . --require-shims   # keşif bağlantısı yoksa hata
  py -3 -B ai-tools/scripts/maintenance/validate_ai_tools.py . --json

Denetimler registry.yaml `validation.checks` listesindekilerle aynı adı taşır. Çıkış 1: en az bir hata.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kb"))

import context_budget  # noqa: E402
import yaml_lite  # noqa: E402
from kb_common import bolum, kimlik, oku, tablo, ust_veri  # noqa: E402

KURAL_ALANLARI = ("source_paths", "id", "scope", "applies_to", "severity", "owner",
                  "last_verified_commit", "last_verified_at", "staleness_policy")
UST_VERI_ALANLARI = ("source_paths", "owner", "last_verified_commit", "last_verified_at", "staleness_policy")
SKILL_ALT_KLASORLERI = {"flows", "references", "scripts"}
AZAMI_AGENTS_SATIR = 100
AZAMI_SKILL_SATIR = 70
SEVIYELER = {"Kritik", "Uyarı", "Bilgi"}


class Denetim:
    def __init__(self, kok: Path, shim_zorunlu: bool) -> None:
        self.kok = kok
        self.ai = kok / "ai-tools"
        self.shim_zorunlu = shim_zorunlu
        self.hatalar: list[tuple[str, str]] = []
        self.uyarilar: list[tuple[str, str]] = []
        self.registry: dict = {}

    def hata(self, kontrol: str, mesaj: str) -> None:
        self.hatalar.append((kontrol, mesaj))

    def uyari(self, kontrol: str, mesaj: str) -> None:
        self.uyarilar.append((kontrol, mesaj))

    def yol(self, goreli: str) -> Path:
        return self.kok / goreli

    # ------------------------------------------------------------------ çalıştır
    def calistir(self) -> None:
        reg = self.ai / "registry" / "registry.yaml"
        if not reg.is_file():
            self.hata("registry", "ai-tools/registry/registry.yaml yok")
            return
        try:
            self.registry = yaml_lite.yukle(oku(reg))
        except yaml_lite.YamlHatasi as e:
            self.hata("registry", f"registry.yaml okunamadı: {e}")
            return

        istenen = set(self.registry.get("validation", {}).get("checks", []))
        denetimler = {
            "frontmatter_required_fields": self.frontmatter_required_fields,
            "skill_name_matches_directory": self.skill_name_matches_directory,
            "every_entrypoint_has_exactly_one_risk_level": self.every_entrypoint_has_exactly_one_risk_level,
            "registry_commands_stay_under_owning_skill": self.registry_commands_stay_under_owning_skill,
            "registry_roles_and_required_skills_exist": self.registry_roles_and_required_skills_exist,
            "markdown_links_exist": self.markdown_links_exist,
            "required_discovery_shim_exists": self.required_discovery_shim_exists,
            "context_budget_regression": self.context_budget_regression,
        }
        for ad in sorted(istenen - set(denetimler)):
            self.hata("registry", f"validation.checks içinde bilinmeyen denetim: {ad}")
        for ad, fonk in denetimler.items():
            if ad in istenen:
                fonk()
            else:
                self.uyari("registry", f"'{ad}' validation.checks listesinde yok; çalıştırılmadı")
        self.yapi_sinirlari()

    # ------------------------------------------------------------------ denetimler
    def frontmatter_required_fields(self) -> None:
        k = "frontmatter_required_fields"
        for skill in sorted((self.ai / "skills").glob("*/SKILL.md")):
            uv = ust_veri(oku(skill)) or {}
            for alan in ("name", "description"):
                if not uv.get(alan):
                    self.hata(k, f"{self._g(skill)}: '{alan}' eksik")
        for kural in sorted((self.ai / "rules").glob("*.md")):
            uv = ust_veri(oku(kural))
            if uv is None:
                self.hata(k, f"{self._g(kural)}: üst veri yok")
                continue
            gerekli = UST_VERI_ALANLARI + ("id",) if kural.name == "INDEX.md" else KURAL_ALANLARI
            for alan in gerekli:
                if not uv.get(alan):
                    self.hata(k, f"{self._g(kural)}: '{alan}' eksik")
            if kural.name != "INDEX.md" and uv.get("severity") and uv["severity"] not in SEVIYELER:
                self.hata(k, f"{self._g(kural)}: severity {SEVIYELER} dışında: {uv['severity']}")
        for sayfa in sorted((self.ai / "strategy").rglob("*.md")):
            if sayfa.parent == self.ai / "strategy":
                continue
            uv = ust_veri(oku(sayfa)) or {}
            for alan in UST_VERI_ALANLARI:
                if not uv.get(alan):
                    self.hata(k, f"{self._g(sayfa)}: '{alan}' eksik")

    def skill_name_matches_directory(self) -> None:
        for skill in sorted((self.ai / "skills").glob("*/SKILL.md")):
            ad = (ust_veri(oku(skill)) or {}).get("name")
            if ad != skill.parent.name:
                self.hata("skill_name_matches_directory", f"{self._g(skill)}: name '{ad}' klasör adı '{skill.parent.name}' ile aynı değil")
            if not skill.parent.name.startswith("bitsoto-"):
                self.hata("skill_name_matches_directory", f"{skill.parent.name}: skill adı 'bitsoto-' ile başlamalı")

    def every_entrypoint_has_exactly_one_risk_level(self) -> None:
        k = "every_entrypoint_has_exactly_one_risk_level"
        sinif: dict[str, list[str]] = {}
        for seviye, komutlar in (self.registry.get("risk_levels") or {}).items():
            for komut in komutlar or []:
                sinif.setdefault(str(komut), []).append(seviye)
        girisler = self.registry.get("core_skill_entrypoints") or {}
        for komut in girisler:
            if len(sinif.get(komut, [])) != 1:
                self.hata(k, f"'{komut}': risk sınıfı {sinif.get(komut, [])} (tam olarak bir olmalı)")
        for komut in sinif:
            if komut not in girisler:
                self.hata(k, f"'{komut}': risk_levels içinde var ama core_skill_entrypoints içinde yok")

    def registry_commands_stay_under_owning_skill(self) -> None:
        k = "registry_commands_stay_under_owning_skill"
        for komut, giris in (self.registry.get("core_skill_entrypoints") or {}).items():
            skill = str(giris.get("skill", ""))
            if not self.yol(skill).is_file():
                self.hata(k, f"'{komut}': skill dosyası yok: {skill}")
                continue
            sahip = skill.rsplit("/", 1)[0] + "/"
            komutlar = giris.get("commands") or []
            if not komutlar:
                self.hata(k, f"'{komut}': commands listesi boş")
            for f in komutlar:
                if not self.yol(str(f)).is_file():
                    self.hata(k, f"'{komut}': komut dosyası yok: {f}")
                if not str(f).startswith(sahip):
                    self.hata(k, f"'{komut}': {f} sahip skill klasörü ({sahip}) altında değil")
            for f in giris.get("references") or []:
                if not self.yol(str(f)).is_file():
                    self.hata(k, f"'{komut}': referans yok: {f}")
            etkin = giris.get("reference_activation") or {}
            for f in etkin:
                if f not in (giris.get("references") or []):
                    self.hata(k, f"'{komut}': reference_activation listede olmayan referansı anıyor: {f}")

    def registry_roles_and_required_skills_exist(self) -> None:
        k = "registry_roles_and_required_skills_exist"
        reg_roller = {str(r) for r in self.registry.get("roles") or []}
        index = self.ai / "rules" / "INDEX.md"
        metin = oku(index) if index.is_file() else ""
        _, satirlar = tablo(bolum(metin, "Roller") or "")
        idx_roller = {kimlik(s[0]) for s in satirlar}
        for r in sorted(reg_roller - idx_roller):
            self.hata(k, f"rol registry'de var, rules/INDEX.md Roller tablosunda yok: {r}")
        for r in sorted(idx_roller - reg_roller):
            self.hata(k, f"rol rules/INDEX.md'de var, registry roles listesinde yok: {r}")
        skiller = {p.parent.name for p in (self.ai / "skills").glob("*/SKILL.md")}
        for s in satirlar:
            for ad in re.findall(r"`(bitsoto-[\w-]+)`", s[-1]):
                if ad not in skiller:
                    self.hata(k, f"rules/INDEX.md: '{kimlik(s[0])}' rolü olmayan skill'i anıyor: {ad}")
            for dosya in re.findall(r"`([\w-]+-rules\.md)`", " ".join(s)):
                if not (self.ai / "rules" / dosya).is_file():
                    self.hata(k, f"rules/INDEX.md: '{kimlik(s[0])}' rolü olmayan kural dosyasını anıyor: {dosya}")
        _, rota = tablo(bolum(metin, "Routing") or "")
        for s in rota:
            for dosya in re.findall(r"`([^`]+\.md)`", s[3] if len(s) > 3 else ""):
                if not (self.ai / "rules" / dosya).is_file():
                    self.hata(k, f"rules/INDEX.md Routing '{kimlik(s[0])}': Primary yok: {dosya}")
        kullanilan: set[str] = set()
        for komut, giris in (self.registry.get("core_skill_entrypoints") or {}).items():
            kullanilan.add(str(giris.get("skill", "")).split("/")[-2] if giris.get("skill") else "")
            for r in giris.get("roles") or []:
                if r not in reg_roller:
                    self.hata(k, f"'{komut}': tanımsız rol: {r}")
            gerekli = [str(x) for x in giris.get("required_skills") or []]
            for rs in gerekli:
                kullanilan.add(rs)
                if rs not in skiller:
                    self.hata(k, f"'{komut}': required_skills içinde olmayan skill: {rs}")
            etkin = giris.get("activation") or {}
            if gerekli and set(etkin) != set(gerekli):
                self.hata(k, f"'{komut}': activation anahtarları required_skills ile aynı olmalı")
            if gerekli and "always" not in [str(v) for v in etkin.values()]:
                self.hata(k, f"'{komut}': required_skills içinde en az biri 'always' olmalı")
        for ad in sorted(skiller - kullanilan):
            self.uyari(k, f"skill hiçbir komuta bağlı değil: {ad}")

    def markdown_links_exist(self) -> None:
        dosyalar = sorted(self.ai.rglob("*.md")) + [p for p in (self.kok / "AGENTS.md",) if p.is_file()]
        for md in dosyalar:
            if ".temp" in md.parts:
                continue
            for hedef in re.findall(r"\]\(([^)#\s]+)(?:#[^)]*)?\)", oku(md)):
                if hedef.startswith(("http://", "https://", "mailto:")):
                    continue
                if not (md.parent / hedef).exists():
                    self.hata("markdown_links_exist", f"{self._g(md)}: kırık bağlantı -> {hedef}")

    def required_discovery_shim_exists(self) -> None:
        k = "required_discovery_shim_exists"
        hedef_skills = (self.ai / "skills").resolve()
        for shim, hedef in ((self.registry.get("contracts") or {}).get("required_discovery_shims") or {}).items():
            yol = self.yol(str(shim))
            if not yol.exists():
                mesaj = f"{shim} yok; 'powershell -ExecutionPolicy Bypass -File ai-tools\\setup.ps1' çalıştırın"
                (self.hata if self.shim_zorunlu else self.uyari)(k, mesaj)
            elif yol.resolve() != self.yol(str(hedef)).resolve() or yol.resolve() != hedef_skills:
                self.hata(k, f"{shim} kanonik skill kaynağını ({hedef}) göstermiyor: {yol.resolve()}")

    def context_budget_regression(self) -> None:
        ref = self.kok / context_budget.REFERANS
        if not ref.is_file():
            self.hata("context_budget_regression", f"referans yok: {context_budget.REFERANS} (--update-baseline ile oluşturun)")
            return
        for g in context_budget.karsilastir(context_budget.olc(self.kok), json.loads(ref.read_text(encoding="utf-8"))):
            self.hata("context_budget_regression", g)

    def yapi_sinirlari(self) -> None:
        k = "structure"
        agents = self.ai / "AGENTS.md"
        if not agents.is_file():
            self.hata(k, "ai-tools/AGENTS.md yok")
        elif (n := len(oku(agents).splitlines())) > AZAMI_AGENTS_SATIR:
            self.hata(k, f"ai-tools/AGENTS.md {n} satır (en fazla {AZAMI_AGENTS_SATIR})")
        for f in ("AGENTS.md", "CLAUDE.md"):
            if not self.yol(f).is_file():
                self.hata(k, f"kök {f} yok")
        if self.yol("CLAUDE.md").is_file() and oku(self.yol("CLAUDE.md")).strip() != "@AGENTS.md":
            self.hata(k, "kök CLAUDE.md yalnız '@AGENTS.md' satırını içermeli")
        for yasak in ("ai-tools/commands", "ai-tools/references", "skills"):
            if self.yol(yasak).is_dir():
                self.hata(k, f"yasak klasör: {yasak} (genel komut/referans klasörü ya da ikinci skill kaynağı)")
        for skill in sorted((self.ai / "skills").iterdir() if (self.ai / "skills").is_dir() else []):
            if not skill.is_dir():
                continue
            if not (skill / "SKILL.md").is_file():
                self.hata(k, f"{self._g(skill)}: SKILL.md yok")
                continue
            if (n := len(oku(skill / "SKILL.md").splitlines())) > AZAMI_SKILL_SATIR:
                self.hata(k, f"{self._g(skill)}/SKILL.md {n} satır (en fazla {AZAMI_SKILL_SATIR})")
            for alt in skill.iterdir():
                if alt.is_dir() and alt.name not in SKILL_ALT_KLASORLERI and alt.name != "__pycache__":
                    self.hata(k, f"{self._g(alt)}: skill altında yalnız {sorted(SKILL_ALT_KLASORLERI)} olabilir")
            if not list((skill / "flows").glob("*.md")):
                self.hata(k, f"{self._g(skill)}: en az bir flows/*.md olmalı")
        for anahtar, yol in (self.registry.get("paths") or {}).items():
            if not self.yol(str(yol)).exists():
                self.hata(k, f"registry paths.{anahtar} yok: {yol}")

    def _g(self, p: Path) -> str:
        try:
            return p.resolve().relative_to(self.kok.resolve()).as_posix()
        except ValueError:
            return str(p)


def main(argv: list[str] | None = None) -> int:
    for akis in (sys.stdout, sys.stderr):
        try:
            akis.reconfigure(errors="replace")  # type: ignore[attr-defined]
        except (AttributeError, ValueError):
            pass
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("base", nargs="?", default=".")
    ap.add_argument("--require-shims", action="store_true")
    ap.add_argument("--json", action="store_true")
    a = ap.parse_args(argv)

    d = Denetim(Path(a.base), a.require_shims)
    d.calistir()
    if a.json:
        print(json.dumps({"errors": [{"check": k, "message": m} for k, m in d.hatalar],
                          "warnings": [{"check": k, "message": m} for k, m in d.uyarilar]}, ensure_ascii=False, indent=1))
    else:
        for k, m in d.hatalar:
            print(f"HATA  [{k}] {m}")
        for k, m in d.uyarilar:
            print(f"UYARI [{k}] {m}")
        print(f"Validator: {len(d.hatalar)} hata, {len(d.uyarilar)} uyarı.")
    return 1 if d.hatalar else 0


if __name__ == "__main__":
    sys.exit(main())
