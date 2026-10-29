# FlightAI — Sprint 1: Günlük Görev Planı (1 Hafta)

**Sprint süresi:** 5 iş günü (1 hafta)  
**Sprint hedefi:** Veri şemasını netleştirmek, yeniden üretilebilir sentetik `users` / `flights` / `bookings` verisi oluşturmak, PostgreSQL'e yüklemek ve ilk keşifsel veri analizini (EDA) tamamlamak.  
**Kaynak plan:** `veri_ve_model_plani.md`, Sprint 1: *Veri şeması, sentetik veri üretici, veritabanına yükleme, EDA*.  
**Çalışma yaklaşımı:** Önce **küçük geliştirme veri seti** (3.000 kullanıcı / 10 rota / 24 ay), sağlık kontrolleri sonrası **tam veri seti** (15.000 kullanıcı / 30 rota). İlk haftada küçük sürümün uçtan uca çalışması zorunlu, tam sürüm zaman kalırsa.

## Sprint başlamadan: mevcut durum

- [x] VS Code kuruldu; Python ve Jupyter eklentileri hazır.
- [x] Proje klasörü: `bitirme/`.
- [x] Python 3.12.2 ve `.venv` oluşturuldu.
- [x] `notebooks/01_eda.ipynb` çalışıyor; temel Python kütüphaneleri kuruldu.
- [ ] Git deposu ve `.gitignore` düzenlemesi yapılacak (özellikle `.venv/` hariç tutulacak).

> **Önemli ayrım:** Önceden üretilen kullanıcı ve geçmiş bilet dosyalarını kaybetmeyin. Önce `data/legacy/` altında saklayıp yeni şemaya uyumluluğunu inceleyin. Kaynak planda *tek havayolu ve yeniden üretilen sentetik uçuş teklifleri* öngörülüyor; mevcut Kaggle uçuşları ile yeni şemayı karıştırmadan önce veri kaynağı kararını kayda geçirin.

---

## Gün 1 — Veri modeli ve üretim kurallarının tasarımı

**Amaç:** Veri üretmeden önce üç tablonun alanlarını, ilişkilerini ve temel varsayımları kesinleştirmek.

- [✅] `users` şemasını belirle: `user_id`, `age_group`, `home_city`, `signup_date`.
- [✅] `users` şemasını belirle: `user_id`, `age_group`, `home_city`, `signup_date`.
- [✅] `flights` şemasını belirle: `flight_id`, `origin`, `destination`, `departure_datetime`, `duration_min`, `stops`, `cabin_class`, `price`.
- [✅] `bookings` şemasını belirle: `booking_id`, `user_id`, `flight_id`, `booking_datetime`, `passenger_count`, `paid_price`.
- [✅] İlişkileri çiz: `users (1) → (N) bookings`, `flights (1) → (N) bookings`.
- [✅] İş kurallarını yaz: `booking_datetime < departure_datetime`; fiyat pozitif; uçuşun çıkış ve varış şehirleri farklı; yabancı anahtarlar geçerli.
- [✅] Veri kapsamını netleştir: 24 ay, küçük sürüm için 3.000 kullanıcı / 10 rota; tek havayolu varsayımı.
- [✅] Üretim tercihlerini `src/config.py` dosyasına taslak olarak yaz: `seed=42`, tarih aralığı, rota listesi, ölçek parametreleri.
- [✅] Daha önceki sentetik veriler ile yeni planın farklarını kısa bir notla belgele.

**Günün çıktısı:** `docs/data_dictionary.md` (sütunlar, türler, ilişkiler, iş kuralları) ve `src/config.py` taslağı.  
**Bitti sayılması için:** Her tablonun neyi temsil ettiği ve bütün anahtarların nasıl bağlandığı açıklanabiliyor.

## Gün 2 — Sentetik `users` ve `flights` üretimi

**Amaç:** Küçük ölçekte tutarlı kullanıcı ve uçuş teklifleri üretmek.

