# FlightAI — Veri Sözlüğü (Data Dictionary)

**Sprint:** 1 · **Gün:** 1 · **Durum:** İlk taslak (kararlaştırılan şema)

## 1. Amaç ve kapsam

Bu dosya, FlightAI'ın ilk sürümünde üretilecek **üç ham veri tablosunun** alanlarını, ilişkilerini ve veri bütünlüğü kurallarını tanımlar. Ham tablolardan ML eğitim tablosu daha sonra Python ile türetilecektir. Kullanıcı tercihleri doğrudan `users` tablosunda saklanmaz; geçmiş rezervasyonlardan, ilgili tahmin tarihinden **önceki kayıtlarla** hesaplanır.

- `users`: Kullanıcının sabit kimlik ve profil alanları.
- `flights`: Her satır belirli bir sefer ve kabin sınıfı için **satın alınabilir uçuş teklifi**. Aynı fiziksel seferin Economy ve Business tekliflerinin `flight_id` değerleri ayrıdır.
- `bookings`: Gerçekleşen rezervasyonlar; yalnızca satın alınan teklifler yer alır.

> **Kritik modelleme notu:** Satın alınmamış her uçuş, o kullanıcı için kesin bir negatif örnek değildir. Ana plandaki negatif örnekleme yaklaşımı deneysel bir varsayımdır; gösterilen adayları daha güvenilir biçimde izlemek gerekirse sonraki sürümde `searches` / `search_results` eklenebilir.

## 2. `users`

| Sütun | PostgreSQL tipi | Kısıt | Açıklama | Örnek |
|---|---|---|---|---|
| `user_id` | `INTEGER` | PK, NOT NULL | Benzersiz kullanıcı anahtarı | `101` |
| `birth_date` | `DATE` | NOT NULL | Sentetik doğum tarihi | `2001-05-10` |
| `home_city` | `VARCHAR(80)` | NOT NULL | Kullanıcının ev şehri | `Istanbul` |
| `signup_date` | `DATE` | NOT NULL | Sisteme kayıt tarihi | `2024-01-15` |

**Kurallar:** Doğum tarihi, kayıt tarihinden önce olmalı. Tarihlerin projenin sentetik 24 aylık zaman aralığıyla tutarlılığı ayrıca kontrol edilir. Gerçek doğum tarihi kullanılmaz.

## 3. `flights`

| Sütun | PostgreSQL tipi | Kısıt | Açıklama | Örnek |
|---|---|---|---|---|
| `flight_id` | `INTEGER` | PK, NOT NULL | Benzersiz uçuş teklifi anahtarı | `1001` |
| `airline` | `VARCHAR(40)` | NOT NULL | Üç sentetik havayolundan biri | `Airline_B` |
| `origin` | `VARCHAR(80)` | NOT NULL | Kalkış şehri | `Istanbul` |
| `destination` | `VARCHAR(80)` | NOT NULL | Varış şehri | `Ankara` |
| `departure_datetime` | `TIMESTAMP` | NOT NULL | Kalkış tarihi ve saati | `2025-06-15 08:00:00` |
| `duration_min` | `INTEGER` | NOT NULL, > 0 | Toplam uçuş/yolculuk süresi (dk.) | `75` |
| `stops` | `SMALLINT` | NOT NULL, IN (0,1,2) | Aktarma sayısı | `0` |
| `cabin_class` | `VARCHAR(20)` | NOT NULL, IN ('Economy','Business') | Kabin sınıfı | `Economy` |
| `price` | `NUMERIC(12,2)` | NOT NULL, > 0 | Tek kişi için güncel teklif fiyatı | `1500.00` |

**Üç havayolu (sentetik):** `Airline_A` = tam hizmet; `Airline_B` = düşük maliyetli; `Airline_C` = orta segment. Üreticide havayollarının rota erişimi ve fiyat farklılıkları tanımlanacak.

**Kurallar:** `origin != destination`; fiyat ve süre pozitif; `stops` sadece 0/1/2. Aktarma dağılımı için ilk varsayım %70 / %25 / %5; gerçekçi olması için rotaya göre uyarlanabilir. Teklif fiyatı güncellenebilir; geçmişte ödenen tutar `bookings.paid_price` ile korunur. Fiyat değişim geçmişi bu sürümde saklanmaz.

## 4. `bookings`

| Sütun | PostgreSQL tipi | Kısıt | Açıklama | Örnek |
|---|---|---|---|---|
| `booking_id` | `INTEGER` | PK, NOT NULL | Benzersiz rezervasyon anahtarı | `5001` |
| `user_id` | `INTEGER` | FK → `users.user_id`, NOT NULL | Rezervasyonu yapan kişi | `101` |
| `flight_id` | `INTEGER` | FK → `flights.flight_id`, NOT NULL | Satın alınan uçuş teklifi | `1001` |
| `booking_datetime` | `TIMESTAMP` | NOT NULL | Rezervasyonun yapıldığı an | `2025-06-01 13:00:00` |
| `passenger_count` | `INTEGER` | NOT NULL, >= 1 | Bir rezervasyondaki yolcu sayısı | `3` |
| `paid_price` | `NUMERIC(12,2)` | NOT NULL, > 0 | **Rezervasyonun toplam ödenen tutarı** | `4500.00` |

