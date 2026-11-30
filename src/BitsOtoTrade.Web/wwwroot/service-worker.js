// In development, always fetch from the network and do not enable offline support.
// This is because caching would make development more difficult (changes would not
// be reflected on the first load after each change).
self.addEventListener('fetch', () => { });

// Tarayıcı bildirimi (Web Push): sayfa kapalıyken de uyarıyı gösterir; tıklanınca ilgili hisse sayfasını açar.
self.addEventListener('push', event => {
    let veri = { baslik: 'BitsOtoTrade', govde: '', baglanti: '/' };
    try { veri = event.data.json(); } catch { }
    event.waitUntil(self.registration.showNotification(veri.baslik, { body: veri.govde, icon: 'icon-192.png', data: { baglanti: veri.baglanti }, lang: 'tr' }));
});
self.addEventListener('notificationclick', event => {
    event.notification.close();
    const hedef = new URL((event.notification.data && event.notification.data.baglanti) || '/', self.location.origin).href;
    event.waitUntil(clients.matchAll({ type: 'window', includeUncontrolled: true }).then(pencereler => {
        for (const p of pencereler) { if ('focus' in p) { p.navigate(hedef); return p.focus(); } }
        return clients.openWindow(hedef);
    }));
});
