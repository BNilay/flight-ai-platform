# FlightAI — Güncel Sprint Planı

## Amaç ve çalışma biçimi

FlightAI; kullanıcının demo uçuşları arayabildiği, uygun sonuçları geçmiş tercihlerine göre sıralayabildiği ve gerçek ödeme olmadan simülasyon rezervasyonu oluşturabildiği bir web uygulamasıdır. Veriler ve müşteri davranışları akademik simülasyondur; gerçek havayolu takvimi veya envanteri değildir.

Bu plan tamamlanan veri hazırlığı ve ilk ML deneylerini tekrar yaptırmaz. Bundan sonraki odak .NET backend, React arayüzü, öneri entegrasyonu ve internet üzerinden gösterilebilir bir demodur.

- Her sprintin **bir amacı, belirli görevleri ve doğrulanabilir çıktısı** vardır.
- Görevler sprint içinde öğrenilenlere göre bölünebilir, yeniden sıralanabilir veya sonraki sprinte taşınabilir. Değişikliğin nedeni, etkilediği bağımlılıklar ve yeni kabul koşulu sprint değerlendirmesinde not edilir.
- Kapsam değişikliği onaylanmadan tamamlanmış kabul edilmez. Her sprint sonunda çalışan sonuç, testler ve açık riskler birlikte gözden geçirilir.
- Kaynak notebook ve veri dosyaları korunur; yeni bir üretim veya aktarım işlemi mevcut verinin üzerine yazmaz.
- Sprintler için sabit tarih veya süre tanımlanmamıştır.

## Mevcut durum

- Genişletilmiş veri: **400.153 teklif, 15 şehir ve 130 yönlü rota**.
- Müşteri simülasyonu: **15.000 müşteri, 107.673 arama ve 91.685 satın alma**.
- Random Forest, Apriori, içerik tabanlı sıralama ve K-Means için ilk deneyler ve raporlar mevcut. Sonuçlar sentetik veriye özgüdür.
- Rota baseline'ı ve içerik tabanlı sıralama için Python bileşenleri mevcut. Backend entegrasyonları henüz yok.
- ASP.NET Core solution ve ilk sağlık kontrolü oluşturuldu; kullanıcı kararıyla PostgreSQL'e geçildi, yerel bağlantı doğrulandı ve ilk migration uygulandı. React uygulaması henüz oluşturulmadı.
- Sprint 1 ve ilk veri aktarımı çalışmaları commit edildi; tam sentetik geçmiş aktarımı doğrulandı.

## Hedef mimari

```text
React arayüz
    ↓ HTTP
FlightAI.API          Controller, DTO, kimlik ve yetki
    ↓
FlightAI.Business     İş kuralları, arama ve öneri servisleri
    ↓
FlightAI.DataAccess   EF Core ve veri erişimi
    ↓
PostgreSQL            Kalıcı ilişkisel veritabanı

FlightAI.Entities     Katmanların kullandığı temel modeller
Python ML             Deneyler ve sıralama için referans davranış
```

Uygulama internetten erişilebilir olacaktır. Yayın sağlayıcısı henüz seçilmedi. Kayıt ve giriş için ASP.NET Core Identity ve çerez tabanlı oturum seçildi; uygulama Sprint 4'te geliştirilecektir. React ve API adreslerine uygun çerez ve istek güvenliği, HTTPS ve sunucu tarafı yetkilendirme uygulama sırasında doğrulanacaktır. İlk aday, Python'daki ağırlıklı sıralama mantığını C# içinde uygulamak ve referans örneklerle eşdeğerliğini doğrulamaktır; sonuç uygun değilse entegrasyon kararı yeniden değerlendirilir.

Yayın ortamı seçimi kullanıcı kararıyla uygulama hazır olana kadar ertelendi; geliştirme ve denemeler şimdilik yerelde yapılacak. İnternetten erişim hedefi ve yayın öncesi kalıcılık, yedekleme ve geri yükleme doğrulaması geçerliliğini korur.

