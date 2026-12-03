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
- ASP.NET Core solution ve React uygulaması henüz oluşturulmadı.
- Yerelde henüz Git'e eklenmemiş çalışmalar bulunuyor; ilk sprintte kayıp riski ve sürümleme durumu kontrol edilecek.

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
SQLite                Tek uygulama örneği için kalıcı depolama

FlightAI.Entities     Katmanların kullandığı temel modeller
Python ML             Deneyler ve sıralama için referans davranış
```

Uygulama internetten erişilebilir olacaktır. Yayın sağlayıcısı ve kimlik doğrulama tekniği henüz seçilmedi. İlk aday, Python'daki ağırlıklı sıralama mantığını C# içinde uygulamak ve referans örneklerle eşdeğerliğini doğrulamaktır; sonuç uygun değilse entegrasyon kararı yeniden değerlendirilir.

## Genel görünüm

| Sprint | Odak | Gösterilebilir çıktı |
|---|---|---|
| 1 | Mimari kararlar ve küçük teknik denemeler | Çalışan katmanlı API iskeleti ve kritik kararlar |
| 2 | Veri modeli ve aktarım | Örnek veriyle doğrulanmış SQLite şeması |
| 3 | Demo takvim ve uçuş arama | Rota ve tarihe göre çalışan arama API'si |
| 4 | Kullanıcı ve rezervasyon | Kayıt/giriş ve simülasyon rezervasyonu API'si |
| 5 | Öneri entegrasyonu | API üzerinden çalışan rota önerisi ve uçuş sıralaması |
| 6 | React arayüzü | Arama ve rezervasyon akışını gösteren arayüz |
| 7 | Yayın, uçtan uca doğrulama ve teslim | İnternette erişilebilir, kalıcılığı doğrulanmış demo |

## Sprint 1 — Mimari kararlar ve teknik denemeler

**Amaç:** Sonraki geliştirmeleri etkileyecek riskleri erken belirlemek ve dört katmanlı .NET iskeletini çalıştırmak.

- [ ] Git durumunu incele; yerel notebook, rapor ve Python bileşenlerinin sürümleme ihtiyacını belirle. Kullanıcının değişikliklerini koru.
- [ ] Teklif, tarihli uçuş ve rezervasyon kavramları için ilk kararları yaz. `days_left` değerinin arama tarihi, kalkış tarihi ve fiyatla ilişkisini örneklerle belirle.
- [ ] Veri setinin para birimini ve demo uçuş saatlerinin nasıl yorumlanacağını kaynaktan doğrula; belirsiz kalan kararları kaydet.
- [ ] `FlightAI.sln` ve API, Business, DataAccess, Entities projelerini oluştur; uygun proje referanslarını ve DI yapısını kur.
- [ ] EF Core/SQLite bağlantısını ve API sağlık kontrolünü çalıştır.
- [ ] Python ile C# sıralamasını birkaç sabit örnekte karşılaştır: boş, tek ve çok aday; eşit puan; geçmişsiz kullanıcı.
- [ ] Yayın sağlayıcısı seçeneklerinde HTTPS, kalıcı SQLite dosyası, yeniden başlatma ve yedekleme koşullarını araştır. Yayın yapmadan önce kalıcılığı küçük bir örnekle doğrula.
- [ ] Gerçek kayıt/giriş için React dağıtımına uygun kimlik yaklaşımını belirle.

**Tamamlanma:** Solution derlenir; API ve SQLite bağlantısı gösterilir; takvim/fiyat, kimlik ve entegrasyon kararları veya çözülemeyen noktalar belgelenir; kalıcı yayın depolaması için uygulanabilir yol belirlenir.

## Sprint 2 — Veri modeli ve aktarım

**Amaç:** Gerçek kullanıcılar, sentetik geçmiş, teklifler ve demo uçuşları için tutarlı veri zemini kurmak.

- [ ] Uygulama kullanıcısı ile sentetik müşteriyi ayrı modeller olarak tanımla; demo hesap bağlantısını açıkça modelle.
- [ ] Uçuş teklifi, tarihli demo uçuşu ve rezervasyon modellerini ve ilişkilerini oluştur.
- [ ] Teklif kimliğini ve orijinal/sentetik kaynak bilgisini koru; gerekli tekillik ve ilişki kurallarını tanımla.
- [ ] EF Core migration'ını oluştur ve boş veritabanında uygula.
- [ ] Önce küçük örnek veri için teklif ve gerekli sentetik müşteri geçmişi aktarımını hazırla.
- [ ] Aktarımı tekrar çalıştır; tekrar kayıt oluşmadığını ve kaynak CSV'lerin değişmediğini doğrula.
- [ ] Örnek aktarım doğrulandıktan sonra tam teklif aktarımını, sayımları ve sorgu indekslerini kontrol et.

**Tamamlanma:** Şema ve örnek aktarım çalışır; temel ilişkiler ve tekrar çalıştırma kontrolü geçer. Tam veri aktarımı tamamlanmamışsa engel ve kalan iş sprint değerlendirmesinde görünür olur.

## Sprint 3 — Demo takvim ve uçuş arama

**Amaç:** Kullanıcının seçtiği rota ve tarihe uygun demo uçuşları sunmak.

- [ ] Sprint 1'de kararlaştırılan `days_left`, saat dilimi, tarih ve fiyat kurallarına göre yaklaşık 30 günlük demo takvimi oluştur.
- [ ] Takvim üretiminin tekrar çalıştırılma ve tarih yenileme davranışını tanımla.
- [ ] Kalkış, varış ve tarih filtrelerini içeren arama servisi ve controller'ı geliştir.
- [ ] Fiyat ve süreye göre sıralama, sayfalama ve geçersiz istek kontrolleri ekle.
- [ ] Sıfır, tek ve çok adaylı sonuçları; tarih ve rota sınırlarını doğrula.
- [ ] Swagger veya basit bir istemciyle arama akışını göster.

**Tamamlanma:** API yalnızca istenen rota ve tarihe uygun demo adayları döndürür; boş sonuç ve hatalı istekler anlaşılırdır; takvim varsayımları belgelenir.

## Sprint 4 — Kullanıcı ve rezervasyon

**Amaç:** Gerçek hesapla giriş yapan kullanıcının simülasyon rezervasyonu oluşturması ve yalnızca kendi kayıtlarını görmesi.

- [ ] Seçilen kimlik yaklaşımıyla kullanıcı kayıt ve giriş endpoint'lerini geliştir; parola güvenli saklansın.
- [ ] Yeni kullanıcıların geçmişsiz başlamasını ve demo hesapların belirlenmiş sentetik geçmişe bağlanmasını sağla.
- [ ] Uygun demo uçuşu için rezervasyon oluştur ve kullanıcıya ait rezervasyonları listele.
- [ ] Rezervasyonda uçuş ve fiyatın o andaki anlık görüntüsünü sakla.
- [ ] Kullanıcının başka bir kullanıcının rezervasyonunu göremediğini doğrula.
- [ ] Geçersiz uçuş, giriş ve rezervasyon istekleri için hata davranışını test et.

**Tamamlanma:** İki farklı kullanıcıyla kayıt/giriş ve rezervasyon akışı gösterilir; kullanıcı verileri ayrıdır ve rezervasyonun simülasyon olduğu açıktır.

## Sprint 5 — Öneri entegrasyonu

**Amaç:** Doğru aday uçuşlara kişiselleştirilmiş sıralama ve ana sayfaya rota önerisi eklemek.

- [ ] Sprint 1 teknik denemesine göre Python–.NET entegrasyon yöntemini kesinleştir.
- [ ] Geçmişe dayalı rota baseline'ını API'ye bağla; geçmişsiz kullanıcıya popüler rota davranışını ekle.
- [ ] Kullanıcının arama anından önceki gözlemlenebilir satın almalarından sıralama profili üret.
- [ ] Önce rota ve tarih için uygun adayları getir; yalnızca bu adayları kişiselleştir.
- [ ] Kişiselleştirilmiş, en ucuz ve en kısa sıralama seçeneklerini API'de sun.
- [ ] Python referansıyla sıralama eşdeğerliğini; boş, tek ve çok aday durumlarını doğrula.
- [ ] Apriori'nin yeni rota keşif alanında kullanılıp kullanılmayacağını sonuç ve kapsam üzerinden kararlaştır. Yeni tamamlama kuralı seçilirse önce doğrulama yap.
- [ ] K-Means'i ilk sürümde analizde tut; öneriye eklenmesi ancak ayrıca katkısı ölçülürse değerlendirilir.

**Tamamlanma:** Demo ve yeni kullanıcı senaryolarında öneri ve sıralama endpoint'leri çalışır; uygun olmayan uçuşlar eklenmez; Python–C# referans kontrolleri geçer.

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
- [ ] SQLite dosyasının yeniden başlatma ve yeniden dağıtım sonrasında korunduğunu doğrula; yedek ve geri yükleme denemesi yap.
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
