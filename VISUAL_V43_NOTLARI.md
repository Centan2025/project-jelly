# V4.3 — Critical Fix
- WaterSlideRoad: UV.y artan parkur mesafesidir; chevron fazı artık +abs(U-0.5)*2.2 kullanır. Ok ucu merkezde daha ileri mesafede yer alır. Oklar sabit, su akışı ayrı ve UV tabanlıdır.
- EndlessTrackManager: mevcut sınırlı kamera mesafesi korunur; aşağı bakış 29 derece, ileri yön düzeltmesi en çok 8 derece. İkinci jölenin yüzü kendi deformasyonunu kullanır; ortak göz kırpma sayacı ikinci kez azaltılmaz.
- Uzay parkuru: shader tabanlı ışıklı kenar, panel derzleri ve amber işaretler; gökyüzü katmanlı nebula. Yeni profesyonel model veya gerçek yansıma sistemi değildir.
- Çarpışmalar, bölüm ve ödül kuralları değiştirilmedi. Unity derleme/render ve cihaz testi yapılmadı.
