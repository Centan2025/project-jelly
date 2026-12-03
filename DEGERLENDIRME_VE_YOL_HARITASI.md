# Project Jelly — Teknik değerlendirme, geliştirme paketi ve yol haritası

## Kapsam ve doğrulama
Kaynak: ProjectJelly_UnityProject.zip; Unity 6000.5.6f1, URP 17.0.1. Orijinal Assets, Packages, ProjectSettings ve meta dosyaları korunmuştur. Bu paket bir kaynak kod iyileştirme sürümüdür; Unity editörü ve cihaz çalıştırma ortamı mevcut olmadığından derleme, shader importu, gerçek FPS, fiziksel kontrol hissi ve test sonuçları doğrulanmış değildir. Görsel puanlar tasarım potansiyelini gösterir; ölçülmüş kullanıcı puanı değildir.

## Değerlendirme
| Alan | İlk durum (tahmini /10) | Bulgular ve yön |
|---|---:|---|
| Temel fikir | 8.5 | Kütle, morph, split/merge, ASMR: güçlü farklılaşma. |
| Grafik ve sanat yönetimi | 7 | Özel shader, beş tema, model ve efekt var; gerçek render doğrulaması, tek sanat dili ve ışık standardı gerekli. |
| Fizik ve kontrol | 6.5 | Eksen ayrımı, şekil değiştirme, hareketli engeller; gerçek cihaz hassasiyet ve geçit toleransı ölçülmeli. |
| Level çeşitliliği | 5.5 | 15 şablon ve benzer ritim; ek ustalık blokları eklendi; 200 özgün bölüm henüz yok. |
| Oyun hissi | 7 | Kombo, Fever, hit-stop ve ASMR güçlü; geri bildirim tutarlılığı, ses ve kamera ayarları doğrulanmalı. |
| Tekrar oynama | 6 | Günlük parkur, ghost ve kozmetikler var; gerçek zamanlı ghost, yıldız ve sonsuz mod ile genişletildi. |
| Uzun vadeli ilerleme | 5.5 | Parkın ilk yerel koleksiyon sürümü eklendi; 3D diorama ve içerik dengesi sonraki aşama. |
| UX | 6 | Kodla üretilen UI; harita sayfalama, tekrar oyna, safe area ve menü başlangıcı üzerinde iyileştirmeler. |
| Ses | 7 | Prosedürel sesler ve müzik var; profesyonel miks ve cihaz haptikleri doğrulanmalı. |
| Rekabet | 4 | Yerel bot ligini gerçek çevrimiçi lig gibi sunma; açıkça antrenman ligi olarak etiketlendi. |
| Teknik bakım | 5 | Büyük EndlessTrackManager ve JellyModernUI; kademeli ayrıştırma gerekli. |
| Yayın hazırlığı | 4.5 | Cihaz QA, analitik, mağaza, erişilebilirlik, kayıt güvenliği ve ekonomi doğrulaması eksik. |

## Bu sürümde uygulanan değişiklikler
- Kampanya: İlk 15 şablon korunur; sonraki döngülerde mevcut temaya uygun, tohumlanmış ek ustalık blokları ve dinlenme bölümleri. Sayfalı harita, açılmış tüm seviyelere erişim; her seviyeye 1–3 yıldız ve yeniden oynama.
- Sonsuz: Kampanyadan bağımsız tohumlanmış parkur, ön tarafta yeni yol üretimi, arkada kalan yol ve sahip olunan mesh'lerin temizlenmesi; mesafe ve puan rekorları ayrı. İlk sürüm, performans/çözülebilirlik testi gerekir.
- Puan: Perfect Fit yalnızca ilgili geçit başarı koşulları üzerinden; Fever x2 bildirimi ve gerçek verilen puan uyumu; eşiklerin tekrar tekrar tetiklenmesini engelleme.
- Ghost: gerçek geçen süreyi örnekleyen kayıt ve zamana göre interpolasyon; değişen parkur için yeni kayıt anahtarları, eski kayıtlar otomatik olarak yeni parkura taşınmaz.
- Park: beş atraksiyon, üç yükseltme seviyesi, yerel damla harcaması, seviye kilidi, kalıcı kayıt; kozmetik ilerleme. 3D inşa simülasyonu değildir.
- Antrenman ligi: simüle rakipler açıkça etiketlenir; Pazartesi temelli takvim haftası.
- Teknik: yüz ve aksesuarların gereksiz yeniden oluşturulması, yol mesh sahipliği, pickup tetikleme koşulları, UI üzerinde giriş filtreleme, safe area takibi, statik UI güncelleme sıklığı, müzik duraklatma/devam, sahne başlangıcı ve eski UI temizliği üzerinde düzeltmeler.
- Test: 6 yeni EditMode senaryosu (kampanya uzantısı, sonsuz chunk, yıldız, zamanlı ghost, hafta sınırı, park). Toplam 25 EditMode + 7 PlayMode test tanımı. Hiçbiri bu ortamda çalıştırılmadı.

