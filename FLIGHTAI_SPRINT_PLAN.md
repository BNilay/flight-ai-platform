# FlightAI — 8 Haftalık Sprint Planı

> **Proje:** Makine Öğrenmesi Destekli Kişiselleştirilmiş Uçuş Rezervasyon ve Öneri Sistemi  
> **Süre:** 8 hafta · 4 sprint (2 haftalık)  
> **Yaklaşım:** Önce veri ve ML modeli, ardından backend ve kullanıcı arayüzü; erken entegrasyon testi  
> **Ana ML görevi:** Kullanıcıya gösterilen aday uçuşlar için satın alma olasılığı tahmini ve Top-N öneri

## 1. Proje hedefi

Kullanıcıların uçuş arayabildiği, rezervasyon oluşturabildiği ve simüle ödeme ile bilet alabildiği web tabanlı bir uygulama geliştirmek. Sistem, kullanıcının geçmiş seyahat alışkanlıkları ile mevcut arama koşullarını birlikte değerlendirerek uçuşları kişiselleştirilmiş biçimde sıralayacaktır.

- **Tahmin birimi:** Bir arama oturumunda (`SearchSession`) kullanıcıya gösterilen aday uçuş (`FlightImpression`).
- **Hedef değişken (`y`):** `is_booked` — gösterilen uçuş satın alındıysa `1`, alınmadıysa `0`.
- **Öneri çıktısı:** Kullanıcıya uygun aday uçuşların model skoruna göre Top-N sıralanması.
- **Yardımcı yaklaşım:** K-Means ile kullanıcı segmentasyonu; segmente dayalı basit kampanya kuralları.
- **Veri sınırı:** Sentetik kullanıcı etkileşimlerinden öğrenilen başarı, gerçek kullanıcı davranışı üzerinde doğrulanmış başarı olarak sunulmayacaktır.

## 2. Teknoloji yığını

| Katman | Teknoloji |
| --- | --- |
| Backend | C#, ASP.NET Core Web API |
| Veritabanı | PostgreSQL, Entity Framework Core |
| Kimlik doğrulama | JWT |
| Veri işleme ve ML | Python, Pandas, Scikit-learn, LightGBM (alternatif: Random Forest) |
| Model servisi | Python REST API (ör. FastAPI) |
| API dokümantasyonu/test | Swagger / OpenAPI, otomatik testler |
| Ön yüz | Proje kapsamına uygun web arayüzü (teknoloji uygulama sırasında netleştirilecek) |

## 3. Sprint özeti

| Sprint | Hafta | Odak | Sprint sonunda beklenen çıktı |
| --- | --- | --- | --- |
| **Sprint 1** | 1–2 | Veri tasarımı, sentetik veri, temel altyapı | Tutarlı veri seti, PostgreSQL ve API iskeleti |
| **Sprint 2** | 3–4 | Baseline, segmentasyon, ML, Python API | Değerlendirilmiş öneri modeli ve çalışan tahmin API'si |
| **Sprint 3** | 5–6 | Çekirdek backend ve ML entegrasyonu | Uçuş arama/rezervasyon ve öneri endpoint'i |
| **Sprint 4** | 7–8 | Arayüz, testler, rapor ve demo | Uçtan uca çalışan, sunuma hazır FlightAI |

---

## 4. Haftalık görevler

### Sprint 1 — Veri ve altyapı (Hafta 1–2)

#### Hafta 1 — Veri modeli ve proje iskeleti

- [ ] `Users`, `Flights`, `SearchSessions`, `FlightImpressions`, `Bookings` tablolarının alanlarını ve ilişkilerini tasarla.
- [ ] Kullanıcı profillerini ve satın alma davranışını üretecek sentetik kuralları belirle (gizli tercihler, bağlamsal etkiler, kontrollü rastgelelik).
- [ ] GitHub repository'sini ve temel klasör yapısını oluştur.
- [ ] PostgreSQL veritabanını ayağa kaldır.
- [ ] ASP.NET Core Web API için başlangıç projesini oluştur.

