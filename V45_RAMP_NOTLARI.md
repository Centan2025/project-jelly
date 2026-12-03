# V4.5 — Parkur geometrisi ve rampa hareketi

- Normal yolun 5 m U-kanal profili, rampa ve inişte de kullanılır. Eski 6,4 m ayrı parçalar ve sabit kama kaldırıldı.
- Kalkış +3,8 m, iniş +7,6 m; yükseklik aynı matematiksel profilden üretilir. Uçuş mesafeye bağlıdır, bu rampada kütleye bağlı uçuş yüksekliği artık uygulanmaz.
- Rampa tetikleme bir kez; halka kontrolü mesafe geçişi ve merkez yakınlığı ile yapılır.
- Üst kat yükseklik aktarımı önceki toplam yüksekliği korur; kırılmış cam üst katı yeniden etkinleştirmez.
- Darbe hızı %24 yerine %70–100 arasında yumuşak toparlanır. Can/kütle cezası korunur.
- Bir EditMode test metodu eklendi. Unity derleme, canlı oynanış ve görsel test yapılmadı. Python ile formül uç noktaları ve 16 hız/kare kombinasyonunda eşik geçişi kontrol edildi.
- Kırmızı bariyerin tipi ekran görüntüsünden kesin olarak belirlenemedi; bariyerin kendisi değiştirilmedi.
- Yeni 3D modeller dahil değildir.

## Unity test listesi
1. Uzay ustalık 4: rampa başlangıcı, kalkış, halka, iniş, kırmızı bariyer.
2. Farklı kütle, split, fever ve hız ile aynı rampa.
3. Üst kat cam kırılması ve iniş.
4. Profiler ile kare süresi ve darbe davranışı.
