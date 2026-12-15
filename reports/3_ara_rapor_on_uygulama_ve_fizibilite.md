# FlightAI — 3. Ara Rapor

## Ön Uygulama ve Fizibilite

**Rapor tarihi:** 8 Aralık 2026

**Proje adı:** FlightAI — Uçuş Arama ve Kişiselleştirilmiş Öneri Sistemi

**Hazırlayan:** Ad Soyad / Öğrenci numarası

**Danışman:** Ad Soyad

## 1. Projenin amacı ve kapsamı

FlightAI, kullanıcının rota ve tarihe göre demo uçuşları aramasını, uygun uçuşları geçmiş tercihlerine göre sıralamasını ve gerçek ödeme yapılmadan simülasyon rezervasyonu oluşturmasını hedefleyen bir web uygulamasıdır. Projede geçmiş davranışlardan rota önerileri ve uçuş sıralaması üretilmesi de amaçlanmaktadır.

Veri kümesi ve müşteri davranışları akademik çalışma için hazırlanmış ve genişletilmiş simülasyon verileridir. Sistemde sunulacak uçuşlar gerçek havayolu envanterini, fiyatlarını veya güncel sefer takvimini temsil etmez. Bu rapor, geliştirme sürecindeki çalışan ön uygulamayı, deneyleri ve projenin uygulanabilirliğini değerlendirmektedir.

## 2. Ön uygulamanın mevcut durumu

### 2.1. Veri hazırlığı

Proje kapsamında 15 şehir ve 130 yönlü rotayı içeren **400.153 uçuş teklifi** hazırlanmıştır. Müşteri simülasyonu **15.000 müşteri, 107.673 arama ve 91.685 satın alma** kaydından oluşmaktadır. Müşteri ve satın alma kayıtları sentetiktir; gerçek kullanıcı hesaplarından ayrı tutulmaktadır.

Teklif, tarihli demo uçuşu ve rezervasyon kavramları birbirinden ayrılmıştır. Teklif, veri kümesindeki uçuş özelliklerini ve fiyatı; demo uçuşu belirli bir tarih için oluşturulan gösterimi; rezervasyon ise kullanıcının bu gösterime ilişkin simülasyon işlemini temsil eder. Kaynak veride para birimi açıkça belirtilmediğinden INR gösterimi bir varsayımdır ve kaynak doğrulanana kadar belirsizlik olarak korunmaktadır. Uçuş saatleri kesin saatler yerine sabah veya gece gibi kategorilerle ifade edilir.

### 2.2. Backend ve veritabanı prototipi

ASP.NET Core kullanılarak API, iş mantığı, veri erişimi ve varlık modellerinden oluşan katmanlı bir çözüm hazırlanmıştır. EF Core migration'ları ile PostgreSQL şeması oluşturulmuş, yerel bağlantı doğrulanmış ve veritabanına erişimi denetleyen `/health` uç noktası geliştirilmiştir. Bu uç nokta bir veritabanı bağlantı kontrolüdür; arama veya rezervasyon işlevlerinin tamamlandığını göstermez.

Veri modelinde uygulama kullanıcısı, sentetik müşteri, demo hesap bağlantısı, uçuş teklifi, demo uçuşu, rezervasyon ve sentetik satın alma ayrı varlıklar olarak tanımlanmıştır. İlişkiler ve gerekli anahtarlar veritabanında yapılandırılmıştır. Yeni kullanıcılara otomatik olarak sentetik geçmiş atanması planlanmamaktadır.

400.153 teklifin tamamı PostgreSQL'e aktarılmıştır. Ardından onaylanan alanlarla **15.000 sentetik müşteri ve 91.685 satın alma** aktarılmıştır. Aktarılan seçili alanlar kaynakla karşılaştırılmış, satın almaların müşteri ve teklif bağlantıları kontrol edilmiştir. Aktarımın ikinci çalıştırılmasında yeni kayıt oluşmamış ve üç kaynak CSV dosyasının SHA-256 özetleri değişmemiştir. Simülasyon aramaları veritabanına aktarılmamıştır.