**Hafta sonu çıktısı:** Veri şeması, çalışan veritabanı, temel API iskeleti.

#### Hafta 2 — Sentetik veri ve keşifsel veri analizi (EDA)

- [ ] Kullanıcı, uçuş, arama oturumu ve gösterim kayıtlarını üret.
- [ ] Satın alma / satın almama davranışını simüle et; bazı oturumların satın alma olmadan tamamlanmasını sağla.
- [ ] Sentetik veriyi PostgreSQL'e yükle.
- [ ] Tekillik, yabancı anahtar, tarih sıralaması ve hedef etiket tutarlılığı kontrollerini yap.
- [ ] Pandas ile EDA gerçekleştir; eksik değerleri, dağılımları ve sınıf dengesini incele.
- [ ] Zaman ve arama oturumu bütünlüğünü gözeten train/validation/test ayrımını tanımla.

**Hafta sonu çıktısı:** ML için kullanılabilir, belgelenmiş ve kalite kontrolleri yapılmış veri seti.

**Sprint 1 kabul kriterleri:**
- [ ] Her `FlightImpression` kaydı bir arama oturumuna ve geçerli bir uçuşa bağlı.
- [ ] Satın alınan uçuş, ilgili oturumda gösterilen uygun adaylar arasında.
- [ ] Veri PostgreSQL üzerinden sorgulanabiliyor.
- [ ] Veri üretme varsayımları belgelenmiş.

---

### Sprint 2 — Analiz ve öneri modeli (Hafta 3–4)

#### Hafta 3 — Özellikler, segmentasyon ve baseline'lar

- [ ] Kullanıcı geçmişinden yalnızca tahmin anında bilinebilen özellikleri üret.
- [ ] K-Means ile kullanıcı segmentasyonu yap; segmentleri yorumla.
- [ ] Fiyata, popülerliğe ve basit kullanıcı tercihlerine dayalı baseline sıralamaları oluştur.
- [ ] Top-N öneriler için `Recall@K` ve `NDCG@K` hesaplamalarını hazırla.
- [ ] Daha önce satın alma geçmişi olmayan kullanıcılar için cold-start yaklaşımı belirle.
- [ ] Değerlendirmeyi arama oturumlarına göre gerçekleştir; aynı oturumun örneklerini farklı veri bölmelerine dağıtma.

**Hafta sonu çıktısı:** Segmentasyon analizi, baseline performans tablosu, değerlendirme altyapısı.

#### Hafta 4 — Ana tahmin modeli ve ilk model servisi

- [ ] Logistic Regression ile ilk satın alma tahmin modelini eğit.
- [ ] LightGBM **veya** Random Forest ile ikinci modeli eğit.
- [ ] Hiperparametreleri eğitim/validasyon aşamasında ayarla; test setini nihai karşılaştırma için sakla.
- [ ] `PR-AUC`, `F1`, `Recall@K` ve `NDCG@K` sonuçlarını karşılaştır.
- [ ] K-Means segment özelliği olan ve olmayan model varyantlarını karşılaştır.
- [ ] Seçilen modeli gerekli preprocessing adımlarıyla birlikte kaydet.
- [ ] Python tahmin API'sini oluştur; örnek istek/yanıt akışını test et.

**Hafta sonu çıktısı:** Eğitilmiş model, karşılaştırma tablosu ve çalışan Python tahmin API'si.

**Sprint 2 kabul kriterleri:**
- [ ] En az iki ML modeli aynı değerlendirme düzeninde karşılaştırılmış.
- [ ] En az bir basit sıralama baseline'ı ile ML yaklaşımı karşılaştırılmış.
- [ ] Top-N öneriler üretilebiliyor.
- [ ] Kaydedilen model yeniden yüklenip örnek isteğe yanıt verebiliyor.

---

### Sprint 3 — Backend ve entegrasyon (Hafta 5–6)

#### Hafta 5 — Çekirdek backend

