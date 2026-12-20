# XGBoost ile rota tahmini: deney ve karşılaştırma

## Amaç

Bu çalışmada, müşterinin geçmiş hareketlerinden sonraki rotasını tahmin etmek için XGBoost sınıflandırıcısı denenmiş ve daha önceki Random Forest (RF) sonuçlarıyla karşılaştırılmıştır. Deney, uygulamadaki çalışan RF modelinden ayrı yürütülmüştür. Sonuçlar sentetik veriye dayandığından gerçek müşteri davranışı için başarı garantisi vermez.

## Veri ve yöntem

RF deneyinde kullanılan sentetik müşteri ve satın alma verileri ile aynı özellikler ve tarih ayrımı kullanılmıştır. Her değerlendirme tarihinde yalnızca o tarihten önceki geçmiş özellik olarak kullanılır; hedef, izleyen 30 günlük dönemdeki ilk satın alma rotasıdır. Açık hedefi bulunmayan örnekler değerlendirmeye alınmamıştır. Aynı müşteri farklı tarihlerdeki örneklerde yer alabilir.

| Veri bölümü | Tarih veya kapsam | Örnek sayısı |
|---|---|---:|
| Eğitim | Mart–Temmuz 2025 arasındaki altı tarih | 29.009 |
| Doğrulama | 29 Ağustos 2025 | 5.478 |
| Sonraki dönem | 19 Ekim 2025 | 5.807 |

Eğitimde 130 farklı hedef rota bulunmaktadır; doğrulama ve sonraki dönemde eğitimde görülmemiş hedef rota bulunmamıştır. Kategorik özellikler one-hot kodlanmış, sayısal özelliklerle birlikte modele verilmiştir. XGBoost deneyi ayrı bir Python ortamında çalıştırılmıştır; paket sürümleri ve bazı veri gösterimleri RF deneyindekilerden farklıdır. Bu nedenle karşılaştırma aynı kaynak veriye, özelliklere ve bölümlere dayansa da hesaplama ortamları birebir aynı değildir.

**Top-1**, doğru rotanın modelin ilk tahmini olma oranıdır. **Top-3** ise doğru rotanın ilk üç tahminden biri olma oranıdır. Oranlar, ilgili bölümde açık hedefi bulunan örnekler üzerinden hesaplanmıştır.

## Doğrulama ve ayar seçimi

Üç XGBoost ayarı denenmiştir. Her birinde öğrenme oranı 0,1 olarak tutulmuş; ağaç sayısı ve en büyük ağaç derinliği değiştirilmiştir.

| Ayar | Ağaç sayısı | En büyük derinlik | Top-1 | Top-3 |
|---|---:|---:|---:|---:|
| Sade | 100 | 3 | %37,73 | %61,04 |
| Orta | 100 | 5 | %35,49 | %59,20 |
| Daha fazla ağaç | 200 | 5 | %33,50 | %57,39 |

Doğrulamada Top-3 değeri en yüksek olan **sade ayar** seçilmiştir. Eşitlik olsaydı Top-1 kullanılacaktı. Aynı doğrulama bölümünde önceki RF sonucu Top-1 için %38,83 ve Top-3 için %62,23'tür. Geçmişe dayalı karşılaştırmada Top-1 %40,03, Top-3 %62,52'dir; bu iki ölçüm için kullanılan basit sıralama kuralları aynı değildir.

## Sonraki dönem karşılaştırması

Seçilen XGBoost ayarı, doğrulama verisi eğitime eklenmeden yeniden eğitilmiş ve sonraki dönemde değerlendirilmiştir.

| Yöntem | Top-1 | Top-3 |
|---|---:|---:|
| XGBoost — seçilen sade ayar | %39,56 | %62,55 |
| Random Forest | %40,42 | %64,20 |
| Geçmişe dayalı karşılaştırma | %42,07 | %65,89 |

Bu deneyde XGBoost'un Top-3 sonucu RF'den 1,65 yüzde puan, Top-1 sonucu ise 0,86 yüzde puan daha düşüktür. Bu farklar için istatistiksel anlamlılık hesabı yapılmamıştır. Yalnızca üç ayar denendiğinden, sonuç bütün XGBoost modellerinin RF'den daha düşük performans göstereceği anlamına gelmez.

## Değerlendirme ve sınırlılıklar

19 Ekim dönemi önceki çalışmalarda da incelendiği için bağımsız bir nihai test olarak değerlendirilmemelidir. Ayrıca sonuçlar, sonraki 30 gün içinde açık hedefi olan müşteriler için geçerlidir; satın alma yapmayan tüm müşterileri temsil etmez. Daha güçlü bir değerlendirme için daha önce model ve karar süreçlerinde kullanılmamış, daha sonraki bir dönem ve aynı yazılım ortamında tekrarlanmış karşılaştırmalar yararlı olacaktır.

Bu sonuçlara dayanarak uygulamanın mevcut RF modelini değiştirmek için yeterli gerekçe bulunmamaktadır. XGBoost burada karşılaştırma amaçlı bir deney olarak kalmıştır.

## Deneyin tekrarı

Deney kodu [experiment_xgboost.py](../src/route_recommendation/experiment_xgboost.py), önceki sonuçlar ise [RF yeniden değerlendirme raporu](random_forest_yeniden_degerlendirme_raporu.md) içindedir. Deney ortamında XGBoost 3.4.1, NumPy 2.5.5, pandas 3.1.2 ve scikit-learn 1.10.0 kullanılmıştır. Ortam ve veri dosyaları mevcutsa PowerShell'de üç ayar şu komutla denenebilir:

```powershell
.\.tmp\xgboost-experiment-venv\Scripts\python.exe src/route_recommendation/experiment_xgboost.py
```

Seçilmiş sade ayarı yeniden eğitip sonraki dönemi de değerlendirmek için aynı komutun sonuna `--selected-only` eklenir. Sonuçlar terminale yazdırılır; kod sonuç dosyası veya model kaydetmez. `.tmp` altındaki ortam geçici olduğundan başka bir bilgisayarda yeniden oluşturulması gerekebilir.