### 2.3. Öneri ve sıralama prototipleri

Python ortamında Random Forest ile rota tahmini, Apriori ile yeni rota önerisi, içerik tabanlı uçuş sıralaması ve K-Means ile müşteri segmentasyonu üzerinde deneyler yürütülmüştür. Rota için geçmişe dayalı bir karşılaştırma yöntemi ve uçuş sıralaması için Python bileşeni bulunmaktadır. Bu bileşenler henüz API'ye bağlanmamıştır.

İçerik tabanlı sıralamanın C# ile uygulanabilirliği küçük bir teknik denemeyle incelenmiştir. Python ve C# uygulamaları; boş, tek ve çok adaylı listeler, geçmişsiz kullanıcı ve eşitlik durumlarını içeren altı sabit senaryoda aynı sıralamayı üretmiş, puanlar `10⁻¹²` toleransla eşleşmiştir. Bu bulgu yalnızca incelenen örnekler için geçerlidir; bütün girdilerde eşdeğerlik veya API entegrasyonu anlamına gelmez.

### 2.4. Demo takvimi ve uçuş arama ön uygulaması

İstanbul tarihine göre yarından başlayarak 49 günlük demo takvimi oluşturulmuştur. Her teklifin tarihi, arama günü ile `days_left` değerinin toplamına dayanır. API açılışta ve gün değiştiğinde takvimi arka planda yeniler; eski kayıtları korur ve aynı teklif–tarih çiftini tekrar oluşturmaz. Takvim hazırlanırken arama geçici olarak kullanılamaz. Bu uçuşlar gerçek takvim veya müsaitlik değildir.

`GET /api/flights` uç noktası kalkış şehri, varış şehri ve tek uçuş tarihiyle arama yapar. Fiyat varsayılan sıralamadır; süreye göre sıralama da seçilebilir. Sonuçlar 20 kayıtlık sayfalara ayrılır. API çıktısında simülasyon ve INR varsayımı belirtilir; şehir adları şu anda veri kümesindeki yazımla eşleşmelidir.

### 2.5. Kullanıcı ve oturum ön uygulaması

ASP.NET Core Identity ile kullanıcı kaydı, giriş, çıkış ve oturumdaki kullanıcının bilgilerini gösterme uç noktaları geliştirilmiştir. Kayıtta ad, soyad, telefon, e-posta ve parola alınır; giriş e-posta ve parola ile yapılır. E-posta benzersizdir. Parola en az sekiz karakter, büyük ve küçük harf ile rakam içermelidir. Identity parolayı düz metin yerine rastgele salt kullanarak PBKDF2 ile özetleyip saklar. E-posta ve telefon sahipliği doğrulaması henüz uygulanmamıştır.

Oturum çerezle yönetilir. Durum değiştiren kayıt, giriş ve çıkış istekleri için CSRF güvenlik anahtarı kontrol edilir. Başarısız giriş denemeleri için hesap kilitleme kuralları tanımlanmıştır. Yerel kullanım doğrulanmış olsa da yayın ortamı için HTTPS, çerez, farklı adreslerden erişim ve veri koruma anahtarlarının kalıcılığı ayrıca değerlendirilecektir.

### 2.6. Bekleyen simülasyon rezervasyonu

Giriş yapmış kullanıcı seçtiği demo uçuşu için `POST /api/reservations` üzerinden bekleyen rezervasyon oluşturabilir. İstek, uçuşun arama sonucundaki kimliğini ve gösterilen fiyatı içerir. Sistem kimliği oturumdan alır; CSRF anahtarını, uçuşun güncel takvimde seçilebilirliğini ve gösterilen fiyatın mevcut teklif fiyatıyla eşleşmesini kontrol eder. Uygun kayıtta durum `pending` olarak belirlenir ve oluşturulma zamanından 10 dakika sonrası için son geçerlilik zamanı kaydedilir. Uçuş özellikleri ve fiyat rezervasyonda anlık görüntü olarak saklanır.