Veritabanı seçimi kullanıcı kararıyla SQLite'tan PostgreSQL'e değiştirildi. Yerel PostgreSQL bağlantısı doğrulandı; yayın ortamında kalıcılık ayrıca doğrulanmalıdır.

## Genel görünüm

| Sprint | Odak | Gösterilebilir çıktı |
|---|---|---|
| 1 | Mimari kararlar ve küçük teknik denemeler | Çalışan katmanlı API iskeleti ve kritik kararlar |
| 2 | Veri modeli ve aktarım | Örnek veriyle doğrulanmış PostgreSQL şeması |
| 3 | Demo takvim ve uçuş arama | Rota ve tarihe göre çalışan arama API'si |
| 4 | Kullanıcı ve rezervasyon | Kayıt/giriş ve simülasyon rezervasyonu API'si |
| 5 | Öneri entegrasyonu | API üzerinden çalışan rota önerisi ve uçuş sıralaması |
| 6 | React arayüzü | Arama ve rezervasyon akışını gösteren arayüz |
| 7 | Yayın, uçtan uca doğrulama ve teslim | İnternette erişilebilir, kalıcılığı doğrulanmış demo |

## Sprint 1 — Mimari kararlar ve teknik denemeler

**Amaç:** Sonraki geliştirmeleri etkileyecek riskleri erken belirlemek ve dört katmanlı .NET iskeletini çalıştırmak.

- [x] Git durumunu incele; yerel notebook, rapor ve Python bileşenlerinin sürümleme ihtiyacını belirle. Kullanıcının değişikliklerini koru.
- [x] Teklif, tarihli uçuş ve rezervasyon kavramları için ilk kararları yaz. `days_left` değerinin arama tarihi, kalkış tarihi ve fiyatla ilişkisini örneklerle belirle. Bkz. `reports/sprint1_teklif_ucus_rezervasyon_kararlari.md`.
- [x] Veri setinin para birimini ve demo uçuş saatlerinin nasıl yorumlanacağını araştır; belirsiz kalan noktaları ve kabul edilen INR/kategorik saat gösterimini kaydet. Yerel CSV para birimini belirtmediğinden INR varsayımı kaynak kökeni kesinleşene kadar açıktır. Bkz. `reports/sprint1_teklif_ucus_rezervasyon_kararlari.md`.
- [x] `FlightAI.sln` ve API, Business, DataAccess, Entities projelerini oluştur; uygun proje referanslarını ve DI yapısını kur.
- [x] EF Core/SQLite bağlantısını ve API sağlık kontrolünü çalıştır.
- [x] Python ile C# sıralamasını birkaç sabit örnekte karşılaştır: boş, tek ve çok aday; eşit puan; geçmişsiz kullanıcı. Sonuçlar `reports/sprint1_siralama_teknik_deneme.md` içinde.
- [ ] PostgreSQL için yayın sağlayıcısı seçeneklerinde HTTPS, kalıcı depolama, yeniden başlatma ve yedekleme koşullarını araştır. Önceki SQLite araştırması yeni seçime göre güncellenecek; sağlayıcı seçimi ve kalıcılık doğrulaması yayın aşamasına ertelendi.
- [x] Gerçek kayıt/giriş için React dağıtımına uygun kimlik yaklaşımını belirle: ASP.NET Core Identity ve çerez tabanlı oturum. Dağıtım adresleri ve ilgili güvenlik ayarları uygulama ve yayın aşamalarında doğrulanacak.

**Tamamlanma:** Solution derlenir; API ve seçilen veritabanı bağlantısı gösterilir; takvim/fiyat, kimlik ve entegrasyon kararları veya çözülemeyen noktalar belgelenir; kalıcı yayın depolaması için uygulanabilir yol belirlenir. PostgreSQL bağlantı doğrulaması ve yayın depolaması açık kalmıştır.

## Sprint 2 — Veri modeli ve aktarım

**Amaç:** Gerçek kullanıcılar, sentetik geçmiş, teklifler ve demo uçuşları için tutarlı veri zemini kurmak.