- [ ] `src/generate_data.py` dosyasını oluştur; üretimi fonksiyonlara böl.
- [ ] `users` üret: kullanıcı kimliği, yaş grubu, ev şehri, kayıt tarihi.
- [ ] Gizli davranış tiplerini **yalnızca üretici içinde** tanımla: bütçe odaklı (%35), sık iş seyahati (%20), tatilci/aile (%30), yüksek harcayan (%15).
- [ ] Gizli tipleri ayrı `_ground_truth.csv` dosyasına yaz; bunları ML eğitim girdilerine koyma.
- [ ] `flights` üret: rota, kalkış tarihi, sınıf, süre, aktarma ve fiyat.
- [ ] Aynı rota ve yakın tarihlerde birden fazla alternatif uçuş bulunmasını sağla.
- [ ] Fiyatın rota, sınıf, mevsim ve rastlantısallıktan etkilendiği basit ve belgelenmiş bir kural oluştur.
- [ ] `data/small/users.csv` ve `data/small/flights.csv` dosyalarını kaydet.

**Günün çıktısı:** Tekrar çalıştırıldığında aynı sonuçları üreten `users.csv`, `flights.csv`.  
**Bitti sayılması için:** ID'ler benzersiz; uçuş tarihleri geçerli; rota/sınıf/fiyat dağılımı makul.

## Gün 3 — Sentetik rezervasyon üretimi ve kalite kontrolleri

**Amaç:** Kullanıcı geçmişine uygun, kronolojik `bookings` kayıtları üretmek.

- [ ] Kullanıcı tipine göre seyahat sıklığını belirle; tekrar eden rotalar ve mevsimsel tercihler üret.
- [ ] Her satın alma için önce tarih ve rota belirle; sonra o tarihte mevcut bir uçuş teklifini seç.
- [ ] Tercihleri fiyat, sınıf, aktarma ve saate göre ağırlıklandır; %10–20 davranış sapması uygula.
- [ ] `booking_datetime` ile uçuş tarihi arasındaki ilişkiyi kontrol et; önceden satın alma mantığı kur.
- [ ] `passenger_count` ve `paid_price` alanlarını oluştur; `paid_price` ile teklif fiyatı ilişkisinin kuralını açıkla.
- [ ] `data/small/bookings.csv` dosyasını üret.
- [ ] Sağlık kontrolleri yap: eksik/tekrar ID, yetim `user_id`/`flight_id`, geçersiz tarihler, negatif fiyat, kullanıcı başına satın alma dağılımı.
- [ ] Plan içindeki **çelişkili kuralı** çöz ve not et: “her kullanıcı en az 3 satın alma” ile “bazıları 1–2” aynı anda sağlanamaz. Başlangıç tercihi olarak *en az 3* kuralını uygula; daha sonra hocayla gözden geçir.

**Günün çıktısı:** Tutarlı `bookings.csv`, veri kalite kontrol notları.  
**Bitti sayılması için:** Tüm rezervasyonlar var olan kullanıcı ve uçuşlara bağlanıyor, temel tutarlılık testleri geçiyor.

## Gün 4 — PostgreSQL kurulumu ve veri yükleme

**Amaç:** CSV'lerdeki ham verileri ilişkisel veritabanına taşımak.

- [ ] PostgreSQL bağlantısını doğrula; `flightai` adında geliştirme veritabanı oluştur.
- [ ] `users`, `flights`, `bookings` tablolarını uygun veri türleriyle aç.
- [ ] Primary key, foreign key ve gerekli `CHECK` / `UNIQUE` kısıtlarını tanımla.
- [ ] CSV'leri sırasıyla `users → flights → bookings` yükle.
- [ ] Satır sayılarını CSV ile PostgreSQL arasında karşılaştır.
- [ ] En az üç basit SQL kontrol sorgusu çalıştır: toplam rezervasyon, kullanıcı başına rezervasyon, en popüler rotalar.
- [ ] Şemayı ve yükleme komutlarını `sql/` altında yeniden çalıştırılabilir dosyalarda sakla.