Bu kayıt bir simülasyondur; ödeme yapılmaz ve koltuk ayrılmaz. 10 dakikalık sürenin kaydedilmesi uygulanmıştır; rezervasyonu onaylama, süresi dolan kaydın onaylanmasını engelleme ve kullanıcının yalnızca kendi rezervasyonlarını listeleme işlemleri henüz geliştirilmemiştir.

### 2.7. Swagger ve henüz tamamlanmamış bileşenler

Geliştirme ortamında Swagger arayüzü eklenmiştir. Uçuş arama, kullanıcı ve bekleyen rezervasyon uç noktaları bu arayüzden incelenip denenebilir. Rezervasyon isteğinde uçuş aramasındaki `id` değerinin `demoFlightId`, `price` değerinin `displayedPrice` olarak gönderileceği açıklanmıştır. Swagger, React kullanıcı arayüzü yerine geliştirme ve deneme aracıdır.

Rezervasyon onayı ve listeleme, önerilerin API entegrasyonu ve React arayüzü henüz geliştirilmemiştir. Yayın sağlayıcısı seçilmemiş; internet üzerinden erişim, üretim ortamında veri kalıcılığı ve yedekleme henüz doğrulanmamıştır. Dolayısıyla çalışma, tamamlanmış bir uçtan uca uygulama değil, çalışan ön uygulama bileşenlerinden oluşmaktadır.

## 3. Testler ve değerlendirme sonuçları

| Kontrol veya deney | Gözlenen sonuç | Kapsam ve sınır |
|---|---|---|
| PostgreSQL şeması ve bağlantısı | Yerel bağlantı doğrulandı; migration'lar uygulandı. | Yayın ortamı doğrulanmadı. |
| Teklif aktarımı | 400.153 teklif kaynak alanlarıyla eşleşti; tekrar çalıştırmada yeni kayıt eklenmedi. | Farklı yükler ve yayın ortamındaki arama performansı ölçülmedi. |
| Müşteri ve satın alma aktarımı | 15.000 müşteri ve 91.685 satın alma eşleşti; ilişkiler doğrulandı, tekrar çalıştırmada ekleme olmadı. | Yalnızca seçili alanlar aktarıldı; arama kayıtları kapsam dışıdır. |
| Python–C# sıralama denemesi | Altı sabit senaryoda sıra ve puanlar eşleşti. | Tüm girişler ve hata durumları test edilmedi. |
| Uçuş arama API'si | İlk ve son geçerli gün, geçersiz tarihler, aynı veya eksik şehir, boş, tek ve çok sonuç, sıralama ve sayfalama kontrol edildi. | 8 Aralık 2026'da yerel veritabanı ve örnek rotalarla doğrulandı. |
| Kayıt ve oturum | Kayıt, tekrar eden e-posta, zayıf parola, hatalı ve doğru giriş, oturum bilgisi ve çıkış denendi. | Yerel ortamda ve sınırlı senaryolarda doğrulandı. |
| Bekleyen rezervasyon | Giriş ve CSRF kontrolü, bulunmayan uçuş, değişmiş fiyat ve başarılı oluşturma denendi; 10 dakikalık süre ve uçuş/fiyat bilgileri yanıtta kontrol edildi. | Onay, sürenin dolması ve kullanıcılar arası rezervasyon erişimi henüz test edilemez; ilgili işlevler geliştirilmedi. |
| İçerik tabanlı sıralama | Sonraki dönemde kişisel yöntemin Top-1 değeri %39,95; en ucuz yöntemin %35,45 oldu. | 13.200 satın almalı, en az dört adaylı oturum; dönem önceki deneylerde görüldü. |
| Random Forest rota tahmini | 30 günlük yeniden değerlendirmede RF Top-3 %64,20; geçmişe dayalı yöntem %65,89 oldu. | 5.807 açık hedefli müşteri; dönem bağımsız nihai test değildir. |
| Apriori yeni rota önerisi | Yeni rota hedeflerinde Hit@3 %62,07; aynı şehir popülerlik karşılaştırması %61,78 oldu. | 1.753 yeni rota hedefi; küçük fark üstünlük kanıtı değildir. |
| K-Means segmentasyonu | Dört kümeli adayda yaklaşık silhouette 0,314 bulundu. | Keşifsel analizdir; önerilere katkısı gösterilmemiştir. |