- [x] Uygulama kullanıcısı ile sentetik müşteriyi ayrı modeller olarak tanımla; demo hesap bağlantısını açıkça modelle. Yeni kullanıcıya otomatik sentetik geçmiş atanmaz. Kullanıcının kendi simülasyon rezervasyonları ayrı olarak modellenecek.
- [x] Uçuş teklifi, tarihli demo uçuşu ve rezervasyon modellerini ve ilişkilerini oluştur. Rezervasyon durumu, onay ve süre kurallarının çalışan iş mantığı Sprint 4'te uygulanacak.
- [x] Teklif kimliğini ve orijinal/sentetik kaynak bilgisini koru; gerekli tekillik ve ilişki kurallarını tanımla. Kaynak CSV'de 400.153 teklif kimliğinin tamamı dolu ve benzersiz; veritabanı kısıtları migration aşamasında doğrulanacak.
- [x] EF Core migration'ını oluştur ve boş PostgreSQL veritabanında uygula.
- [x] Önce küçük örnek veri için teklif ve gerekli sentetik müşteri geçmişi aktarımını hazırla. Üç müşteri, 19 teklif ve 20 satın alma aktarıldı; aktarılan alanlar kaynakla karşılaştırıldı.
- [x] Aktarımı tekrar çalıştır; tekrar kayıt oluşmadığını ve kaynak CSV'lerin değişmediğini doğrula. Örnek aktarım tekrarında yeni kayıt oluşmadı ve üç kaynak CSV'nin SHA-256 özeti aktarım öncesi ve sonrasında aynı kaldı.
- [x] Örnek aktarım doğrulandıktan sonra tam teklif aktarımını, sayımları ve sorgu indekslerini kontrol et. PostgreSQL'de 400.153 teklifin tamamı kaynak alanlarıyla eşleşti; tekrar çalıştırma yeni kayıt eklemedi ve rota/gün farkı indeksinin varlığı doğrulandı. Gerçek sorgu performansı Sprint 3'te ölçülecek.
- [x] Sentetik müşteri ve satın alma alanlarını kullanıcıyla gözden geçir; onaylanan alanlarla 15.000 müşterinin ve 91.685 satın almanın tamamını aktar. Sayılar, müşteri–satın alma–teklif ilişkileri, tekrar çalıştırma ve üç kaynak CSV özeti doğrulandı. Simülasyon aramalarının aktarımı kapsam dışındadır; kullanımı ayrıca değerlendirilecek.

**Tamamlanma:** Şema ve örnek aktarım çalışır; temel ilişkiler ve tekrar çalıştırma kontrolü geçer. Kullanıcı kararıyla eklenen tam sentetik müşteri ve satın alma aktarımı ile doğrulamaları tamamlandığında Sprint 2 kapatılır.

## Sprint 3 — Demo takvim ve uçuş arama

**Amaç:** Kullanıcının seçtiği rota ve tarihe uygun demo uçuşları sunmak.

- [x] `days_left`, İstanbul tarihi ve teklifin kendi fiyatı kurallarına göre takvim oluştur. Kullanıcı kararıyla yaklaşık 30 gün yerine yarından başlayan 49 gün seçildi; kaynak 1–49 gün içeriyor.
- [x] Tekrar çalıştırmada mükerrer kayıt oluşmamasını sağla; açılışta ve gün değişiminde takvimi yenile, eski kayıtları koru. Ertesi gün üretimi geri alınan denemeyle doğrulandı; gerçek gece geçişi gözlemlenmedi.
- [x] Kalkış, varış ve tarih filtreli arama API'sini geliştir (minimal API uç noktası).
- [x] Fiyat ve süreye göre sıralama, 20 sonuçluk sayfalama ve geçersiz istek kontrolleri ekle.
- [x] Sıfır, tek ve çok adaylı sonuçları; tarih ve rota sınırlarını doğrula. Tek aday örneği Mumbai–Guwahati, 9 Aralık 2026 için doğrulandı.
- [x] Arama akışını Chrome üzerinden JSON yanıtıyla göster; Swagger veya görsel arayüz henüz yok.

**Tamamlanma:** API yalnızca istenen rota ve tarihe uygun demo adayları döndürür; boş sonuç ve hatalı istekler anlaşılırdır; takvim varsayımları belgelenir.

