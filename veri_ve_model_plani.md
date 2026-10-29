# Bitirme Projesi: Veri ve Model Planı

Kişiselleştirilmiş uçak bileti uygulaması. Bu doküman veri tablolarının yapısını, sentetik veri üretim planını, eğitim tablosunun nasıl türetileceğini ve modelin nasıl kurulacağını özetler.

---

## 1. Proje özeti

- **Uygulama:** Uçuş arama ve bilet satın alma yapılabilen, kişiselleştirilmiş öneri sunan web uygulaması.
- **Backend:** C#, ASP.NET Core Web API, PostgreSQL, EF Core. Mimari: modüler monolith + Clean Architecture.
- **ML tarafı:** Python (pandas, scikit-learn). Model sonradan ONNX veya küçük bir Python servisi olarak ASP.NET Core'a entegre edilecek.
- **Başarı kriterleri:** (1) arama ve satın alma akışı çalışır, (2) backend servisleri tamamlanır, (3) seyahat verileri analiz edilir, (4) öneri modeli oluşturulur, (5) model çıktıları uygulamaya entegre edilip kullanıcıya kişiselleştirilmiş öneri sunulur.
- **Çalışma sırası:** Önce veri ve model, sonra web (backend, entegrasyon).

---

## 2. Modelin ne öğrendiği ve ne tahmin ettiği

Üç ayrı iş vardır:

| İş | Tür | Ne yapar |
|---|---|---|
| Kullanıcı segmentasyonu | Denetimsiz (K-Means) | Benzer kullanıcıları gruplar. Çıktısı (segment) ana modele özellik olarak girer. |
| **Uçuş önerisi (ana model)** | Denetimli, ikili sınıflandırma | "Bu kullanıcı bu uçuşu satın alır mı?" sorusuna olasılık üretir. Olasılığa göre sıralanıp Top-N önerilir. |
| Kampanya önerisi | Sonraya bırakıldı | Ana model bittikten sonra eklenecek (propensity modeli ya da segment + tahmin edilen rotadan türetme). |

### Ana modelin tanımı

- **Örnek (satır):** Bir (kullanıcı, uçuş) çifti.
- **Hedef (y):** Kullanıcı o uçuşu satın aldıysa 1, almadıysa 0.
- **Girdi (X):** Kullanıcı özellikleri + uçuş özellikleri + eşleşme özellikleri.
- **Çıktı:** `predict_proba` ile satın alma olasılığı; aday uçuşlar bu olasılığa göre sıralanır.

### Basit örnek (kullanıcı: Ayşe, ortalama harcama 850 TL, hep ekonomi, İstanbul-Ankara'yı 4 kez almış)

| uçuş | fiyat / ortalama | rota daha önce alınmış mı | sınıf tercihine uygun mu | y |
|---|---|---|---|---|
| F101 İstanbul-Ankara Ekonomi 800 TL | 0,94 | 1 | 1 | 1 |
| F102 İstanbul-Ankara Business 1500 TL | 1,76 | 1 | 0 | 0 |
| F103 İstanbul-İzmir Ekonomi 700 TL | 0,82 | 0 | 1 | 0 |
| F104 İstanbul-Londra Ekonomi 5000 TL | 5,88 | 0 | 1 | 0 |

---

## 3. Veri tabloları

Veri üreticinin ürettiği tek bir ham veri seti vardır. Eğitim tablosu bu veriden kodla türetilir (ayrıca veri üretilmez).

### users
| Kolon | Açıklama |
|---|---|
| user_id | Birincil anahtar |
| age_group | Yaş grubu |
| home_city | Ev şehri |
| signup_date | Kayıt tarihi |

### flights
Her satır bir **uçuş teklifi** (uçuş + sınıf). Satın alınmayan uçuşlar da burada durur; negatif örnekler buradan seçilir.

| Kolon | Açıklama |
|---|---|
| flight_id | Birincil anahtar |
| origin, destination | Kalkış ve varış |
| departure_datetime | Kalkış zamanı |
| duration_min | Süre (dakika) |
| stops | Aktarma sayısı |
| cabin_class | Ekonomi / Business |
| price | Fiyat |

### bookings
| Kolon | Açıklama |
|---|---|
| booking_id | Birincil anahtar |
| user_id | users tablosuna referans |
| flight_id | flights tablosuna referans |
| booking_datetime | Satın alma zamanı |
| passenger_count | Yolcu sayısı |
| paid_price | Ödenen fiyat |