Yerel performans denemesinde Bangalore–Mumbai rotası ve 9 Aralık tarihi için art arda yapılan 20 ısınmış HTTP isteğinin medyan süresi 10,3 ms, en düşük 9,4 ms ve en yüksek 20,0 ms ölçüldü. Bu tek bilgisayar ve tek sorgu için basit bir ölçümdür; eş zamanlı kullanıcıları, farklı rotaları veya yayın ortamını temsil etmez.

Top-1, doğru hedefin ilk sırada yer alma oranını; Top-3 veya Hit@3, ilk üç öneri içinde yer alma oranını ifade eder. Deneylerin veri kümesi, hedefi ve örneklem kapsamı farklı olduğundan tablodaki yüzdeler doğrudan birbirleriyle karşılaştırılmamalıdır. Satın alma olmayan aramalar veya müşteriler bazı başarı hesaplarının dışında kalmıştır. Tüm sonuçlar sentetik veriye özgüdür ve gerçek kullanıcı başarısı olarak yorumlanamaz. Sıralama puanı da satın alma olasılığı değildir.

Random Forest deneyinde basit geçmiş yöntemi daha iyi sonuç verdiği için ilk entegrasyonda geçmişe dayalı yaklaşım uygun bir adaydır. Apriori'nin yeni rota keşfinde kullanımı ayrıca değerlendirilecektir. K-Means ilk sürümde analiz amaçlı tutulacak; öneri kalitesine katkısı gösterilirse entegrasyonu yeniden ele alınacaktır.

## 4. Fizibilite değerlendirmesi

### 4.1. Teknik fizibilite

Katmanlı .NET yapısı, PostgreSQL bağlantısı ve tam veri aktarımı yerel ortamda çalışmıştır. Bu sonuç, seçilen veri modeli ve veri erişimi yaklaşımının ön uygulama düzeyinde uygulanabilir olduğunu göstermektedir. Python'daki sıralamanın C# ile sınırlı örneklerde eşleşmesi de entegrasyon için bir yol sunmaktadır.

Bununla birlikte farklı yükler altında sorgu performansı, rezervasyon onayı ve öneri entegrasyonu henüz doğrulanmadığından sistemin bütünü için teknik fizibilite kesinleşmemiştir. Kimlik doğrulama ve bekleyen rezervasyonun yerel denemeleri, bu işlevlerin ön uygulama düzeyinde çalıştığını göstermiştir. Sonraki aşamada yalnızca rota ve tarihe uygun adayların kişiselleştirilmesi planlanmaktadır.

### 4.2. Operasyonel fizibilite

Hedeflenen kullanıcı akışı kayıt/giriş, uçuş arama, sonuçların sıralanması ve simülasyon rezervasyonundan oluşmaktadır. Basit ve açıklayıcı bir arayüz geliştirildiğinde bu akışın akademik gösterim için kullanılabilir olması beklenmektedir. Ancak arayüz ve uçtan uca akış henüz mevcut olmadığı için kullanılabilirlik kullanıcı testleriyle doğrulanmamıştır. Ekranlarda uçuşların ve rezervasyonların simülasyon olduğu açıkça gösterilecektir.

### 4.3. Ekonomik fizibilite ve maliyetler

