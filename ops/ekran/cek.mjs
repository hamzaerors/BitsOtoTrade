// Gerçek ekranların görüntüsü: test kullanıcısıyla giriş, Demo hesabı, izleme listesi, geriye dönük test (yapay veri).
import { chromium } from 'playwright';
const cikti = process.argv[2];
const API = 'http://localhost:5080/api/v1', WEB = 'http://localhost:5090';
const tarayici = await chromium.launch();
const baglam = await tarayici.newContext({ viewport: { width: 1280, height: 900 }, locale: 'tr-TR', timezoneId: 'Europe/Istanbul' });
const s = await baglam.newPage();
s.setDefaultTimeout(60000);
const istek = async (yontem, yol, data) => {
    const y = await baglam.request.fetch(`${API}/${yol}`, { method: yontem, data, headers: { Origin: WEB } });
    if (!y.ok()) throw new Error(`${yontem} ${yol}: ${y.status()} ${await y.text()}`);
    return y.status() === 204 ? null : y.json().catch(() => null);
};
const cek = async (ad, tam = true) => { await s.waitForTimeout(2500); await s.screenshot({ path: `${cikti}/${ad}.png`, fullPage: tam }); };

// Geliştirme ortamının depodaki test kullanıcısı (appsettings.Development.json, K-035).
const { readFileSync } = await import('node:fs');
const kul = JSON.parse(readFileSync('../../src/BitsOtoTrade.Api/appsettings.Development.json', 'utf8').replace(/^\uFEFF/, '')).Gelistirme.TestKullanicisi;
await s.goto(`${WEB}/`);
const alan = ad => s.locator(`input[data-test=${ad}], [data-test=${ad}] input`).first();
await alan('eposta').fill(kul.EPosta);
await alan('parola').fill(kul.Parola);
await s.locator('[data-test=giris-dugme]').click();
await s.waitForSelector('[data-test=giris-dugme]', { state: 'detached' });
const hesaplar = await istek('GET', 'hesaplar');
const hesap = hesaplar[0] ?? await istek('POST', 'hesaplar', { ad: 'Demo', tur: 'demo', yatirimTutari: 100000 });
for (const p of ['THYAO', 'GARAN', 'ASELS', 'AKBNK']) await istek('PUT', `hesaplar/${hesap.id}/izleme/${p}`, { alimOrani: 0.25 });
const { id } = await istek('POST', 'geri-testler', { paylar: ['THYAO', 'GARAN', 'ASELS', 'AKBNK'], baslangic: null, bitis: null, tutar: 100000, moduller: 'fren=3' });
for (let i = 0; ; i++) {
    const t = (await istek('GET', 'geri-testler')).find(x => x.id === id);
    if (t.durum === 'tamamlandi') break;
    if (t.durum === 'hata' || i > 150) throw new Error(`geri test: ${t.durum} ${t.hata ?? ''}`);
    await s.waitForTimeout(2000);
}

// Worker izleme listesini dakikada bir okur; pano ve hisse ekranı mumlar yüklendikten sonra çekilir.
for (let i = 0; (await istek('GET', 'paylar/THYAO/mumlar?dilim=5dk&adet=5')).length === 0; i++) {
    if (i > 120) throw new Error('mumlar yüklenmedi');
    await s.waitForTimeout(2000);
}
await s.waitForTimeout(20000);

await s.goto(`${WEB}/geri-test`);
await s.waitForSelector('[data-test=gun-karnesi]');
await cek('geri-test');
await s.goto(`${WEB}/demo`);
await s.waitForSelector('[data-test=demo-baslat]');
await s.locator('label', { hasText: 'Zarar freni' }).click();
await s.locator('label', { hasText: 'Trend gücü' }).click();
await s.locator('label', { hasText: 'Göreceli güç' }).click();
await s.mouse.move(0, 0);
await cek('demo-baslat');
await s.locator('[data-test=demo-baslat-dugme]').click();
await s.waitForSelector('[data-test=demo-strateji]');
await cek('demo');
await s.goto(`${WEB}/`);
await cek('pano');
await s.goto(`${WEB}/hisse/THYAO`);
await cek('hisse');
await s.setViewportSize({ width: 390, height: 844 });
await s.goto(`${WEB}/geri-test`);
await s.waitForSelector('[data-test=gun-karnesi]');
await s.locator('[data-test=gun-karnesi]').scrollIntoViewIfNeeded();
await cek('telefon-karne', false);
await tarayici.close();
// Çalıştırma: ops/ekran/calistir.sh