## Yol haritası ve kabul kapıları
### P0 — Derleme ve güvenli temel (önce)
Unity Hub'da 6000.5.6f1 ile aç; Packages resolve; Console sıfır C# hatası; tüm EditMode ve PlayMode testlerini çalıştır. MainMenu sahnesinden başla. İlk 15 seviyeyi yeniden oyna; kalp, kütle, split/merge, kristal, rampalar, renk kapısı, son çarpan ve geçiş koşullarını kontrol et. Eski kayıtla ve temiz kayıtla dene. Sonsuz mod 20 dakika çalıştır; root/mesh/bellek sayısının sınırsız artmadığını doğrula. Kalan material/particle kaynakları için Unity Memory Profiler kullan. Menü, tekrar, günlük ve sonsuz mod arasında geçişte yanlış ödül veya kayıt oluşmamalı.
### P1 — Temel oyun hissi ve seviye tasarımı
Tek parmakla yön ve morph kontrolü; ekran dışı, UI üstü dokunma, iki parmak, farklı DPI, 30/60 FPS ile test. İlk 3 bölümde öğretme–pratik–sınav; sonraki 17 bölümde ritmik zorluk. Her engel için giriş hızı, tepki zamanı, gerekli kütle, shape, ulaşılabilir açıklık ve çıkış durumu sözleşmesi. Prosedürel üretici için bot/solver ile binlerce seed testi. Dinlenme ve bonus bölümleri; gerçek bölüm çeşitliliği. Ustalık blokları mevcut şablonlara dayandığı için 200 bağımsız bölüm iddiası yapılmamalı.
### P2 — Sanat yönetimi ve uzun vadeli oyun
Premium Toy + Satisfying Jelly + Waterpark görsel dili. Şeffaf jel, temas gölgesi, kontrollü refraction, okunabilir engel silüeti; düşük kalite modunda kimliği koru. Beş mevcut temaya renk/ışık/model standardı; sonra 10 dünya × 20 bölüm hedefi. İlk 20 bölümün oyuncu testleri iyi olmadan içerik hacmini büyütme. Alternatif final türleri: kristal tüneli, havuza atlama, hedefe iniş. 3D Jelly Park dioraması, kozmetik karakter koleksiyonu, Zen Mode. Zorlayıcı seri kaybı, ücretli avantaj, rastgele ücretli kutu olmamalı.
### P3 — Teknik mimari ve yayın
EndlessTrackManager sınıfını kontrollü biçimde input, player motor, obstacle resolver, score, track streaming, presentation ve save servislerine ayır. Serialized referansları ve meta GUID'lerini koru. Oyuncu kaydı için sürümlü veri ve güvenli migration; gerçek rekabet için sunucu doğrulaması. Analitik: ilk bölüm bitirme, engel bazında başarısızlık, yeniden deneme, gönüllü geri dönüş D1/D7/D30. Önerilen pilot hedefler D1 %40, D7 %15, D30 %5 (ölçülmüş veri değildir). Düşük cihazda kararlı 30, orta cihazda kararlı 60 FPS hedefi; profil sonuçları ile karar ver. Gizlilik, yaş uygunluğu, mağaza politikaları, reklam sıklığı ve offline akışı yayından önce doğrula.

## Kurulum ve QA
1. ZIP'i yeni klasöre çıkar; önceki proje üzerine doğrudan yazma.
2. Unity Hub > Add > proje kökü; ProjectVersion.txt ile eşleşen editör.
3. Window > General > Test Runner: EditMode, sonra PlayMode.
4. Assets/Jelly/Scenes/MainMenu.unity aç ve Play. Android/iOS fiziksel cihazda build al.
5. Özellikle seviye 15→16, yıldız kaydı, harita sayfa geçişi, sonsuz modda uzun oturum, Park harcama/kalıcılık, pause/resume, günlük parkur ve ghost test et.

Bu pakette yeni 3D model, shader sanat çalışması, 200 elle tasarlanmış bölüm, Zen Mode, çevrimiçi lig, gerçek cihaz testi veya mağaza yayını yapılmadı. Bunlar sonraki yol haritasındadır.

## Paket bütünlüğü
- Orijinal dosya sayısı: 398; eksik dosya: 0; değişen orijinal dosya: 13; C# ayraç taraması uyarıları: 0 (derleme değildir).

- `Assets/Jelly/Editor/JellyProjectBuilder.cs`
- `Assets/Jelly/Runtime/EndlessPickupItem.cs`
- `Assets/Jelly/Runtime/EndlessTrackManager.cs`
- `Assets/Jelly/Runtime/JellyAccessoryAndExpressionController.cs`
- `Assets/Jelly/Runtime/JellyAudioAndHaptics.cs`
- `Assets/Jelly/Runtime/JellyDailyAndMetaSystem.cs`
- `Assets/Jelly/Runtime/JellyModernUI.cs`
- `Assets/Jelly/Runtime/JellyProgressiveMapGenerator.cs`
- `Assets/Jelly/Runtime/JellySafeAreaFitter.cs`
- `Assets/Jelly/Runtime/JellyWeeklyLeagueAndParkSystem.cs`
- `Assets/Jelly/Runtime/LevelLoader.cs`
- `Assets/Jelly/Scenes/MainMenu.unity`
- `Assets/Jelly/Tests/EditMode/JellyEditModeTests.cs`
