# V4.4 — Performance & Stability
Temel: ProjectJelly_V4_3.zip. Grafik modelleri, shader'lar, kamera mesafe limitleri ve bölüm içerikleri korunmuştur.

## Kaynak kod değişiklikleri
- EndlessTrackManager: başarılı geçişlerdeki 28–42 ms ve çarpışmalardaki 45–60 ms hareket duraklatmaları kaldırıldı. Ses, titreşim, deformasyon, puanlama ve mevcut geçici hız cezası korundu. Çarpışmada 0.75 m anlık geri ışınlanma kaldırıldı (oyun hissini değiştiren bilinçli karar).
- Runner, kinematik karakteri Update ile hareket ettiriyor. Rigidbody interpolasyonu kapatıldı; eski fizik modunun interpolasyonu korunuyor. Runner kütle güncellemesinde fizik tarafından konumu yukarı itme ve FixedUpdate üzerinden ikinci kütle güncellemesi önlendi. Sabit kütlede fizik yazımı atlanıyor.
- Trail renk animasyonu 20 Hz; konum, genişlik ve emisyon kare başına devam ediyor. Gradient ve key dizileri tekrar kullanılıyor. İkiz deformer araması kare başına bir kez.
- HUD sayısal metinleri 20 Hz; ilerleme çubuğu, animasyonlar, hasar rengi, banner ve popup kare başına güncelleniyor.
- Ghost kayıt listesi mevcut 1024 örnek sınırına önceden ayrıldı.
- Unity Profiler CPU Timeline: Jelly.Runner.Visuals, Jelly.Runner.Camera, Jelly.Runner.Stream, Jelly.UI.Refresh işaretleri.
- EditMode testi: runner kütle değişimi konumu değiştirmemeli ve interpolasyonu açmamalı.

## Doğrulama
Unity Editor bu ortamda yok; C# derleme, test, FPS ve GC ölçümü yapılmadı. ZIP ve kaynak farkı kontrolü yapılmıştır. Gerçek cihazda ve Simulator dışında Game View'da ölçüm yapılmalı. Profiler CPU Timeline + GC Alloc ile aynı uzay bölümü ve 2 dakika Endless; düz koşu, rampalar, lazer bölünmesi, birleşme, çarpma, perfect fit ve yeniden başlatma. 60 FPS hedefinde 16.7 ms; GPU/CPU darboğazı ayrı incelenmeli. V4.3 ile aynı cihaz/ayar/çözünürlükte karşılaştırılmalı. Endlessta toplu chunk üretimi ve parallax döngüsü halen ölçüm gerektirir. Yeni grafik varlığı yok; V5 sanat dönüşümü tamamlanmadı.