- [ ] EF Core entity'lerini, ilişkileri ve migration'ları tamamla.
- [ ] JWT tabanlı kullanıcı kaydı ve giriş işlemlerini geliştir.
- [ ] Uçuş arama, filtreleme ve detay endpoint'lerini tamamla.
- [ ] Rezervasyon ve bilet oluşturma iş akışını geliştir.
- [ ] Simüle ödeme akışını uygula; gerçek ödeme entegrasyonu yapma.
- [ ] Swagger üzerinden endpoint'leri doğrula ve temel API testleri ekle.

**Hafta sonu çıktısı:** Çalışan uçuş arama, rezervasyon ve bilet API'si.

#### Hafta 6 — ML servis entegrasyonu ve kampanyalar

- [ ] ASP.NET Core ile Python tahmin servisi arasında HTTP iletişimi kur.
- [ ] Kullanıcı ve aday uçuş bilgilerinin modelin beklediği özelliklere dönüşümünü tamamla.
- [ ] Kişiselleştirilmiş Top-N öneri endpoint'ini geliştir (ör. `GET /recommendations/{userId}`; gerekiyorsa rota/tarih filtreleri).
- [ ] Model erişilemediğinde veya kullanıcı geçmişi yokken baseline/fallback tanımla.
- [ ] Segment ve öneri sonuçlarına bağlı kural tabanlı kampanya eşleştirmesi ekle.
- [ ] Entegrasyon, boş sonuç, geçersiz istek ve servis hatası senaryolarını test et.

**Hafta sonu çıktısı:** .NET üzerinden çalışan uçuş öneri servisi.

**Sprint 3 kabul kriterleri:**
- [ ] Yetkili kullanıcı uçuş arayıp rezervasyon oluşturabiliyor.
- [ ] .NET API, Python modelini çağırarak uçuş önerisi döndürüyor.
- [ ] Yeni kullanıcı ve servis hataları için kontrollü fallback bulunuyor.

---

### Sprint 4 — Arayüz ve teslim (Hafta 7–8)

#### Hafta 7 — Ön yüz ve uçtan uca kullanım

- [ ] Kayıt ve giriş ekranlarını geliştir.
- [ ] Uçuş arama, filtreleme ve uçuş detay ekranlarını oluştur.
- [ ] Rezervasyon, simüle ödeme ve bilet görüntüleme akışını tamamla.
- [ ] Kişiselleştirilmiş uçuş önerilerini arayüzde göster.
- [ ] Kampanya önerilerini kullanıcıya sun.
- [ ] Farklı kullanıcı profilleriyle uçtan uca demo senaryolarını test et.

**Hafta sonu çıktısı:** Kullanılabilir FlightAI web uygulaması.

#### Hafta 8 — Son testler, raporlama ve sunum

- [ ] Baseline, kişiselleştirilmiş ML ve segmentli ML sonuçlarını aynı tabloda karşılaştır.
- [ ] Sentetik veri üretimi, değerlendirme varsayımları ve sınırlılıkları raporla.
- [ ] API, entegrasyon ve temel güvenlik testlerini tamamla.
- [ ] `README.md`, kurulum adımları, mimari diyagram ve API dokümantasyonunu hazırla.
- [ ] Bitirme raporunu ve sunum slaytlarını tamamla.
- [ ] Demoyu sıfırdan kurulum ve örnek kullanıcı senaryolarıyla prova et.

**Hafta sonu çıktısı:** Teslime ve savunmaya hazır bitirme projesi.

**Sprint 4 kabul kriterleri:**
- [ ] Kullanıcı girişinden bilet alımına kadar akış çalışıyor.
- [ ] Arayüzde kişiselleştirilmiş öneriler görüntüleniyor.
- [ ] Proje kurulum ve çalıştırma adımları başka bir geliştirici tarafından takip edilebilir durumda.
- [ ] Model sonuçları, karşılaştırmaları ve sınırlılıkları raporlanmış.

---

## 5. Önceliklendirme

### MVP — Mutlaka tamamlanacaklar