## Sprint 4 — Kullanıcı ve rezervasyon

**Amaç:** Gerçek hesapla giriş yapan kullanıcının simülasyon rezervasyonu oluşturması ve yalnızca kendi kayıtlarını görmesi.

- [x] Kullanıcı kayıt, giriş ve çıkış endpoint'lerini Identity ile geliştir; parola özeti saklansın. Kayıt ve giriş yerelde doğrulandı.
- [x] Yeni kullanıcıları otomatik sentetik geçmişe bağlama; üç demo hesabını açıkça belirlenmiş sentetik müşterilere yerelde bağla. Öneri entegrasyonu Sprint 5'te yapılacak.
- [x] Uygun demo uçuşu için rezervasyon oluştur ve kullanıcıya ait rezervasyonları listele; süresi dolan bekleyen kayıtları listede göster.
- [x] Bekleyen rezervasyonu ve fiyatı kaydet; yalnızca sahibi 10 dakika içinde kaydedilen fiyatla onaylayabilsin. Süresi dolan veya önceden onaylanmış kayıt reddedilir.
- [x] Rezervasyonda uçuş ve fiyatın oluşturma anındaki görüntüsünü sakla.
- [x] İki kullanıcıyla listelerin ayrılığını ve başka kullanıcıya ait kaydı onaylayamama davranışını doğrula.
- [x] Geçersiz uçuş, giriş ve rezervasyon isteklerinin temel hata davranışını test et. Identity paketi güncellemesinden sonra kayıt, giriş ve rezervasyon akışı tekrar denendi.

**Tamamlanma:** İki farklı kullanıcıyla kayıt/giriş ve rezervasyon akışı gösterilir; kullanıcı verileri ayrıdır ve rezervasyonun simülasyon olduğu açıktır.

**Sprint değerlendirmesi:** Temel kullanıcı ve rezervasyon akışları yerelde doğrulandı. Identity paketi ve yerel .NET/ASP.NET Core çalışma zamanı 10.0.16'ya güncellendi. Çalışma zamanı güncellemesinden sonra giriş, arama ve rezervasyon listeleme kontrol edildi; kullanıcı rezervasyon oluşturma ve onaylamanın da çalıştığını doğruladı. Yayın ortamının çalışma zamanı, HTTPS ve çerez ayarları Sprint 7'de ayrıca doğrulanacak.

## Sprint 5 — Öneri entegrasyonu

**Amaç:** Doğru aday uçuşlara kişiselleştirilmiş sıralama ve ana sayfaya rota önerisi eklemek.

- [x] Python–.NET entegrasyonunu yerel Python servisiyle gerçekleştir; geliştirme ortamında doğrula.
- [x] Kullanıcı kararıyla arama öncesi rota önerisinde Random Forest kullan; geçmişsiz kullanıcıya eğitim dönemi popüler rotalarını sun.
- [x] Kullanıcının arama anından önceki gözlemlenebilir satın almalarından sıralama profili üret.
- [x] Önce rota ve tarih için uygun adayları getir; yalnızca bu adayları kişiselleştir.
- [x] Kişiselleştirilmiş, en ucuz ve en kısa sıralama seçeneklerini API'de sun.
- [x] Python referansıyla sıralama eşdeğerliğini; boş, tek ve çok aday durumlarını doğrula.
- [x] Apriori'yi rezervasyon sonrası ayrı keşif alanında kullan; eksik önerileri popüler yeni rotalarla tamamla ve doğrula.
- [x] K-Means'i ilk sürümde analizde tut; olası segment kampanyalarını sonraya bırak.

**Tamamlanma:** Demo ve yeni kullanıcı senaryolarında öneri ve sıralama endpoint'leri çalışır; uygun olmayan uçuşlar eklenmez; Python–C# referans kontrolleri geçer.