Geliştirme şu anda yerel ortamda yürütülmektedir. Yayın sağlayıcısı, kaynak kapasitesi ve kullanım hacmi seçilmediğinden kesin kurulum veya aylık işletme maliyeti hesaplanamamıştır. Kullanılan teknolojilerin seçimi tek başına toplam maliyeti belirlemez; barındırma, depolama ve emek maliyetleri ayrıca değerlendirilmelidir.

| Maliyet kalemi | Değerlendirme | Hesaplama için gerekli bilgi |
|---|---|---|
| Geliştirme ve test emeği | Analiz, kodlama, test ve raporlama için iş gücü gerekir. | Harcanan saat × saatlik birim maliyet. |
| API ve React barındırma | İnternete açık demo için uygulama çalıştırma kapasitesi gerekir. | Sağlayıcı, çalışma süresi ve kaynak paketi. |
| PostgreSQL | Kalıcı depolama ve veritabanı hizmeti gerekir. | Veri boyutu, işlem kapasitesi ve saklama süresi. |
| Yedekleme ve geri yükleme | Yedeklerin saklanması ve geri yüklemenin denenmesi gerekir. | Yedek sıklığı, saklama süresi ve depolama miktarı. |
| Alan adı, HTTPS ve ağ | Seçilen yayın mimarisine göre maliyet oluşabilir. | Alan adı, sertifika kapsamı ve trafik tahmini. |

Maliyet tahmini, sağlayıcı ve kapasite seçildikten sonra birim fiyat × beklenen kullanım üzerinden hazırlanacaktır; ücretsiz katmanların süre ve kaynak sınırları da ayrıca doğrulanacaktır. Yerel ön uygulama çalışıyor olsa da yayın ve süreklilik maliyetleri henüz kanıtlanmış değildir.

### 4.4. Takvim fizibilitesi

Sprint planı sabit tarih ve süreler içermemektedir. Veri ve ilk deneylerin hazır olması geliştirme için bir temel sağlasa da kalan işin toplam süresi ölçülmemiştir. Bu nedenle belirli bir teslim tarihi için yetişme garantisi verilemez. Arama, rezervasyon ve öneri entegrasyonu gibi bağımlı işler tamamlandıkça kalan iş ve süre yeniden değerlendirilecektir.

## 5. Riskler ve önlemler

| Risk | Etki | Planlanan önlem |
|---|---|---|
| Sentetik veride öğrenilen davranışların gerçek kullanıcıları temsil etmemesi | Öneri başarısı gerçek ortam için yanıltıcı yorumlanabilir. | Sonuçları simülasyon sınırlarıyla raporlamak; mümkünse bağımsız simülasyon ve ileride gerçek veriyle değerlendirmek. |
| Veri kümesinin para biriminin kesinleşmemesi ve saatlerin kategorik olması | Fiyat veya uçuş saatinin yanlış yorumlanması. | INR varsayımını ve kategorik saatleri açıkça belirtmek; veri kaynağını doğrulamak. |
| Python ve C# sıralamalarının ek girdilerde farklılaşması | Uygulamaya aktarılan öneri davranışı deneyden sapabilir. | Entegrasyon öncesi ek sınır ve hata durumlarında referans karşılaştırması yapmak. |
| Büyük veri üzerinde yavaş arama | Arayüz yanıt süresi ve kullanıcı deneyimi olumsuz etkilenebilir. | Rota/gün farkı indeksini gerçekçi sorgularla ölçmek; gerektiğinde sorgu ve indeksi iyileştirmek. |
| Yayında veri kaybı veya erişim kesintisi | Demo ve kullanıcı kayıtları kullanılamayabilir. | Kalıcı PostgreSQL depolaması seçmek; yeniden başlatma, yedek ve geri yüklemeyi sınamak. |
| Kimlik ve yetkilendirme hataları | Kullanıcıların başkalarının kayıtlarına erişmesi. | Sunucu tarafı yetki kontrolü, güvenli oturum ayarları ve farklı kullanıcılarla erişim testleri uygulamak. |
| Kalan kapsamın beklenenden uzun sürmesi | Teslim tarihi ve özellik kapsamı etkilenebilir. | Her sprint sonunda çalışan çıktıları ve bağımlılıkları gözden geçirip kalan işi yeniden planlamak. |

