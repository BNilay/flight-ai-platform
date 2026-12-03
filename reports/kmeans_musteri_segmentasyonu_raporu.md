# K-Means müşteri segmentasyonu: ilk deney

## Amaç ve veri

Güncel sentetik satın alma geçmişinden benzer davranış gösteren müşterilerin yorumlanabilir kümeler oluşturup oluşturmadığını incelemek. `full_purchase_history.csv` kayıtlarından 28 Ağustos 2025 dahil öncesi kullanıldı. Bu tarihe kadar bilinen 15.000 müşteriden 14.107'sinin satın alma geçmişi var; 893 geçmişsiz müşteriye segment atanmadı. Eğitim geçmişi 63.792 satın alma içeriyor.

## Özellikler ve ön işleme

Müşteri başına satın alma sayısı, farklı rota sayısı, ortanca bilet fiyatı, ortalama uçuş süresi, Business sınıfı satın alma oranı ve direkt uçuş oranı hesaplandı. Gizli simülasyon parametreleri modele verilmedi. Fiyatın sağa çarpıklığı nedeniyle ham fiyat ve `log1p` fiyat karşılaştırıldı; ardından `StandardScaler` uygulandı. Satın alma sayısı–rota sayısı korelasyonu 0,68; fiyat–Business oranı 0,82; süre–direkt oranı −0,72 bulundu. İlişkili özelliklerin birlikte kullanımı kümelerde bazı davranışlara daha fazla ağırlık verebilir.

## Deney ve küme seçimi

Üç yaklaşım 2–6 kümede denendi: ham fiyat ve altı özellik; log fiyat ve altı özellik; log fiyat ve üç azaltılmış özellik. K-Means `n_init=10`, `random_state=42` ile çalıştırıldı. Silhouette aynı sabit 3.000 müşteri örnekleminde yaklaşık hesaplandı; farklı özellik uzayları arasında skorlar tek başına karar ölçütü değildir.

| Yaklaşım | Küme | Yaklaşık silhouette | En küçük / en büyük küme |
|---|---:|---:|---:|
| Ham fiyat, altı özellik | 2 | 0,401 | 1.672 / 12.435 |
| Log fiyat, altı özellik | 4 | 0,314 | 1.758 / 5.175 |
| Log fiyat, üç özellik | 4 | 0,376 | 1.925 / 5.542 |

Ham fiyatlı iki küme büyük ölçüde fiyat ve Business oranıyla ayrıldı. Log fiyatlı dört küme; fiyat, direkt uçuş ve satın alma sıklığı bakımından farklı profiller verdiği için yorumlanabilir **ilk aday** olarak ele alındı. Bu seçim üstünlük kanıtı veya nihai uygulama kararı değildir.

## Dört kümelik adayın profili

Fiyat, müşteri bazındaki ortanca fiyatların küme içi ortancasıdır; oranlar müşteri oranlarının küme içi ortalamasıdır.

| Küme | Müşteri | Ortanca fiyat | Ort. satın alma | Business oranı | Direkt oranı | Ort. süre saat |
|---|---:|---:|---:|---:|---:|---:|
| 0 | 5.175 | 5.868 | 2,62 | %3 | %9 | 11,90 |
| 1 | 3.409 | 4.350 | 2,78 | %3 | %69 | 4,34 |
| 2 | 1.758 | 27.811 | 4,51 | %67 | %35 | 8,99 |
| 3 | 3.765 | 5.540 | 8,72 | %12 | %36 | 8,01 |

Bu isimlendirmeler müşteri gerçekliğini değil, sentetik verideki grup özetlerini ifade eder. Tek satın alması olan 2.274 müşteride bireysel tercihler sınırlı bilgiye dayanır.

## Kararlılık ve sınırlamalar

Dört kümelik aday farklı rastgele başlangıçlarla (`1, 7, 21, 99, 123`) tekrar eğitildi; 42 referansına göre ARI 0,9983–1,0000 aralığındaydı. Bu yalnızca aynı veri ve ön işlemede başlangıca karşı kararlılığı gösterir; farklı zamanlarda veya yeni müşterilerde kararlılık ölçülmemiştir. Silhouette, segmentlerin iş açısından yararlı olduğunu kanıtlamaz. Özellikler satın alma sayısına göre farklı güvenilirliktedir ve K-Means küresel benzerlik varsayımına duyarlıdır.

## Uygulamadaki rolü

İlk aşamada segmentler keşifsel analiz ve raporlama için kullanılmalıdır. Öneri sıralamasına segment bilgisini eklemek, ancak zaman açısından uygun bir deneyde mevcut sıralama yöntemine katkısı gösterilirse değerlendirilecektir. Geçmişsiz müşteriler için ayrı başlangıç sıralaması gerekir.

Tekrarlanabilir kod: `notebooks/08_kmeans_musteri_segmentasyonu.ipynb`.