- Sentetik arama/gösterim/satın alma verileri ve kalite kontrolleri
- En az iki satın alma tahmin modeli ve en az bir sıralama baseline'ı
- Top-N öneriler ve sıralama değerlendirmesi
- Kullanıcı kaydı/girişi, uçuş arama, rezervasyon ve bilet
- ASP.NET Core ↔ Python model servisi entegrasyonu
- Basit, kullanılabilir web arayüzü
- Teknik dokümantasyon, temel testler ve çalışan demo

### Zaman kalırsa

- Gelişmiş kampanya kuralları
- Cosine similarity ile ek karşılaştırma
- Kullanıcıya öneri nedenlerini açıklama
- Gelişmiş analiz paneli

### Kapsam dışı

- Gerçek ödeme altyapısı
- Canlı havayolu API entegrasyonları
- Dinamik fiyat tahmin modeli
- Mobil uygulama
- Gereksiz mikroservis ayrıştırması ve karmaşık dağıtım altyapısı

## 6. Model ve veri değerlendirme kuralları

1. **Veri sızıntısını önle:** Satın alma sonrası oluşan bilgileri model girdisi olarak kullanma; dönüşümleri eğitim verisi üzerinde öğren.
2. **Gerçek negatiflerle sentetik negatifleri ayır:** Kullanıcının hiç görmediği uçuş, otomatik olarak reddedilmiş uçuş sayılmamalı.
3. **Oturum/zaman ayrımını koru:** Aynı arama oturumundaki adaylar eğitim ve test arasında bölünmemeli.
4. **Sadece sınıflandırma metriğine güvenme:** `PR-AUC` ve `F1` yanında `Recall@K` ve `NDCG@K` raporla.
5. **Baseline kullan:** Fiyat veya popülerlik sıralaması karşısında iyileşme olup olmadığını göster.
6. **Sentetik verinin sınırını açıkla:** Sonuçlar simülasyon koşullarını yansıtır; gerçek kullanıcı başarısının kanıtı değildir.
7. **Erken entegrasyon yap:** Dördüncü haftada Python API, altıncı haftada .NET çağrısı çalışmalı.

## 7. Araştırma sorusu ve deneyler

**Araştırma sorusu:** Kullanıcının geçmiş seyahat alışkanlıklarını ve güncel arama bağlamını birlikte kullanmak, basit uçuş sıralama yöntemlerine göre kişiselleştirilmiş öneri kalitesini artırıyor mu?

| Deney | Kullanılan bilgi | Amaç |
| --- | --- | --- |
| A — Baseline | Fiyat, popülerlik | Kişiselleştirme olmadan sıralama başarısını ölçmek |
| B — Kişiselleştirilmiş ML | Kullanıcı geçmişi + uçuş + arama bağlamı | Kişiselleştirmenin katkısını ölçmek |
| C — ML + K-Means | B modeline segment özelliği eklenmesi | Segmentasyonun ek katkısını test etmek |

> **Not:** K-Means'in faydalı olduğu varsayılmayacak; B ile C arasında ölçülebilir katkı olup olmadığı test edilecek.

## 8. Haftalık ilerleme tablosu

| Hafta | Ana konu | Durum |
| --- | --- | --- |
| 1 | Veri modeli ve temel altyapı | ⬜ Yapılacak |
| 2 | Sentetik veri ve EDA | ⬜ Yapılacak |
| 3 | K-Means ve baseline'lar | ⬜ Yapılacak |
| 4 | ML modeli ve Python API | ⬜ Yapılacak |
| 5 | Backend temel işlemler | ⬜ Yapılacak |
| 6 | ML ve backend entegrasyonu | ⬜ Yapılacak |
| 7 | Arayüz ve uçtan uca demo | ⬜ Yapılacak |
| 8 | Testler, rapor ve sunum | ⬜ Yapılacak |

---

**Projenin başarı tanımı:** Kullanıcıya kişiselleştirilmiş uçuşlar sunan, bu önerileri basit yöntemlerle karşılaştırarak ölçebilen ve ML modelini çalışan bir ASP.NET Core rezervasyon uygulamasına entegre eden bir sistem geliştirmek.