### Sonraya bırakılanlar
- `campaigns`, `campaign_responses`: ana model tamamlandıktan sonra eklenecek.

### Gizli doğrulama dosyası
- `_ground_truth.csv` (user_id, gizli_tip): yalnızca sonradan doğrulama içindir. Model ve K-Means bu dosyayı görmez, gizli tip etiketi ham tablolara yazılmaz.

---

## 4. Sentetik veri planı

### Genel çerçeve

| Konu | Karar |
|---|---|
| Kapsam | Tek havayolu, yaklaşık 30 yönlü rota (çoğu yurt içi, birkaç yurt dışı) |
| Zaman aralığı | 24 ay |
| Kullanıcı | ~15.000 |
| Uçuş teklifi | ~60-100 bin (rota başına günde 2-4 uçuş, farklı saat/fiyat/sınıf) |
| Satın alma | ~100 bin (kullanıcı başı ortalama 6-7, dengesiz dağılım) |
| Zaman ayrımı | İlk 18 ay eğitim, sonraki 3 ay doğrulama, son 3 ay test |

### Gizli kullanıcı tipleri

| Tip | Oran | Sınıf | Fiyat | Sıklık (24 ay) | Rota ve zaman davranışı |
|---|---|---|---|---|---|
| Bütçe odaklı | %35 | Ekonomi | Düşük, aktarmayı kabul eder | 2-5 | Yaz ve bayramda yoğun, esnek tarih |
| Sık iş seyahati | %20 | Çoğu ekonomi, ara sıra business | Orta | 15-40 | 1-3 sabit rota, hafta içi sabah/akşam |
| Tatilci/aile | %30 | Ekonomi | Orta | 3-8 | Yaz/bayram, uzak rotalar, yolcu sayısı 2-4 |
| Yüksek harcayan | %15 | Business ağırlıklı | Yüksek | 6-20 | Uluslararası ve uzun rotalar, aktarmasız |

Bu tipler, K-Means'in bulması beklenen segmentlerden ayrı tutulur. K-Means'in bunları kendisi yeniden keşfetmesi doğrulama kontrolüdür.

### Bir satın almanın üretim kuralı

1. **Tarih:** Kullanıcının tipine ve mevsime göre seç.
2. **Rota:** %70 kullanıcının favori rotalarından (ev şehri + 2-3 favori), %30 herhangi bir rota (gürültü).
3. **Uçuş teklifi:** O rotada ±3 gün içindeki uçuşlar arasından, tipin tercihlerine (sınıf, fiyat, aktarma, saat) göre ağırlıklı seç. Tercihlere %10-20 sapma ekle.
4. **Yolcu sayısı:** Tipe göre.

### Dikkat edilecekler

- Aynı rota ve aynı güne birden çok uçuş üret (negatif örnekleyecek aday kalsın).
- Her kullanıcının en az 3 satın alması olsun. Dağılım dengesiz kalabilir (bazıları 1-2, bazıları 30 kez uçar).
- Fiyat rota mesafesi, sınıf, mevsim ve gürültüyle belirlensin.
- Sentetik verinin sınırlılığı (model üretim kurallarını geri öğrenebilir) tezde açıkça yazılacak.

### Ölçek ayarı (önce küçük, sonra büyük)

| Ayar | Küçük (geliştirme) | Büyük (final) |
|---|---|---|
| Kullanıcı sayısı | 3.000 | 15.000 |
| Rota sayısı | 10 | 30 |
| Süre | 24 ay | 24 ay |
| Seed | 42 | 42 |

Akış: küçük veriyle uçtan uca çalıştır, sağlık kontrollerini yap, hataları düzelt, sonra ölçek ayarını büyüğe çevirip bir kez çalıştır. Küçük sürümün amacı performans ölçmek değil, boru hattının doğru çalıştığını görmektir.

### Üretim sonrası sağlık kontrolleri

1. Kullanıcı başına satın alma dağılımı gerçekçi mi?
2. Mevsimsel desen görülüyor mu (yaz tepesi)?
3. Popülerlik baseline'ının Precision@5 değeri makul mü? (Çok yüksekse veri fazla kolay, çok düşükse fazla gürültülü.)
4. K-Means kümeleri gizli tiplerle belirgin ama tam olmayan şekilde örtüşüyor mu?

