# V4.2 — Camera Fix + Composition Lock

V4.1 temel alınmıştır. Grafik varlıkları değiştirilmemiştir.

## Kök neden
FitJellyCamera, önceki kareden kalan kamera konumu üzerinden sınırsız geri çekilme uyguluyordu; bu konum sonraki karede X/Y yumuşatmasına tekrar giriyordu. Ayrıca uzak yol hedefi keskin virajlarda yakın karakteri kadrajdan uzaklaştırabiliyordu. Hız/Fever/Slingshot/morph FOV katkıları da birbirine ekleniyordu.

## Uygulama
- EndlessTrackManager.cs: mutlak, yerel yol teğetine göre takip; sabit 20 derece aşağı bakış, sıfır roll.
- Normal geri mesafe 6.45 m, bölünme ilavesi 0–1.65 m, toplam 6.45–8.10 m (en fazla 0.04 m darbe titreşimi hariç).
- FOV yalnız ekran oranına bağlı 54–62 derece; oyun olayı kaynaklı zoom kapalı.
- Yanal takip gecikmesi en fazla 0.35 m; yükseklik gecikmesi en fazla 0.5 m. Bölünme geçişi üstel yumuşatma ile.
- Karakter aralığı ve fizik değiştirilmedi.
- EditMode: dört ekran oranı için sınır ve tekrar hesaplama testi eklendi.

## Doğrulama
Unity editörü yok; derleme, EditMode ve PlayMode çalıştırılmadı. Gerçek kadraj garantisi verilmez. ZIP CRC kontrolü yapılmıştır. Unity'de 9:16, 9:20, bölüm 15+, keskin virajlar, 20 ardışık split/merge, rampalar, hız/Fever, yeniden başlatma ve uç kütle/şekil değerleri test edilmelidir. İki karakter görünür ve parkur okunabilir kalmalıdır. Grafik V5 ayrı iş: yeni model, materyal, çevre ve HUD.