**Günün çıktısı:** Çalışır PostgreSQL veri tabanı, `sql/schema.sql`, `sql/load_data.md` veya yükleme scripti.  
**Bitti sayılması için:** Python'da üretilen küçük veri seti kayıpsız şekilde veritabanına aktarılmış; temel sorgular çalışıyor.

## Gün 5 — EDA, sprint doğrulaması ve teslim

**Amaç:** Veri kalitesini görsel olarak incelemek ve sonraki sprint için güvenilir bir temel bırakmak.

- [ ] `notebooks/01_eda.ipynb` içinde veri boyutu, veri türleri, eksik değerler ve tekrarları incele.
- [ ] Kullanıcı başına rezervasyon sayısı dağılımını görselleştir.
- [ ] Aylara/mevsimlere göre rezervasyonları incele; beklenen mevsimsellik var mı kontrol et.
- [ ] Rota, sınıf, fiyat ve aktarma dağılımlarını incele.
- [ ] Örnek kullanıcı seç: geçmiş satın aldığı uçuşları kronolojik göster.
- [ ] Üç ham tabloyu birleştiren basit bir analiz tablosu oluştur; **henüz `is_booked` için negatif örnekleme yapma** (Sprint 3 kapsamı).
- [ ] Notebook'u `Restart Kernel and Run All` ile baştan çalıştır.
- [ ] `README.md` dosyasına kurulum, dosya yapısı, veri üretme/yükleme ve çalıştırma adımlarını yaz.
- [ ] Sprint sonu değerlendirmesini doldur: tamamlananlar, sorunlar, Sprint 2'ye devreden işler.

**Günün çıktısı:** Çalışır `01_eda.ipynb`, kısa EDA bulguları ve README.  
**Bitti sayılması için:** Proje başka bir geliştirme ortamında talimatlarla yeniden kurulabilir ve verinin temel davranışı açıklanabilir.

---

## Hafta sonu teslim kontrol listesi (Definition of Done)

- [ ] `users`, `flights`, `bookings` şemaları tanımlı ve dokümante.
- [ ] Küçük ölçekli üç CSV üretilebiliyor; `seed=42` ile tekrarlanabilir.
- [ ] Veri tutarlılığı kontrolleri geçti.
- [ ] PostgreSQL'e yükleme başarılı ve SQL kontrolleri yapıldı.
- [ ] EDA notebook'u baştan sona hatasız çalışıyor.
- [ ] Git deposunda `README.md`, `requirements.txt`, `.gitignore` ve gerekli kaynak kodlar var.
- [ ] Sprint 2 için veri hazırlığı tamam: kullanıcı özelliklerini ve K-Means segmentlerini çıkarabilecek durumdayız.

## Önerilen klasör yapısı

```text
bitirme/
├── .venv/                       # Git'e ekleme
├── data/
│   ├── legacy/                  # Önceki çalışmaların saklanan kopyaları
│   ├── small/                   # İlk çalışır veri seti
│   └── full/                    # Ölçek büyütüldüğünde
├── docs/
│   └── data_dictionary.md
├── notebooks/
│   └── 01_eda.ipynb
├── src/
│   ├── config.py
│   └── generate_data.py
├── sql/
│   ├── schema.sql
│   └── load_data.md
├── .gitignore
├── README.md
└── requirements.txt
```

## Zaman daralırsa öncelik sırası

1. **Olmazsa olmaz:** Şema + küçük `users/flights/bookings` üretimi + veri doğrulama.
2. **Sprint hedefi:** PostgreSQL'e yükleme + temel EDA.
3. **Erteleyebiliriz:** 15.000 kullanıcıya ölçekleme, gelişmiş grafikler, gizli tip/K-Means doğrulaması (Sprint 2).

> **Kapsam dışı (bu hafta):** K-Means eğitimi, negatif örnekleme, Logistic Regression / Random Forest / XGBoost eğitimi, ASP.NET Core API, öneri endpoint'i. Bunlar sonraki sprintlerde.
