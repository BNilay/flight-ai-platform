# Random Forest ile sonraki rota tahmini

## Amaç

Müşterinin geçmiş satın almalarından yararlanarak bir sonraki satın alacağı rotayı tahmin etmek ve Random Forest (RF) sonuçlarını basit öneri yöntemleriyle karşılaştırmak. Tahmin, müşterinin önceki satın alma gününün sonunda yapılır; hedef, sonraki satın alma günündeki rotadır.

## Veri ve örneklerin hazırlanması

- Kaynak: `data/processed/customer_simulation/full_purchase_history.csv`. Müşteri simülasyonu, genişletilmiş `data/processed/flight_booking_extended.csv` teklifleri kullanılarak üretilmiştir.
- Satın alma geçmişi 91.685 kayıt, satın alma yapmış 14.712 müşteri ve 130 yönlü rota içerir. Veriler sentetiktir.
- Aynı müşterinin aynı gün yaptığı satın almaların gün içi sırası bilinmediğinden, hedef gününde veya hemen önceki satın alma gününde birden fazla satın alma olan adaylar ilk deneyden çıkarılmıştır. Daha eski çoklu satın almalar gün içi sıralama varsayılmadan geçmiş özetlerine katılmıştır.
- Bu kuralla 13.544 müşteriye ait 73.811 örnek hazırlanmıştır. Gizli simülasyon tercihleri model girdisi olarak kullanılmamıştır.

## Kronolojik ayrım

| Bölüm | Seçim | Örnek |
|---|---|---:|
| Eğitim | Hedef tarihi 28 Ağustos 2025 veya öncesi | 47.531 |
| Doğrulama | Tahmin ve hedef tarihleri 29 Ağustos–18 Ekim 2025 arasında | 5.268 |
| Test | Tahmin ve hedef tarihleri 19 Ekim 2025 ve sonrası | 5.466 |

Bu seçim, değerlendirme tahminlerinin modelin eğitim döneminden sonra yapılmasını sağlar. Hedefi test döneminde olup tahmin tarihi daha önce olan 7.942 aday test değerlendirmesi dışında kalmıştır. Dolayısıyla sonuçlar, gözlem dönemi içinde sonraki satın alımı görülen ve iki tarihi aynı değerlendirme dönemine düşen örnekleri temsil eder; uzun aralıklı satın almalara doğrudan genellenemez.

## Özellikler ve yöntem

Son RF denemesinde şu yedi özellik kullanıldı:

1. Son satın alınan rota (`previous_route`).
2. Tahmin gününe kadar toplam satın alma sayısı (`previous_history_purchase_count`).
3. Son satın alınan biletin kabin sınıfı (`last_cabin`).
4. Geçmiş satın almalardaki Business sınıfı oranı (`business_share`).
5. Tahmin tarihinin ayı (`as_of_month`).
6. O tarihe kadar en sık satın alınan rota (`favorite_route`).
7. O tarihe kadar satın alınan farklı rota sayısı (`distinct_routes`).

Özellikler tahmin günü dahil bilinen satın alma geçmişinden hesaplanır. Kategorik alanlar one-hot encoding ile dönüştürülür; RF 100 ağaç ve `random_state=42` kullanır. En sık rota eşitliklerinde alfabetik ilk rota seçilir. Hedef satın almanın tarih, sınıf ve fiyatı modele özellik olarak verilmez.

## Karşılaştırma yöntemleri ve metrikler

- **Son rota baseline:** Son satın alınan rotayı tekrar tahmin eder.
- **Popüler rota baseline:** Eğitim örneklerinde en sık görülen hedef rotaları önerir.
- **Geçmişe dayalı Top-3 baseline:** Önce son rotayı, sonra müşterinin geçmişindeki diğer rotaları sıklık sırasıyla önerir; eksik kalan yerleri eğitim dönemindeki popüler rotalarla tamamlar. Eşit sıklıklar alfabetik sıralanır.
- **Top-1:** Gerçek hedef rotanın ilk sırada bulunma oranı.
- **Top-3:** Gerçek hedef rotanın ilk üç öneriden birinde bulunma oranı.

## Doğrulama sonuçları

| Yöntem | Top-1 | Top-3 |
|---|---:|---:|
| Son rota baseline | %35,67 | Tek öneri |
| RF: son rota | %35,67 | %58,71 |
| RF: son rota ve satın alma sayısı | %29,14 | %52,94 |
| RF: tarih ve kabin özellikleriyle | %21,03 | %50,38 |
| RF: yedi geçmiş özelliği | %32,35 | %59,83 |
| Popüler rota baseline | %1,77 | %5,32 |
| Geçmişe dayalı baseline | %35,67 | %70,99 |

Top-3 için geçmişe dayalı baseline ana aday olarak, yedi özellikli RF ise karşılaştırma için seçilmiştir. Test öncesi seçim doğrulama sonuçlarına dayanır.

## Test sonuçları

Testte RF yalnızca eğitim dönemiyle eğitilmiş haliyle sabit tutulmuş, baseline'ın popüler rota sıralaması da yalnızca eğitim döneminden alınmıştır. Her iki yöntem aynı 5.466 test örneğinde değerlendirilmiştir.

| Yöntem | Top-1 | Top-3 |
|---|---:|---:|
| Geçmişe dayalı baseline | **%36,57** | **%73,03** |
| Yedi özellikli RF | %32,29 | %60,30 |

| Tahmin anına kadar satın alma | Örnek | Baseline Top-3 | RF Top-3 |
|---|---:|---:|---:|
| 1–2 | 244 | %43,03 | %46,31 |
| 3–5 | 883 | %62,85 | %54,13 |
| 6 ve üzeri | 4.339 | %76,79 | %62,34 |

Bunlar müşteri değil, örnek sayılarıdır; aynı müşteri birden fazla örnekte bulunabilir. Küçük 1–2 satın alma grubundaki RF farkının istatistiksel güvenilirliği ölçülmemiştir.

## Yorum ve sınırlamalar

Bu deneyde geçmişe dayalı basit yöntem, genel test kümesinde hem Top-1 hem Top-3 bakımından RF'den daha başarılıdır. Bu sonuç yalnızca denenmiş özellikler, ayarlar, veri ve ayrım için geçerlidir; tüm RF modelleri hakkında genel bir hüküm değildir. Veri sentetik olduğu için sonuçlar gerçek müşteri performansını göstermez. Zaman sınırı ve aynı gün belirsizliği nedeniyle dışlanan örnekler temsil kapsamını daraltır. Güven aralıkları ve farklı zaman pencerelerinde kararlılık henüz incelenmemiştir.

Tekrarlanabilir deney kodu: `notebooks/03_random_forest_data_preparatin.ipynb`.