**Kurallar:** Rezervasyon tarihi kalkış tarihinden önce; rezervasyon tarihi kullanıcının kayıt tarihinden önce olmamalı; yabancı anahtarlar mevcut kullanıcı ve teklifi göstermeli. İlk sürümde aynı teklif için farklı kullanıcılar rezervasyon yapabilir; kapasite/koltuk stok kontrolü kapsam dışıdır.

**Fiyat semantiği:** `flights.price` = o andaki **kişi başı** teklif fiyatı; `bookings.paid_price` = satın alma anında tüm yolcular için ödenen **toplam**. İlk sürümde aynı kişi başı fiyat ve ek ücret/indirim olmadığı varsayılır.

## 5. Tablolar arası ilişkiler

- `users` (1) → (N) `bookings`
- `flights` (1) → (N) `bookings`
- `bookings.user_id` ve `bookings.flight_id` foreign key'dir.
- Henüz arama oturumu veya görüntülenen alternatif tablosu yoktur; ana plandaki üç tablo korunur.

## 6. Feature Engineering — Ham tabloda tutulmayacak alanlar

| ML özelliği | Kaynak / hesaplama |
|---|---|
| `age_at_booking` | `birth_date` ve geçmiş `booking_datetime` farkı |
| `age_group` | İlgili tarihteki yaştan yaş aralığı |
| `total_trips` | İlgili tarihten önceki rezervasyon sayısı |
| `avg_booking_amount` | Geçmiş `paid_price` ortalaması |
| `price_per_person` | `paid_price / passenger_count` (her rezervasyon için) |
| `avg_price_per_person` | Geçmiş rezervasyonların `price_per_person` ortalaması |
| `preferred_airline` | Geçmiş rezervasyonlardaki en sık havayolu |
| `airline_A_ratio` / `B` / `C` | İlgili havayolunun geçmiş rezervasyon payı |
| `candidate_airline_history_ratio` | Aday uçuşun havayolunun kullanıcının geçmişindeki payı |
| `is_preferred_airline` | Aday uçuşun havayolu ile kullanıcının favorisinin eşleşmesi |
| `direct_flight_ratio` | Geçmişte `stops = 0` olan rezervasyonların payı |
| `route_history_count` | Aday rota için geçmiş rezervasyon adedi |
| `price_ratio` | Adayın **kişi başı** fiyatı / kullanıcının geçmiş kişi başı fiyat ortalaması |

**Notlar:** Hiç rezervasyonu olmayan kullanıcılarda geçmişe dayalı özellikler eksik olacaktır; bunlara daha sonra eğitim verisinden hesaplanan varsayılanlar/segment veya popülerlik baseline'ı uygulanır. Sıfıra bölme önlenir. Kullanıcının ileride yaptığı rezervasyonlardan özellik hesaplanmaz (**data leakage**).

## 7. Sentetik üretim başlangıç varsayımları

- İlk deneme: **3.000 kullanıcı, 10 rota**; ardından hedef ölçek: **15.000 kullanıcı, yaklaşık 30 rota**.
- Simülasyon süresi: **24 ay**. İlk 18 ay eğitim, sonraki 3 ay doğrulama, son 3 ay test.
- Gizli kullanıcı tipleri veri üretimini etkiler: bütçe odaklı, sık iş seyahati, tatilci/aile, yüksek harcayan. **Gizli tip bilgisi ML modeline girdi olarak verilmez.**
- Havayolu tercihi tip bazlı olasılıklarla tanımlanır. İlk taslak:

| Gizli tip | Airline_A (tam hizmet) | Airline_B (düşük maliyet) | Airline_C (orta) |
|---|---:|---:|---:|
| Bütçe odaklı | %10 | %65 | %25 |
| Sık iş seyahati | %40 | %20 | %40 |
| Tatilci/aile | %15 | %50 | %35 |
| Yüksek harcayan | %70 | %10 | %20 |

Bu oranlar **simülasyon parametreleridir**, ölçülmüş kullanıcı istatistiği değildir.

## 8. Açık noktalar ve sonraki işler

- [ ] Uçuşların rota ve tarih listesi netleştirilecek.
- [ ] Üç havayolu için uçuş sıklığı, fiyat ve rota uygunluğu kuralları yazılacak.
- [ ] `config.py` içine `seed=42`, küçük/büyük ölçek ve gizli tip parametreleri eklenecek.
- [ ] Sentetik `users.csv`, `flights.csv`, `bookings.csv` üretilecek.
- [ ] Oluşturulan kayıtlar veri bütünlüğü kontrollerinden geçirilecek.
- [ ] Eğitim için negatif örnekleme varsayımı ve değerlendirme sınırlılıkları ayrıca belgelenecek.

**Karar notu:** Bu dosya Sprint 1'in ilk veri modeli taslağıdır. PostgreSQL şemasına dönüştürmeden önce tarih/fiyat alanlarının üretim akışıyla uyumunu test edeceğiz.
