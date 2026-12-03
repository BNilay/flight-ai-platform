# Apriori: 30 günlük yeniden değerlendirme

## Amaç ve senaryo

Tahmin gününün başında satın alma geçmişi bulunan müşteriye daha önce satın almadığı rotalar önerilir; sonraki 30 gündeki ilk satın alma rotası değerlendirilir. Tahmin günü ve sonrasındaki bilgiler geçmişe alınmaz. İlk satın alma gününde farklı rotalar varsa hedef belirsizdir; satın alma olmayan müşteriler kapsamda sayılır, başarı hesabına alınmaz.

## Yöntem

Kurallar 29 Ağustos 2025 öncesindeki 14.107 müşteri sepetinden, %0,2 minimum support ile çıkarıldı. Bir rota → bir rota olmak üzere 922 yönlü kural var. Adaylar en yüksek confidence, support ve alfabetik sıralamayla seçilir; geçmiş rotalar dışlanır. Saf Apriori üçten az öneri döndürebilir. Tamamlayıcılı sürüm eğitimde popüler yeni rotalarla doldurur. Aynı şehir baseline'ı son satın alma gününün tekil çıkış şehrindeki, eğitim sepetlerinde müşteriler arasında popüler yeni rotaları önerir. Belirsiz çıkışta öneri üretmez. Geçmiş baseline'ı tekrar rotaları da içerir; başka bir görevi ölçer.

## Doğrulama: 29 Ağustos 2025

14.107 geçmişli müşteriden 8.587'si 30 günde satın almadı, 42'sinin hedefi belirsiz, 5.478'inin hedefi açıktır. Bu açık hedeflerden 1.910'u yeni rotadır.

| Yöntem | Yeni rota Hit@3 | Tüm açık hedef Hit@3 | En az bir öneri | Üç öneri |
|---|---:|---:|---:|---:|
| Saf Apriori | %60,10 | %20,96 | %99,71 | %92,79 |
| Tamamlayıcılı Apriori | %60,10 | %20,96 | %100 | %100 |
| Aynı şehir popüler yeni rota | %59,69 | %20,81 | %99,71 | %92,88 |
| Geçmiş baseline | %1,31 | %62,49 | %100 | %100 |

## Sonraki dönem: 19 Ekim 2025

Bu dönem önceki deneylerde görüldüğü için bağımsız nihai test değildir. Kurallar ve ayarlar değiştirilmedi. 14.477 geçmişli müşteriden 8.621'i satın almadı, 49 hedef belirsizdi ve 5.807 hedef açıktı. Açık hedeflerden 1.753'ü yeni rotadır.

| Yöntem | Yeni rota Hit@3 | Tüm açık hedef Hit@3 | En az bir öneri | Üç öneri |
|---|---:|---:|---:|---:|
| Saf Apriori | %62,07 | %18,74 | %99,52 | %90,99 |
| Tamamlayıcılı Apriori | %62,07 | %18,74 | %100 | %100 |
| Aynı şehir popüler yeni rota | %61,78 | %18,65 | %99,52 | %91,05 |
| Geçmiş baseline | %1,25 | %65,99 | %100 | %100 |

Saf Apriori yeni rota hedeflerinde 1–2 geçmiş satın alımda %56,83 (600 hedef), 3–5'te %63,27 (637 hedef), 6 ve üzerindeyse %66,67 (516 hedef) Hit@3 elde etti. Hedef satın almayla ilişkili arama önceden başlayan 145 yeni hedefte %57,93; diğer 1.608 yeni hedefte %62,44 elde edildi. Alt grup sonuçları keşifseldir; farkların belirsizliği henüz ölçülmedi. Hedef araması işareti sonradan hesaplanır ve model girdisi değildir.

## Yorum ve sınırlamalar

Apriori ile aynı şehir baseline'ı arasında küçük fark vardır; üstünlük kanıtlanmamıştır. Tamamlayıcı popülerlik üç öneri kapsamını artırmış fakat doğrulama ve sonraki dönem Hit@3 değerlerini değiştirmemiştir. Yeni rota hedefleri sonradan bilinir; tüm müşterilerin %62'sine başarılı öneri yapıldığı anlamına gelmez. Sentetik müşteri üretimi aynı çıkış şehri ilişkilerini güçlendirir. Güven aralığı ve farklı tohumlarla bağımsız değerlendirme henüz yoktur. Geçmiş baseline popülerliği bu notebook'ta müşteri sepeti sayısına, RF notebook'unda satın alma sayısına dayanır; bu nedenle sonuçlar tam aynı yöntem olarak kıyaslanmamalıdır.

Kod: `notebooks/10_apriori_yeniden_degerlendirme.ipynb`.
