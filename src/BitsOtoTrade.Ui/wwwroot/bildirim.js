// Tarayıcı bildirimi aboneliği (Web Push). İzin kullanıcıdan istenir; abonelik anahtarları API'ye gönderilir.
function base64UrlToUint8(s) {
  const pad = '='.repeat((4 - s.length % 4) % 4);
  const b = atob((s + pad).replace(/-/g, '+').replace(/_/g, '/'));
  return Uint8Array.from(b, c => c.charCodeAt(0));
}
function uint8ToBase64Url(buf) {
  return btoa(String.fromCharCode(...new Uint8Array(buf))).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}
export function destekleniyor() {
  return 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window;
}
export async function abonelikAl(vapidAcik) {
  if (!destekleniyor()) return { hata: 'Bu tarayıcı bildirim desteklemiyor.' };
  const izin = await Notification.requestPermission();
  if (izin !== 'granted') return { hata: 'Bildirim izni verilmedi.' };
  const kayit = await navigator.serviceWorker.ready;
  const abonelik = await kayit.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: base64UrlToUint8(vapidAcik) });
  return { adres: abonelik.endpoint, p256dh: uint8ToBase64Url(abonelik.getKey('p256dh')), auth: uint8ToBase64Url(abonelik.getKey('auth')) };
}

// Bu tarayıcının mevcut push aboneliğinin adresi (yoksa null). Çıkışta sunucudaki kayıt bununla silinir.
export async function mevcutAdres() {
  if (!destekleniyor()) return null;
  const kayit = await navigator.serviceWorker.getRegistration();
  if (!kayit) return null;
  const abonelik = await kayit.pushManager.getSubscription();
  return abonelik ? abonelik.endpoint : null;
}