---

## 5. Eğitim tablosunun türetilmesi

Veri üretici yalnızca `users`, `flights`, `bookings` üretir. Eğitim tablosu ayrı bir scriptle oluşur.

### Pozitif ve negatif örnekler

- **Pozitif (y=1):** `bookings` tablosundaki her satın alma.
- **Negatif (y=0):** Her pozitif için 3-5 negatif, `flights` tablosundan örneklenir.
  - **%70 zor negatif:** Aynı kalkış–varış ve ±3 gün içindeki, satın alınmamış diğer uçuşlar (aynı aramada gösterilmiş alternatifler gibi).
  - **%30 rastgele (başka rota):** Modelin rota tercihini öğrenebilmesi için.
- Negatif örnekleme stratejisi raporda açıkça yazılacak. Tamamen rastgele negatifler çok kolay olduğu için metrikleri şişirir.
- İsteğe bağlı deney (Sprint 6): "rastgele negatif" ile "aday kümesi negatifi" karşılaştırması (ablation).

### Özellikler

**Kullanıcı özellikleri** (yalnızca ilgili tarihe kadarki geçmişten hesaplanır):
- segment (K-Means), satın alma sıklığı, ortalama ödenen fiyat, en çok tercih edilen sınıf, rota geçmişi, ortalama yolcu sayısı.

**Uçuş özellikleri:**
- rota, fiyat, aktarma sayısı, sınıf, süre, ay/sezon, haftanın günü, günün saati.

**Eşleşme özellikleri** (modelin asıl öğrendiği kısım):
- fiyat / kullanıcının ortalama fiyatı
- bu rota kullanıcının geçmişinde var mı (ve kaç kez)
- sınıf tercihe uygun mu
- aktarma sayısı kullanıcının tercihine uygun mu

### Veri sızıntısını önleme

- Zamana göre böl: eğitim (ilk 18 ay), doğrulama (sonraki 3 ay), test (son 3 ay).
- Kullanıcı özellikleri her örnek için yalnızca **o satın almanın tarihinden önceki** geçmişten hesaplanır.
- Rastgele train/test bölme kullanılmaz.

---

## 6. Model planı

### Baseline'lar (modelin geçmesi gereken çıta)

1. **Popülerlik tabanlı:** En çok satın alınan uçuş/rotaları öner.
2. **Kural tabanlı:** Kullanıcının en sık aldığı rota ve sınıfa göre öner.
3. **Cosine similarity tabanlı:** One-Hot + fiyat ölçekleme ile benzerlik.

### Öğrenen modeller

1. **Logistic Regression** (baseline sınıflandırıcı)
2. **Random Forest**
3. **Gradient Boosting** (LightGBM veya XGBoost)

Gerekirse `class_weight` ile dengesizlik yönetilir; hiperparametre için GridSearchCV ve zamana duyarlı doğrulama kullanılır.

### Değerlendirme

- **Sınıflandırma metrikleri:** PR-AUC, ROC-AUC, F1, Precision, Recall. **Accuracy kullanılmaz** (negatifler çok olduğu için yanıltıcıdır).
- **Sıralama metrikleri (asıl başarı ölçütü):** Precision@K, Recall@K, HitRate@K, NDCG@K.
- Aday kümesinin büyüklüğü raporlanır ve tüm baseline'lar aynı aday kümesinde değerlendirilir.
- Ek analizler: özellik önemi, ablation (hangi özellik ne kadar katkı veriyor), segmente göre performans.

### Uygulamada kullanım

- Kullanıcı için aday uçuşlar üretilir (örneğin sık kullandığı kalkış noktası ve yakın tarihler). **Aday üretimi eğitimdekiyle aynı kuralla yapılmalıdır** (eğitim/kullanım uyuşmazlığını önlemek için).
- Her aday için aynı özellikler hesaplanır, model olasılık verir, en yüksek N uçuş gösterilir.
- Entegrasyon: ONNX veya küçük Python servisi, ASP.NET Core Personalization modülü üzerinden `GET /recommendations/{userId}`.

---

## 7. Kod ve klasör yapısı

