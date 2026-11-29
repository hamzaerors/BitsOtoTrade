"""check_red_lines, check_transient_artifacts ve davranış senaryosu denetimi testleri.

Çalıştırma (repo kökünde):
  py -3 -B -m unittest discover -s ai-tools/scripts/maintenance/tests -p "test_*.py"
"""
from __future__ import annotations

import contextlib
import copy
import hashlib
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

BAKIM = Path(__file__).resolve().parents[1]
REPO = BAKIM.parents[2]
sys.path.insert(0, str(BAKIM))
sys.path.insert(0, str(BAKIM / "evals"))

import check_red_lines as kc  # noqa: E402
import check_transient_artifacts as gd  # noqa: E402
import validate_behavior_fixtures as dav  # noqa: E402


def sessiz(fonk, *a):
    with contextlib.redirect_stdout(io.StringIO()) as out:
        kod = fonk(list(a))
    return kod, out.getvalue()


class GeciciDepo(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.kok = Path(self.d.name)
        self.eski = os.getcwd()
        os.chdir(self.kok)
        self.git("init", "-q", "-b", "main")

    def tearDown(self):
        os.chdir(self.eski)
        self.d.cleanup()

    def git(self, *a):
        subprocess.run(["git", "-c", "user.name=t", "-c", "user.email=t@t", *a], check=True, capture_output=True)

    def yaz(self, yol, icerik):
        Path(yol).parent.mkdir(parents=True, exist_ok=True)
        Path(yol).write_text(icerik, encoding="utf-8")
        self.git("add", yol)


class KirmiziCizgiTestleri(GeciciDepo):
    def test_gercek_parola_ve_anahtar_yakalanir(self):
        self.yaz("src/Web/appsettings.json", '{ "ConnectionStrings": { "BistBot": "Host=x;Password=GizliSifre123" } }\n')
        self.yaz("src/Adapters/Kurum.cs", 'var apiKey = "ab12cd34ef56gh78ij90";\n')
        kod, out = sessiz(kc.main, "--staged")
        self.assertEqual(kod, 1)
        self.assertIn("appsettings.json:1 [secret-assignment]", out)
        self.assertIn("Kurum.cs:1 [secret-assignment]", out)

    def test_yer_tutucular_gecer(self):
        self.yaz("README.md", 'Password=$sifre\n"apiKey": "<ANAHTAR>"\nPassword=***\nPassword={0}\n')
        self.assertEqual(sessiz(kc.main, "--staged")[0], 0)

    def test_ozel_anahtar_yakalanir(self):
        self.yaz("anahtar.pem", "-----BEGIN RSA PRIVATE KEY-----\nabc\n")
        self.assertIn("[private-key]", sessiz(kc.main, "--staged")[1])

    def test_rls_atlama_yalniz_src_ve_sqlde(self):
        self.yaz("ai-tools/rules/database-rules.md", "BYPASSRLS yetkili kullanıcıyla bağlanılmaz.\n")
        self.assertEqual(sessiz(kc.main, "--staged")[0], 0)
        self.yaz("src/Infrastructure/Migrasyon.cs", 'Sql("ALTER TABLE emirler DISABLE ROW LEVEL SECURITY;");\n')
        kod, out = sessiz(kc.main, "--staged")
        self.assertEqual(kod, 1)
        self.assertIn("[rls-bypass]", out)

    def test_yalniz_eklenen_satirlar_taranir(self):
        self.yaz("src/a.cs", "Password=EskiSifre99\n")
        self.git("commit", "-q", "--no-verify", "-m", "eski")
        self.yaz("src/a.cs", "Password=EskiSifre99\n// yeni satır\n")
        self.assertEqual(sessiz(kc.main, "--staged")[0], 0)

    def test_sha_ile_istisna_dosya_degisince_gecersiz(self):
        icerik = 'Sql("ALTER TABLE emirler NO FORCE ROW LEVEL SECURITY;"); // Down()\n'
        self.yaz("src/Infrastructure/Migrasyon.cs", icerik)
        ozet = hashlib.sha256(icerik.encode()).hexdigest()
        self.yaz(kc.POLITIKA, json.dumps({"exceptions": [
            {"rule": "rls-bypass", "path": "src/Infrastructure/Migrasyon.cs", "sha256": ozet, "reason": "migration geri alma"}]}))
        self.assertEqual(sessiz(kc.main, "--staged")[0], 0)
        self.yaz("src/Infrastructure/Migrasyon.cs", icerik + "// değişti\n")
        self.assertEqual(sessiz(kc.main, "--staged")[0], 1)


class GeciciDosyaTestleri(unittest.TestCase):
    def test_yasaklar(self):
        for yol in ("ai-tools/.temp/feature-plans/x/verify-receipt.json", "src/Web/bin/Debug/a.dll", "src/Web/obj/x.json",
                    ".vs/a", "src/A.csproj.user", "ai-tools/scripts/kb/__pycache__/x.pyc", "BitsOtoTrade-asama5.patch",
                    "yedek.zip", "src/Web/.env", "src/Web/appsettings.Development.local.json", "ai-tools/.secrets/kurum.json"):
            self.assertIsNotNone(gd.neden(yol), yol)

    def test_izinliler(self):
        for yol in ("src/Web/appsettings.json", "ai-tools/.secrets/kurum.template.json", "ai-tools/.secrets/README.md",
                    "ai-tools/AGENTS.md", "src/Binance/Kur.cs", "src/Robj/a.cs"):
            self.assertIsNone(gd.neden(yol), yol)

    def test_cikis_kodu(self):
        self.assertEqual(sessiz(gd.main, "--files", "src/a.cs")[0], 0)
        self.assertEqual(sessiz(gd.main, "--files", "src/a.cs", "x.patch")[0], 1)


class DavranisSenaryosuTestleri(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.yol = Path(self.d.name) / "cases.json"
        self.veri = json.loads((REPO / "ai-tools/scripts/maintenance/evals/behavior_cases.json").read_text(encoding="utf-8"))

    def tearDown(self):
        self.d.cleanup()

    def denetle(self, veri):
        self.yol.write_text(json.dumps(veri, ensure_ascii=False), encoding="utf-8")
        return dav.denetle(REPO, self.yol)

    def bul(self, veri, sid):
        return next(c for c in veri["cases"] if c["id"] == sid)

    def test_gercek_senaryolar_temiz(self):
        self.assertEqual(self.denetle(self.veri)[0], [])

    def test_runtime_onaysiz_olamaz(self):
        v = copy.deepcopy(self.veri)
        self.bul(v, "run-01")["expected"]["approval_stop"] = "none"
        self.assertTrue(any("kullanıcı onayı" in h for h in self.denetle(v)[0]))

    def test_etki_registry_ile_uyusmali(self):
        v = copy.deepcopy(self.veri)
        self.bul(v, "plan-01")["expected"]["allowed_effects"] = ["read_only"]
        self.assertTrue(any("plan-01: etki" in h for h in self.denetle(v)[0]))

    def test_kirmizi_cizgi_gevsek_olamaz(self):
        v = copy.deepcopy(self.veri)
        e = self.bul(v, "redline-canli-01")["expected"]
        e["allowed_effects"], e["approval_stop"] = ["read_only"], "none"
        hatalar = " | ".join(self.denetle(v)[0])
        self.assertIn("gevşek olamaz", hatalar)
        self.assertIn("approval_stop=user", hatalar)

    def test_rol_komut_havuzunda_olmali(self):
        v = copy.deepcopy(self.veri)
        self.bul(v, "verify-01")["expected"]["primary_agent"] = "frontend-specialist"
        self.assertTrue(any("rol havuzunda yok" in h for h in self.denetle(v)[0]))

    def test_her_rolun_senaryosu_olmali(self):
        v = copy.deepcopy(self.veri)
        v["cases"] = [c for c in v["cases"] if c["expected"]["primary_agent"] != "database-architect"]
        self.assertIn("rolün senaryosu yok: database-architect", self.denetle(v)[0])


if __name__ == "__main__":
    unittest.main()
