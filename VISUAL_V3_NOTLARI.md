# Visual V3 — yön ve tema düzeltmesi

V2 üzerine uygulanmıştır. Öncelik volkan dünyası ve bütün dünyalarda ortak karakter/kamera/parkur sistemidir.

## Uygulanan
- Yüz rig'i hareket yönüne (+Z) döndürüldü; arka takip kamerasından yüzün tamamının görünmemesi normaldir. Squash, shear, tilt ve yatay sıkışma ile yüz bağlantısı güncellendi.
- Jel shader'ında optik karışım, alfa ve yansıma lobu; çalışma zamanı materyal parametreleri güncellendi.
- Parkur profilinde kenar yüksekliği/genişliği azaltıldı. Yapay yol dokusu yerine beyaz temel doku ve shader tabanlı tonlama, tema kenar renkleri kullanıldı. Oyun kuralı ölçüleri değiştirilmedi.
- Takip kamerası daha yakın ve yüksek, bakış hedefi ayarlandı.
- Volkan için koyu bazalt paleti, lav yüzeyi için ayrı shader modu, katmanlı krater mesh'i ve dışa bakan üçgen yönleri. Su parkı balon/rüzgar gülleri buz, volkan ve uzaydan kaldırıldı. Volkan çevresine bazalt parçaları eklendi.
- Volkan sürgülü kapılarında ve halka çerçevelerinde görsel materyal override; animasyon bağlantıları ve geçit ölçüleri korunmuştur.
- Krater mesh yönü için bir EditMode testi eklendi.

## Sonraki öncelikler / kabul koşulları
1. Unity Console derleme ve shader hataları sıfır; EditMode ve PlayMode testleri.
2. Bölüm 10–12: yüzün hareket yönüne bakması, bölünme, sıkışma, aksesuar uyumu, kapı açıklıkları, lav ve kamera görüşü.
3. Bölüm 1–3: ortak shader ve kamera değişikliklerinin gerileme oluşturmaması.
4. Görsel onay sonrası özgün karakter ve engel modelleri, gerçek animasyon, detaylı çevre, HUD yeniden tasarım, ASMR ve cihaz profili.

## Sınırlar
Unity editörü mevcut değil; gerçek derleme, shader derlemesi, render, cihaz FPS veya oyun testi yapılmadı. Yeni FBX yok; krater ve çevre geometrisi prosedürel. Premium yayın kalitesi doğrulanmadı. HUD V2 olarak korunmuştur. Önceki oyun modları ve kayıt kodu korunmuştur; çalışma zamanı uyumluluğu test edilmelidir.