```
proje/
  src/
    config.py                 # ölçek ayarları, tip oranları, seed
    generate_data.py          # users, flights, bookings üretimi
    build_training_table.py   # negatif örnekleme, özellik çıkarımı, zaman ayrımı
    metrics.py                # Precision@K, Recall@K, HitRate@K, NDCG@K
  notebooks/
    01_eda.ipynb
    02_segmentation_baselines.ipynb
    03_model_experiments.ipynb
  data/
    small/
    full/
  requirements.txt
```

- Tekrar çalıştırılacak ve kritik mantık (veri üretimi, eğitim tablosu, metrikler) `.py` dosyalarında tutulur.
- Keşif, grafikler ve deneyler notebook'larda yapılır; mantık `src/` içinden `import` edilir.
- Notebook başında `%load_ext autoreload` ve `%autoreload 2`, seed ayarı (`random.seed(42)`, `numpy.random.seed(42)`).
- Teslim öncesi "Restart Kernel and Run All" ile baştan sona doğrulama.
- Python 3.10+, sanal ortam (venv), Git. PyCharm Community Jupyter'ı desteklemez; Professional ya da ayrı JupyterLab kullanılabilir.

---

## 8. Sprint planı (model önce, web sonra)

| Sprint | Hafta | İçerik |
|---|---|---|
| 1 | 1-2 | Veri şeması, sentetik veri üretici, veritabanına yükleme, EDA |
| 2 | 3-4 | Kullanıcı özellikleri, K-Means, baseline'lar, değerlendirme çerçevesi |
| 3 | 5-6 | Öneri modeli (negative sampling, sınıflandırıcılar, özellik önemi), .NET'ten çağrı denemesi |
| 4 | 7-8 | Çekirdek backend (arama, rezervasyon, bilet, simüle ödeme, auth) |
| 5 | 9-10 | Entegrasyon (`/recommendations/{userId}`, arayüzde kişiselleştirilmiş bölüm); kampanya önerisi |
| 6 | 11-12 | Sağlamlaştırma, ablation, tez/rapor, demo |

Not: Sprint 3'e sıkı bir bitiş tarihi konulmalı. Model beklenenden zayıfsa baseline'ı geçen en iyi hali alınıp Sprint 4'e geçilmeli.

---

## 9. Ara rapor için literatür notları

Okunup künyesi doğrulanacak kaynaklar:

- Kan, Wong, Chau. *A Personalized Flight Recommender System Based on Link Prediction in Aviation Data.* IEEE Access, 2024. (Link prediction + K-Means + CNN; tam metin okunmalı: veri seti, değerlendirme yöntemi, sınırlılıklar.)
- Reniers ve arkadaşları, 2018. *Predicting user flight preferences in an airline E-shop.* (Kullanıcı–ürün çapraz özellikleri, Ranking SVM.)
- Amadeus, CEUR-WS Vol-2222. (Seçim modelleri ve öneri sistemleri, havayolu güzergâh seçimi.)
- Chaudhari, Thakkar. *A Comprehensive Survey on Travel Recommender Systems.* 2020.
- Koren, Bell, Volinsky. *Matrix Factorization Techniques for Recommender Systems.* IEEE Computer, 2009.
- Ji, Sun, Zhang, Li. *A Critical Study on Data Leakage in Recommender System Offline Evaluation.* (Zamana göre ayrımın gerekçesi.)
- Gusak ve arkadaşları, 2025. *Time to Split: Exploring Data Splitting Strategies for Offline Evaluation of Sequential Recommenders.*

Her kaynak için not tablosu tutulacak: ne yaptı, hangi veri, hangi metrik, benim projemden farkı ne.

---

## 10. Açık kararlar ve riskler

- [ ] Python ortamı ve IDE kesinleşecek (PyCharm Professional/Community, JupyterLab).
- [ ] Rota listesi (30 rota) ve fiyat modeli belirlenecek.
- [ ] Gizli tiplerin parametreleri (olasılık dağılımları) `config.py` içinde yazılacak.
- [ ] Sentetik veri sınırlılığı tezde açıkça belirtilecek.
- [ ] Kampanya önerisi için yaklaşım (propensity modeli mi, türetme mi) Sprint 5'te netleşecek.
- **Risk:** Veri üretimi gecikirse ML tarafının tamamı kayar; Sprint 1'in önceliği veri üreticidir.
- **Risk:** Zor negatif oranı çok düşükse metrikler şişer; oran ve strateji raporda açıkça yazılmalı.
