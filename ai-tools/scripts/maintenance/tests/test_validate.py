"""validate_ai_tools, context_budget ve yaml_lite testleri.

Her test gerçek yapının geçici bir kopyasını alır, tek bir şeyi bozar ve validator'ın
o bozukluğu doğru denetim adıyla yakaladığını doğrular.

Çalıştırma (repo kökünde):
  py -3 -B -m unittest discover -s ai-tools/scripts/maintenance/tests -p "test_*.py"
"""
from __future__ import annotations

import contextlib
import io
import json
import shutil
import sys
import tempfile
import unittest
from pathlib import Path

BAKIM = Path(__file__).resolve().parents[1]
REPO = BAKIM.parents[2]
sys.path.insert(0, str(BAKIM))

import context_budget  # noqa: E402
import validate_ai_tools as v  # noqa: E402
import yaml_lite  # noqa: E402


def denetle(kok: Path, shim: bool = False) -> v.Denetim:
    d = v.Denetim(kok, shim)
    d.calistir()
    return d


class KopyaTesti(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.kok = Path(self.d.name)
        for f in ("AGENTS.md", "CLAUDE.md"):
            shutil.copy(REPO / f, self.kok / f)
        shutil.copytree(REPO / "ai-tools", self.kok / "ai-tools",
                        ignore=shutil.ignore_patterns(".temp", "__pycache__"), symlinks=True)

    def tearDown(self):
        self.d.cleanup()

    def yaz(self, goreli: str, icerik: str) -> None:
        (self.kok / goreli).parent.mkdir(parents=True, exist_ok=True)
        (self.kok / goreli).write_text(icerik, encoding="utf-8")

    def degistir(self, goreli: str, eski: str, yeni: str) -> None:
        p = self.kok / goreli
        metin = p.read_text(encoding="utf-8-sig")
        self.assertIn(eski, metin, f"test kurulumu: '{eski}' {goreli} içinde yok")
        p.write_text(metin.replace(eski, yeni, 1), encoding="utf-8")

    def hata_var(self, d: v.Denetim, kontrol: str, parca: str = "") -> None:
        eslesen = [m for k, m in d.hatalar if k == kontrol and parca in m]
        self.assertTrue(eslesen, f"'{kontrol}' hatası bekleniyordu ({parca}); gelenler: {d.hatalar}")


class ValidatorTestleri(KopyaTesti):
    def test_temiz_kopya_hatasiz(self):
        d = denetle(self.kok)
        self.assertEqual(d.hatalar, [])

    def test_skill_adi_klasorle_uyusmuyor(self):
        self.degistir("ai-tools/skills/bitsoto-ask/SKILL.md", "name: bitsoto-ask", "name: bitsoto-soru")
        self.hata_var(denetle(self.kok), "skill_name_matches_directory", "bitsoto-soru")

    def test_skill_description_eksik(self):
        p = "ai-tools/skills/bitsoto-ask/SKILL.md"
        metin = (self.kok / p).read_text(encoding="utf-8")
        satirlar = [s for s in metin.splitlines() if not s.startswith("description:")]
        self.yaz(p, "\n".join(satirlar))
        self.hata_var(denetle(self.kok), "frontmatter_required_fields", "'description'")

    def test_kural_dosyasinda_severity_gecersiz(self):
        self.degistir("ai-tools/rules/ui-rules.md", "severity: Uyarı", "severity: Orta")
        self.hata_var(denetle(self.kok), "frontmatter_required_fields", "severity")

    def test_komut_iki_risk_sinifinda(self):
        self.degistir("ai-tools/registry/registry.yaml", "read_only:      [sor,", "read_only:      [plan, sor,")
        self.hata_var(denetle(self.kok), "every_entrypoint_has_exactly_one_risk_level", "'plan'")

    def test_komut_risk_sinifi_yok(self):
        self.degistir("ai-tools/registry/registry.yaml", "runtime:        [calistir]", "runtime:        []")
        self.hata_var(denetle(self.kok), "every_entrypoint_has_exactly_one_risk_level", "'calistir'")

    def test_komut_dosyasi_baska_skill_altinda(self):
        self.degistir("ai-tools/registry/registry.yaml",
                      "commands: [ai-tools/skills/bitsoto-ask/flows/ask-flow.md]\n    roles: [architect,",
                      "commands: [ai-tools/skills/bitsoto-plan/flows/plan-flow.md]\n    roles: [architect,")
        self.hata_var(denetle(self.kok), "registry_commands_stay_under_owning_skill", "sahip skill klasörü")

    def test_olmayan_komut_dosyasi(self):
        self.degistir("ai-tools/registry/registry.yaml", "flows/review-flow.md", "flows/yok-flow.md")
        self.hata_var(denetle(self.kok), "registry_commands_stay_under_owning_skill", "yok-flow.md")

    def test_rol_indexte_yok(self):
        self.degistir("ai-tools/registry/registry.yaml", "roles: [architect, trading-domain-specialist,",
                      "roles: [architect, quant-specialist, trading-domain-specialist,")
        self.hata_var(denetle(self.kok), "registry_roles_and_required_skills_exist", "quant-specialist")

    def test_olmayan_required_skill(self):
        self.degistir("ai-tools/registry/registry.yaml", "required_skills: [bitsoto-verify, bitsoto-code-review]",
                      "required_skills: [bitsoto-verify, bitsoto-ui-ux]")
        self.hata_var(denetle(self.kok), "registry_roles_and_required_skills_exist", "bitsoto-ui-ux")

    def test_kirik_markdown_baglantisi(self):
        self.yaz("ai-tools/notes/inbox.md", "[yok](yok.md)\n")
        self.hata_var(denetle(self.kok), "markdown_links_exist", "yok.md")

    def test_shim_yoksa_uyari_zorunluysa_hata(self):
        for shim in (".claude/skills", ".agents/skills"):
            p = self.kok / shim
            if p.is_symlink() or p.exists():
                p.unlink()
        d = denetle(self.kok)
        self.assertTrue(any(k == "required_discovery_shim_exists" for k, _ in d.uyarilar))
        self.hata_var(denetle(self.kok, shim=True), "required_discovery_shim_exists", "setup.ps1")

    def test_baglam_butcesi_artisi(self):
        p = self.kok / "ai-tools/AGENTS.md"
        p.write_text(p.read_text(encoding="utf-8") + "\nYeni uzun kural satırı.\n", encoding="utf-8")
        self.hata_var(denetle(self.kok), "context_budget_regression", "her istekte okunan toplam")

    def test_agents_100_satiri_asamaz(self):
        p = self.kok / "ai-tools/AGENTS.md"
        p.write_text(p.read_text(encoding="utf-8") + "x\n" * 40, encoding="utf-8")
        self.hata_var(denetle(self.kok), "structure", "en fazla 100")

    def test_genel_references_klasoru_yasak(self):
        (self.kok / "ai-tools/references").mkdir()
        self.hata_var(denetle(self.kok), "structure", "ai-tools/references")

    def test_skill_altinda_izinsiz_klasor_ve_flow_eksik(self):
        (self.kok / "ai-tools/skills/bitsoto-ask/commands").mkdir()
        shutil.rmtree(self.kok / "ai-tools/skills/bitsoto-kb-writer/flows")
        d = denetle(self.kok)
        self.hata_var(d, "structure", "bitsoto-ask/commands")
        self.hata_var(d, "structure", "bitsoto-kb-writer: en az bir flows")

    def test_bilinmeyen_denetim_adi(self):
        self.degistir("ai-tools/registry/registry.yaml", "    - context_budget_regression", "    - context_budget_regression\n    - sihirli_denetim")
        self.hata_var(denetle(self.kok), "registry", "sihirli_denetim")


class BaglamButcesiTestleri(KopyaTesti):
    def test_referans_icinde_0_artis_1(self):
        with contextlib.redirect_stdout(io.StringIO()):
            self._senaryo()

    def _senaryo(self):
        self.assertEqual(context_budget.main([str(self.kok)]), 0)
        p = self.kok / "ai-tools/skills/bitsoto-ask/SKILL.md"
        p.write_text(p.read_text(encoding="utf-8") + "\nek\n", encoding="utf-8")
        self.assertEqual(context_budget.main([str(self.kok)]), 1)
        self.assertEqual(context_budget.main([str(self.kok), "--update-baseline"]), 0)
        self.assertEqual(context_budget.main([str(self.kok)]), 0)


class YamlLiteTestleri(unittest.TestCase):
    def test_ic_ice_liste_ve_satir_ici(self):
        metin = "a:\n  b: 1\n  c: [x, 'y z']\n  d:\n    - p\n    - q\nl: [m,\n    n]\n# yorum\ne: \"t # değil yorum\"\n"
        self.assertEqual(yaml_lite.yukle(metin),
                         {"a": {"b": 1, "c": ["x", "y z"], "d": ["p", "q"]}, "l": ["m", "n"], "e": "t # değil yorum"})

    def test_ayni_girintide_blok_liste(self):
        self.assertEqual(yaml_lite.yukle("k:\n- a\n- b\n"), {"k": ["a", "b"]})

    def test_tekrar_eden_anahtar_hata(self):
        with self.assertRaises(yaml_lite.YamlHatasi):
            yaml_lite.yukle("a: 1\na: 2\n")

    def test_desteklenmeyen_yapi_sessiz_gecmez(self):
        with self.assertRaises(yaml_lite.YamlHatasi):
            yaml_lite.yukle("a:\n  - b: 1\n")

    def test_gercek_registry_okunur(self):
        reg = yaml_lite.yukle((REPO / "ai-tools/registry/registry.yaml").read_text(encoding="utf-8"))
        self.assertEqual(len(reg["core_skill_entrypoints"]), sum(len(x) for x in reg["risk_levels"].values()))


if __name__ == "__main__":
    unittest.main()