## 6. Proje takvimi ve sonraki adımlar

| Aşama | Durum | Planlanan çıktı |
|---|---|---|
| Sprint 1 — Mimari kararlar ve teknik denemeler | API iskeleti, yerel bağlantı ve sıralama denemesi yapıldı; yayın depolaması değerlendirmesi ertelendi. | Kritik teknik kararlar ve çalışan temel. |
| Sprint 2 — Veri modeli ve aktarım | Şema, tam teklif, sentetik müşteri ve satın alma aktarımı doğrulandı. | Tekrarlanabilir ve ilişkileri kontrol edilmiş veri zemini. |
| Sprint 3 — Demo takvim ve arama | Takvim, arama, sıralama ve sayfalama geliştirildi; temel kontroller yapıldı. | Çalışan arama API'si; gerçek gece geçişi ve farklı yükler sonraki gözlemlere açık. |
| Sprint 4 — Kullanıcı ve rezervasyon | Devam ediyor: kayıt/giriş/çıkış ve bekleyen rezervasyon oluşturma geliştirildi. | Süreye bağlı onay, kullanıcıya özel listeleme ve yetki testleri tamamlanacak. |
| Sprint 5 — Öneri entegrasyonu | Planlandı. | Rota önerisi ve uygun uçuşların kişiselleştirilmiş sıralaması. |
| Sprint 6 — React arayüzü | Planlandı. | Arama, sıralama ve rezervasyon akışının tarayıcıdan gösterimi. |
| Sprint 7 — Yayın ve teslim | Planlandı. | İnternetten erişilebilir demo, kalıcılık ve uçtan uca testler. |

Sonraki adım, bekleyen rezervasyonun yalnızca sahibi tarafından süresi içinde onaylanmasını ve kullanıcıya özel rezervasyon listesini geliştirmektir. Sonraki aşamalar arama sonucunu temel alarak ilerleyecektir. Sprint süreleri ve kesin teslim tarihleri ayrıca belirlenecektir.

## 7. Sonuç

Üçüncü ara rapor aşamasında veri aktarımı ve öneri deneylerinin yanında demo uçuş arama, kullanıcı kaydı ve girişi ile bekleyen simülasyon rezervasyonu ön uygulamaları geliştirilmiştir. Yerel kontroller bu bileşenlerin çalıştığını göstermektedir. Sistem bütününün uygulanabilirliği, rezervasyon onayı ve listeleme, öneri entegrasyonu, arayüz ve yayın aşamaları tamamlanıp uçtan uca test edildiğinde değerlendirilecektir.

## 8. Proje içi kaynaklar

- `FLIGHTAI_GUNCEL_SPRINT_PLANI.md` — güncel kapsam, bağımlılıklar ve sprintler.
- `backend/README.md` — yerel backend ve veri aktarımı yönergeleri.
- `reports/sprint1_teklif_ucus_rezervasyon_kararlari.md` — veri, tarih ve fiyat varsayımları.
- `reports/sprint1_siralama_teknik_deneme.md` — Python–C# karşılaştırması.
- `reports/random_forest_yeniden_degerlendirme_raporu.md` — 30 günlük rota tahmini.
- `reports/apriori_yeniden_degerlendirme_raporu.md` — yeni rota önerisi.
- `reports/icerik_siralama_revizyon_raporu.md` — uçuş sıralama sonuçları.
- `reports/kmeans_musteri_segmentasyonu_raporu.md` — segmentasyon deneyi.
