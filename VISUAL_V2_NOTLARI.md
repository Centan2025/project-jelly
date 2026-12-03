# Project Jelly — Visual Overhaul V2 / ilk görsel prototip

Temel: önceki geliştirilmiş Unity projesi. Beş dünya ve oyun mekanikleri korunmuştur.

## Değişiklikler
- Parkur UV koordinatları fiziksel yatay konuma göre yeniden dağıtıldı; geniş yol tabanı renkli kalır, beyaz kenarlar daraltıldı. Su desenleri ve yansımalar azaltıldı, gölge rengi soğutuldu, görsel kenar yüksekliği azaltıldı.
- Volkan dünyası için mor/erik parkur, daha koyu deniz ve lavanta atmosferi; su parkında turkuaz palet. Buz, şeker, uzay temaları korunur. Volkan/buz/uzayda su parkı simitleri kaldırıldı.
- Kamera daha yüksek, daha geride, daha az yana kayma ve bank açısıyla konumlandırıldı.
- Jöle materyali daha yoğun, daha düşük kırılma ve daha yumuşak parlama; yüz kamera tarafına taşındı. Kısa, ince iz.
- HUD renk ve kenar düzeni sadeleştirildi, kontrol hit alanları korunur. Kalite ayarı post processing ve gölgelerde korunur.

## Sınırlar
Unity editörü mevcut değil. Derleme, shader derlemesi, GPU profili, gerçek render ve oynanış testi yapılmadı. Yeni elle üretilmiş FBX modelleri veya yeni sahne yok. Görsel değişikliklerin hedef kaliteyi sağlayacağı garanti edilmez.

## Unity doğrulama sırası
1. Unity 6000.5.6f1 ile ayrı klasörde aç, Console hatalarını kontrol et.
2. MainMenu sahnesini çalıştır. Bölüm 1 ve 10–12, portre 9:16 ve 9:20.
3. Yolun renkleri, gölge, yüz görünürlüğü, bölünme/birleşme, tüm kapı geçişleri ve kamera görüşünü karşılaştır.
4. Düşük/orta/yüksek grafik ayarları; shader hatası/pembe materyal, HUD safe area, Fever ve iz seçenekleri.
5. EditMode ve PlayMode testlerini çalıştır; gerçek cihazda FPS/GPU/GC ölç.
6. Görsel onaydan sonra yeni özgün FBX modelleri, animasyonlar, çevre ve tam UI tasarımı.