**Sprint değerlendirmesi:** Tamamlandı. Random Forest ve Apriori API akışları Swagger'da doğrulandı; geçmişsiz kullanıcı, popüler tamamlama ve kullanıcılar arası erişim kontrol edildi. Apriori'nin 922 kuralı ve 130 popüler rotası Python referansıyla eşleşti. Bunlar yerel geliştirme ve sentetik veri sonuçlarıdır; Random Forest'ın güncel tarihlerde başarısı ayrıca değerlendirilmelidir. Arayüz Sprint 6'da geliştirilecektir.

## Sprint 6 — React arayüzü

**Amaç:** Temel kullanıcı akışını tarayıcıdan tamamlanabilir hale getirmek.

- [ ] React uygulamasını ve API istemcisini oluştur.
- [ ] Kayıt, giriş ve oturum durumlarını ekle.
- [ ] Rota/tarih arama formunu ve uçuş sonuçlarını geliştir.
- [ ] Sıralama seçeneklerini ve rota önerilerini göster.
- [ ] Rezervasyon oluşturma ve kullanıcıya ait rezervasyon listesi ekranlarını ekle.
- [ ] Yükleniyor, boş sonuç, doğrulama ve hata durumlarını göster.
- [ ] Demo uçuş ve rezervasyonların simülasyon olduğunu görünür şekilde belirt.

**Tamamlanma:** Yeni kullanıcı ve demo kullanıcı, React üzerinden giriş → arama → sıralama → rezervasyon → liste akışını tamamlayabilir.

## Sprint 7 — Yayın, doğrulama ve teslim

**Amaç:** Uygulamayı internette erişilebilir, verisi kalıcı ve sunulabilir hale getirmek.

- [ ] Sprint 1'de seçilen yayın ortamına API ve React'i dağıt; HTTPS, CORS ve gizli yapılandırmayı kontrol et.
- [ ] PostgreSQL verilerinin yeniden başlatma ve yeniden dağıtım sonrasında korunduğunu doğrula; yedek ve geri yükleme denemesi yap.
- [ ] Yetki, arama, rezervasyon ve öneri akışlarını uçtan uca test et; kritik hataları düzelt.
- [ ] Kaynak verilerin başka bir ortamda nasıl hazırlanacağını ve demo hesapların nasıl kurulacağını belgele.
- [ ] Dört ML yöntemini, baseline karşılaştırmalarını ve sentetik veri sınırlamalarını bitirme raporunda açıkla.
- [ ] Mimari, veri modeli, test sonuçları, ekranlar ve demo yönergelerini tamamla.
- [ ] İsteğe bağlı: Yöntemler sabitlendikten sonra ayrı konuma farklı tohumlu simülasyon üretip bağımsız sentetik kontrol yap; mevcut veri dosyalarının üzerine yazma.

**Tamamlanma:** İnternetten kayıt/giriş, arama ve simülasyon rezervasyonu gösterilir; veriler yeniden başlatmada korunur; kurulum ve demo yönergeleri hazırdır.

## Proje boyunca kalite kuralları

- Her sprintte ilgili iş kuralları için gerekli testler ve kısa dokümantasyon aynı sprintte tamamlanır.
- HTTP, iş kuralları ve veri erişimi ayrı katmanlarda tutulur; gereksiz mikroservis veya karmaşık desen eklenmez.
- Parola, token ve kişisel bilgiler kaynak koda veya loglara yazılmaz; yetki kontrolleri sunucu tarafında yapılır.
- Fiyat ve süreleri hesaplarken birimler açık tutulur; öneri puanı satın alma olasılığı olarak sunulmaz.
- Model sonuçları basit baseline'larla birlikte ve veri/senaryo sınırlamalarıyla raporlanır.
- Git değişiklikleri incelenir; kullanıcı çalışmalarının ve kaynak verilerin yanlışlıkla silinmesi veya commit edilmesi önlenir.

## Sprint değerlendirme şablonu

Her sprint sonunda şu dört soru yanıtlanır:

1. Hangi görevler ve kabul kontrolleri tamamlandı?
2. Ne gösterilebiliyor, hangi testler geçti veya başarısız oldu?
3. Hangi risk veya belirsizlik ortaya çıktı?
4. Bir sonraki sprintte hangi görev, neden ve hangi kabul koşuluyla değiştirilecek?
