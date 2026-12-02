# Apriori ile alternatif rota önerisi

## Amaç

Müşterinin satın alma geçmişinde henüz bulunmayan rotalardan en fazla üçünü önermek; Apriori kurallarını aynı çıkış şehrindeki popüler rotaları öneren basit yöntemle karşılaştırmak.

## Veri ve kurallar

Güncel `data/processed/customer_simulation/full_purchase_history.csv` kullanıldı. 28 Ağustos 2025 dahil öncesindeki 63.792 satın almadan 14.107 müşteri sepeti oluşturuldu. Her sepet müşterinin farklı rotalarını bir kez içerir; tek rotalı sepetler de support paydasına katılır. Toplam 130 rota ve 587 gözlenen rota çifti vardır.

Bir rota → bir rota kuralları eğitim sepetlerindeki çiftlerden çıkarıldı; genel amaçlı ve daha büyük kümeleri de bulan bir Apriori uygulaması değildir. Support, confidence ve lift hesaplandı. Doğrulamada %0,1, %0,2, %0,5 ve %1 minimum support incelendi. Test öncesinde %0,2 sabitlendi: bu eşikte 461 çift ve 922 yönlü kural vardır. %0,1 ve %0,2 doğrulama başarıları birbirine yakındı; %0,2 daha az kural üretir.

Apriori, müşterinin geçmiş rotalarına uyan kurallardan geçmişte bulunmayan adayları confidence ve support sırasıyla en fazla üç adet önerir. Aynı aday için en yüksek kural skoru alınır. Baseline, son satın alma günündeki rotanın çıkış şehrinden eğitimde popüler olan, müşterinin henüz satın almadığı en fazla üç rota önerir. Popülerlik eğitim sepetlerindeki müşteri sayısına dayanır.

## Değerlendirme

Kurallar ve popülerlik yalnızca eğitim dönemi kullanılarak sabitlendi. Doğrulama 29 Ağustos–18 Ekim, test 19 Ekim–30 Aralık 2025 tarihleri arasındadır. Değerlendirme hedef satın alma gününün başında yapılır; müşteri geçmişine yalnızca önceki günlerin satın almaları alınır. Hedef ve önceki satın alma gününde tek kayıt bulunan, geçmişi olan örnekler iki yöntemin aynı örneklerde karşılaştırılması için kullanılır. Bir müşterinin birden çok örneği olabilir.

Yeni rota Hit@3, hedefin müşteri geçmişinde bulunmadığı örneklerde hedefin ilk üç öneride bulunma oranıdır. Tüm örneklerde Hit@3 ve en az bir öneri sunulabilen örneklerin oranı (kapsam) ayrıca raporlanır. Tekrar rotalar özellikle öneri listesinden çıkarıldığı için tekrar satın alımlarda doğru tahmin mümkün değildir.

## Bulgular

Doğrulamada karşılaştırılabilir 12.872 örnekten 4.013'ünde hedef yeni rotadır. Bu yeni hedeflerde Apriori %60,80, aynı çıkış şehri baseline'ı %60,98 Hit@3 elde etti. %0,2 eşiğinde 922 kuralın tamamı aynı çıkış şehrine ait rotaları ilişkilendirdi. Yeni hedeflerde yalnız Apriori'nin bildiği 128, yalnız baseline'ın bildiği 135 örnek vardı.

| Test sonucu | Apriori | Aynı şehir popüler baseline |
|---|---:|---:|
| Yeni rota hedefleri Hit@3 — 3.696 örnek | %62,31 | %62,09 |
| Tüm örnekler Hit@3 — 13.408 örnek | %17,18 | %17,12 |
| En az bir öneri kapsamı | %99,28 | %99,28 |

Yeni rota hedeflerinde Apriori 2.303, baseline 2.295 isabet sağlamıştır. Yalnız Apriori'nin bildiği 121, yalnız baseline'ın bildiği 113 örnek vardır. Apriori 96 test örneğinde öneri üretememiştir. Farkın istatistiksel belirsizliği ölçülmemiştir; bu küçük fark üstünlük kanıtı değildir.

## Yorum ve sınırlamalar

Bu deneyde Apriori, güçlü bir çıkış şehri baseline'ına belirgin üstünlük göstermedi. Simülatörde müşterilerin rotalarının ev şehirleri üzerinden üretilmesi, aynı şehir kurallarının baskın olmasının olası açıklamasıdır. Veri sentetiktir ve sonuçlar gerçek yolculara genellenemez. Değerlendirme yalnızca daha sonra satın alma yapılan günlerde, günün başındaki geçmişe göre yapılır; uygulamada gelecekte satın alma yapılacak gün bilinmez. Gerçek gösterim anlarına göre ayrıca değerlendirme gerekir. Müşteri başına birden çok örnek bulunması, eşik arayışı ve güven aralıklarının yokluğu da yorumu sınırlar.

Kod: `notebooks/05_apriori_rota_onerisi.ipynb`, `notebooks/06_apriori_kural_analizi.ipynb`, `notebooks/07_apriori_dogrulama.ipynb`.
