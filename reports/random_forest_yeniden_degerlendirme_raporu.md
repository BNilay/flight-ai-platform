# Random Forest: 30 günlük yeniden değerlendirme

## Amaç ve düzen

Tahmin günü başında, daha önce satın alma yapmış müşterinin 30 gün içindeki ilk satın alma rotası tahmin edilir. Müşterinin yalnızca tahmin gününden önceki satın alma geçmişi girdidir. Hedef penceresi başlangıç günü dahil, 30 gün sonu hariçtir. İlk satın alma gününde birden fazla farklı rota bulunan örnekler belirsiz sayılır; aynı gün aynı rotanın birden fazla alımı tek hedef sayılır. Satın alma yapılmayan müşteriler kapsamda raporlanır, rota başarısında kullanılmaz.

Eğitim anlık görüntüleri 1 Mart, 1 Nisan, 1 Mayıs, 1 Haziran, 1 Temmuz ve 30 Temmuz 2025; doğrulama 29 Ağustos; yeniden değerlendirme 19 Ekim'dir. Eğitim hedef pencereleri doğrulama başlangıcından önce biter. Geçmişte aynı müşteri farklı eğitim tarihlerinde bulunabilir. Önceki deneylerde 2025 son döneminin sonuçları görüldüğünden bu yeniden değerlendirme tamamen bağımsız, hiç görülmemiş bir nihai test değildir.

## Veri ve yöntem

Güncel sentetik satın alma ve arama verileri kullanıldı. Eğitimde 29.009 açık hedefli örnek, doğrulamada 5.478, yeniden değerlendirmede 5.807 müşteri vardır. Tahmin anında hedef satın almayla ilişkili araması başlamış olan örnekler korunur ve ayrı incelenir; hedefe dayanarak oluşturulan bu analiz etiketi model girdisi değildir.

RF girdileri: satın alma sayısı, farklı rota sayısı, favori rota ve oranı, son satın almadan geçen gün, son rota ve çıkış şehri, ortanca fiyat, Business oranı, direkt uçuş oranı ve tahmin ayı. Son günde birden fazla rota veya şehir belirsiz işaretlenir. Kategorik özellikler eğitimde fit edilen OneHotEncoder ile kodlanır; gizli simülasyon tercihleri ve hedef bilgileri kullanılmaz.

Altı önceden belirlenmiş ayar doğrulamada denendi; 100 ağaç ve `min_samples_leaf=5`, `max_depth=None`, `max_features=sqrt` seçildi. Geçmiş baseline'ı son tekil rotayı, sonra geçmişte en sık rotaları ve kalan yerler için eğitim döneminin popüler rotalarını kullanır. Top-1 baseline geçmişte en sık rotadır. RF ve popülerlik 29 Ağustos öncesinde sabitlenmiştir; müşteri geçmişi değerlendirme anına kadar güncellenir.

## Doğrulama

Ayarlı RF Top-1 %38,83, Top-3 %62,23; en sık rota baseline Top-1 %40,03 ve geçmiş baseline Top-3 %62,52. Eşleştirilmiş müşteri bootstrap RF − baseline Top-3 farkı −0,29 yüzde puan, yaklaşık %95 aralık −1,53 ile +0,95 yüzde puandır. Bu aralık model aynı doğrulamada seçildikten sonra hesaplandığından keşifseldir.

## 19 Ekim yeniden değerlendirmesi

Geçmişi olan 14.477 müşteriden 8.621'i 30 günde satın alma yapmamış, 49'unun hedefi ilk gün birden fazla farklı rota nedeniyle belirsiz, 5.807'sinin hedefi açıktır.

| Yöntem | Top-1 | Top-3 |
|---|---:|---:|
| RF | %40,42 | %64,20 |
| Geçmiş baseline | %42,07 | %65,89 |

RF − baseline Top-3 farkı −1,69 yüzde puan, eşleştirilmiş müşteri bootstrap yaklaşık %95 aralığı −2,91 ile −0,53 yüzde puandır. Bu aralık yeniden değerlendirme dönemindeki örnekleme belirsizliğini gösterir; daha önce aynı dönemle geliştirme kararlarının etkisini veya sentetik veri sınırlamasını gidermez.

| Grup | Örnek | RF Top-3 | Baseline Top-3 |
|---|---:|---:|---:|
| 1–2 geçmiş satın alma | 1.003 | %55,63 | %41,28 |
| 3–5 geçmiş satın alma | 1.732 | %60,62 | %61,61 |
| 6 ve üzeri | 3.072 | %69,01 | %76,33 |
| Tekrar rota hedefi | 4.054 | %79,53 | %93,98 |
| Yeni rota hedefi | 1.753 | %28,75 | %0,91 |

Yeni/tekrar grubu hedef gerçekleştikten sonra bilinir; uygulamada doğrudan yöntem seçme girdisi değildir. Alt gruplar keşifseldir ve çoklu karşılaştırmaların belirsizliği ayrıca ölçülmemiştir. Önceden başlayan hedef araması 478 örnekte vardır; RF ve baseline Top-3 bu grupta %65,90, diğer 5.329 örnekte sırasıyla %64,05 ve %65,88'dir.

## Sınırlamalar ve sonraki iş

Sonuçlar satın alma yapan ve açık hedefi olan müşterilere koşulludur; satın alma olasılığı ölçülmez. Simülasyon kuralları gerçek yolcu davranışı değildir. Aynı simülatörden bağımsız tohumlarla üretilmiş, ayarlar sabitlendikten sonra bir kez kullanılan değerlendirme seti genellemeyi inceleyebilir; gerçek veri doğrulamasının yerini tutmaz. Özellik üretimi, paket sürümleri, model çıktısı ve uygulama entegrasyonu henüz üretime hazır hale getirilmemiştir.

Kod: `notebooks/09_random_forest_yeniden_degerlendirme.ipynb`.
