# FLIGHTAI: UÇUŞ ARAMA VE KİŞİSELLEŞTİRİLMİŞ ÖNERİ SİSTEMİ

## 4. Ara Rapor — Nihai Rapor ve Tez Formatı

- **Kurum / fakülte / bölüm:** [Doldurulacak]
- **Ders / bitirme çalışması:** [Doldurulacak]
- **Öğrenci adı ve numarası:** [Doldurulacak]
- **Danışman:** [Doldurulacak]
- **Rapor tarihi:** 19 Aralık 2026
- **Durum:** Yerel uygulama ve deney sonuçlarına dayalı taslak; çevrim içi yayın ve bazı dış servis entegrasyonları sürmektedir.

> Bu metin, mevcut proje kayıtları esas alınarak tez düzeninde hazırlanmıştır. Kurumun kapak, sayfa düzeni, kaynak gösterme ve teslim şablonu henüz paylaşılmadığından teslim öncesinde ilgili kurallara uyarlanmalıdır. Köşeli alanlar gerçek bilgilerle doldurulmalıdır.

## Özet

Bu çalışmada kullanıcı geçmişinden yararlanarak uçuş aramayı ve alternatif rota keşfini destekleyen FlightAI adlı bir web uygulaması geliştirilmiştir. Sistem; uçuş arama, kişiselleştirilmiş sıralama, rota önerisi, simülasyon rezervasyonu ve müşteri segmentlerine yönelik kampanyaları bir araya getirmektedir. Öneri ve analiz çalışmalarında Random Forest, Apriori temelli birliktelik kuralları, içerik tabanlı ağırlıklı sıralama ve K-Means yöntemleri kullanılmıştır. React kullanıcı arayüzü, ASP.NET Core API ve PostgreSQL veritabanı ile yerel bir uygulama oluşturulmuş; Random Forest tahmini için ayrıca Python servisi kullanılmıştır.

Sentetik verilerle yapılan 30 günlük yeniden değerlendirmede Random Forest için Top-3 rota tahmin başarısı %64,20; geçmişe dayalı karşılaştırma yöntemi için %65,89 bulunmuştur. Apriori temelli yöntem, yeni rota hedeflerinde Hit@3 açısından %62,07; aynı çıkış şehrindeki popüler rotaları kullanan karşılaştırma yöntemi %61,78 elde etmiştir. İçerik tabanlı sıralamanın seçilen deney sürümünde Top-3 %86,42, en ucuz önce sıralamasında %83,88 olarak ölçülmüştür. Dört segmentli K-Means adayının yaklaşık silhouette değeri 0,314'tür. Bu ölçümler farklı görev ve örneklemlere ait olduğundan doğrudan karşılaştırılamaz. Sonuçlar sentetik veriye ve tanımlı değerlendirme koşullarına bağlıdır; gerçek yolcu davranışına genellenemez. Sistem, gerçek uçuş satışı ve ödeme işlemi yerine simülasyon amacıyla geliştirilmiştir.

**Anahtar kelimeler:** uçuş önerisi, Random Forest, Apriori, K-Means, içerik tabanlı sıralama, müşteri segmentasyonu.

## 1. Giriş

Uçuş arama sistemlerinde kullanıcılara aynı rota ve tarihte birden fazla seçenek sunulabilir. Fiyat, seyahat süresi, aktarma ve kabin sınıfı gibi özelliklerin birlikte değerlendirilmesi seçim sürecini zorlaştırabilir. Kullanıcının önceki tercihlerini dikkate alan sıralama ve rota önerileri bu süreci destekleyebilir. Bununla birlikte bir önerinin kişiselleştirilmiş olması tek başına daha başarılı olduğunu göstermez; basit yöntemlerle karşılaştırılması gerekir.

Bu çalışmanın amacı, uçuş arama ve rezervasyon akışını bir öneri sistemiyle birleştiren gösterilebilir bir prototip geliştirmektir. Çalışma dört soruya odaklanır: (i) geçmiş satın almalarla sonraki rota tahmin edilebilir mi, (ii) geçmişte kullanılmayan rotalar birliktelik kurallarıyla önerilebilir mi, (iii) uçuş tekliflerinin sırası kullanıcı profiline göre iyileştirilebilir mi ve (iv) satın alma geçmişleri yorumlanabilir müşteri segmentlerine ayrılabilir mi?

Çalışmanın çıktısı gerçek havayolu rezervasyon altyapısı değildir. Uçuş tarihi, envanter, koltuk planı, ek hizmetler ve ödeme gibi alanlar gösterim amaçlı varsayımlar içerir. Veri kaynağında para birimi açıkça doğrulanmadığından uygulamadaki INR gösterimi varsayım olarak ele alınmıştır.

## 2. Kuramsal arka plan

### 2.1. Random Forest ve rota tahmini

Random Forest, birden fazla karar ağacının ürettiği tahminleri birleştiren bir topluluk öğrenmesi yöntemidir [1]. Bu projede amaç, kullanıcının tahmin tarihinden önceki satın alma geçmişinden bir sonraki rota için adaylar üretmektir. Uygulamada bu model arama öncesindeki “Sana önerilen rotalar” bölümünde kullanılır. Geçmişi bulunmayan kullanıcıya popüler rotalar gösterilir. Öneri, seçilen tarihte uçuş bulunduğunu garanti etmez.

### 2.2. Apriori ve rota keşfi

Apriori, işlem kümelerinde sık görülen öğe birlikteliklerinden yararlanarak kurallar üretir [2]. Bu çalışmada öğeler yönlü rotalardır; bir müşterinin geçmişindeki rotalar bir sepet olarak değerlendirilmiştir. Kullanıcının geçmişindeki bir rotayla ilişkili, henüz satın almadığı rotalar aday olarak sunulur. Yerel uygulamadaki yöntem, genel amaçlı tüm öğe kümelerini bulan bir uygulamadan ziyade bir rota → bir rota çiftlerine dayalı sınırlı bir uyarlamadır. Öneriler onaylanmış rezervasyondan sonraki ayrı keşif alanında gösterilir.

### 2.3. İçerik tabanlı sıralama

İçerik tabanlı yaklaşım, uçuşların özellikleriyle kullanıcının geçmişten çıkarılan tercihlerini birlikte değerlendirir. Bu çalışmada fiyat ve süre sırası, geçmiş fiyatına yakınlık, kabin uyumu ve havayolu geçmişi gibi bileşenler ağırlıklı olarak kullanılmıştır. Ağırlıklar öğrenilmiş model parametreleri değil, doğrulama deneyleriyle seçilmiş kurallardır. Üretilen puan satın alma olasılığı olarak yorumlanmaz.

### 2.4. K-Means ve segmentasyon

K-Means, gözlemleri özellik uzayındaki merkezlere yakınlıklarına göre kümelere ayıran bir yöntemdir [3]. Bu çalışmada satın alma sayısı, rota çeşitliliği, fiyat, süre, Business ve direkt uçuş oranı gibi özelliklerle müşteri grupları oluşturulmuştur. Segmentler yerel kampanya simülasyonunda kullanılır; segment adları gerçek kullanıcıların kesin tercihleri veya kampanya başarısının kanıtı değildir.

## 3. Veri kümesi ve hazırlık

Proje kayıtlarına göre genişletilmiş uçuş verisi 15 şehir ve 130 yönlü rotada 400.153 teklif içermektedir. Müşteri simülasyonu 15.000 müşteri, 107.673 arama ve 91.685 satın alma kaydından oluşmaktadır. Kaynak uçuş teklifleri sentetik tekliflerle genişletilmiş; müşteri profilleri ve davranış geçmişleri simülasyonla oluşturulmuştur. Dolayısıyla bütün tekliflerin veya müşteri hareketlerinin gerçek dünyada gözlendiği iddia edilmemektedir.

Kaynak tekliflerde gerçek seyahat tarihi ve saatlik sefer planı bulunmadığından `days_left` alanından hareketli bir demo takvimi üretilmiştir. Uygulama, İstanbul tarihine göre yarından başlayarak 49 gün için arama yapılmasına izin verir. Kalkış ve varışlar kesin saatler yerine “sabah” ve “akşam” gibi kategorilerle gösterilir. 49 günlük sınır ve aynı güne gidiş-dönüş seçimi simülasyon kararlarıdır; gerçek sefer saatlerinin uyumluluğu doğrulanmaz.

**Veri kaynağına ilişkin eksik bilgi:** Ham uçuş veri kümesinin yayımlayıcısı, başlığı, adresi ve lisansı teslim öncesinde özgün kaynak üzerinden doğrulanıp kaynakçaya eklenmelidir. Kaynak tespit edilmeden bu bilgiler varsayılmamıştır. Üretilen teklif ve müşteri verilerindeki varsayımlar [4] ve [5]'te açıklanmaktadır.

## 4. Sistem tasarımı ve gerçekleştirim

### 4.1. Mimari

| Bileşen | Görev |
|---|---|
| React / Vite arayüzü | Kayıt ve giriş, arama, öneriler, rezervasyon, kampanya ve yönetici ekranları. |
| ASP.NET Core API | İş kuralları, kullanıcı oturumu, uçuş arama, rezervasyon, kampanya ve yetkilendirme işlemleri. |
| PostgreSQL ve EF Core | Uçuş teklifleri, demo uçuşları, kullanıcılar, rezervasyonlar, sentetik geçmiş ve kampanya kayıtları. |
| Python Random Forest servisi | Uygun kullanıcı geçmişinden rota tahmini üretme. |

Kullanıcı arayüzü API'ye istek gönderir; API gerekli verileri veritabanından alır ve rota tahmini gerektiğinde Python servisine başvurur. Bu servis yerel geliştirme için yapılandırılmıştır; yayın mimarisi henüz doğrulanmamıştır.

### 4.2. Kullanıcı ve güvenlik

Kayıtta ad, soyad, telefon, e-posta, parola ve yetişkinlik beyanı alınır. Giriş e-posta ve parola ile yapılır. ASP.NET Core Identity parola özetleme ve oturum yönetiminde kullanılır; durum değiştiren isteklerde CSRF kontrolü uygulanır. Şifre sıfırlama yerel geliştirme akışında denenmiştir; gerçek e-posta gönderimi henüz uygulanmamıştır.

Genel yönetici ve havayolu yöneticisi rolleri tanımlanmıştır. Havayolu yöneticisinin rezervasyon ve kampanya kapsamı sunucu tarafında kendi havayoluyla sınırlandırılır. Kişisel bilgilerin korunması ve yayın ortamı güvenliği için HTTPS, çerez ve kalıcı veri koruma anahtarı yapılandırması, yetki kontrolleri ve veri saklama kararları yayın öncesinde ayrıca doğrulanmalıdır.

### 4.3. Uçuş arama ve rezervasyon

Kullanıcı kalkış, varış ve tarih seçerek uçuş arar; tek yön veya gidiş-dönüş seçebilir. Sonuçlar fiyat, süre veya giriş yapmış kullanıcılar için kişiselleştirilmiş sıralamayla gösterilir. Yolcu ve iletişim bilgileri alınır; kullanıcı simülasyon bagaj ve koltuk seçeneklerini seçebilir.

Rezervasyon önce 10 dakika geçerli bekleyen kayıt olarak oluşturulur. Uçuş kapasitesi, koltuk seçilmese de etkin rezervasyonlar üzerinden kontrol edilir; kapasitesi dolu uçuşlar sonuçlardan dışlanır. Başarılı **test ödemesi** sonrasında kayıt onaylanır. Fiyat, ek bagaj ve koltuk ücretleri simülasyondur; gerçek bilet düzenlenmez ve banka işlemi gerçekleşmez.

### 4.4. Kampanyalar ve yönetim

K-Means segmentine göre kullanıcıya uygun kampanyalar gösterilebilir. Kampanya indirimi uygun uçuş ücretine uygulanır; bagaj ve koltuk ücretlerinden düşülmez. Başarılı kullanımın ardından aynı kampanya için 30 günlük bekleme kuralı vardır. Rezervasyon oluşturulurken uygun kampanya ve indirim tutarı kaydedilir; yönetici oranı değiştirse bile o rezervasyonun geçerlilik süresi boyunca kaydedilen tutar korunur. Kullanım hakkı ödeme sırasında yeniden kontrol edilir.

Genel yönetici sistem genelindeki kampanyaları yönetebilir. Havayolu yöneticisi kendi havayoluna ait kampanyalarla ve yetkili olduğu uçuş bilgileriyle sınırlandırılır. Yönetim ekranında genel bakış, rezervasyon listeleme/filtreleme ve kampanya oluşturma/düzenleme işlevleri yer alır.

## 5. Deney tasarımı ve ölçütler

Deneylerde eğitim, doğrulama ve sonraki değerlendirme için zaman sırası dikkate alınmıştır; tahmin anında bilinmeyen gelecek satın alma bilgileri model girdisine katılmamıştır. Sonraki dönem önceki çalışmalar sırasında incelendiğinden, burada raporlanan sonuçlar tamamen bağımsız ve ilk kez görülen nihai test olarak sunulamaz.

**Top-1**, doğru hedefin ilk sırada; **Top-3 / Hit@3**, ilk üç öneri içinde bulunma oranıdır. **MRR**, doğru sonucun sıralamadaki konumunu ters sıra üzerinden özetler. **Silhouette**, kümelerin aynı kümedeki ve diğer kümelerdeki noktalara göre ayrışmasını özetleyen bir iç değerlendirme ölçütüdür; tek başına iş yararını göstermez. Her ölçüt kendi deneyinin örneklemine bağlıdır.

## 6. Deney sonuçları

### 6.1. Random Forest

19 Ekim 2025 tarihli 30 günlük yeniden değerlendirmede, hedefi açık olan 5.807 müşteri üzerinde aşağıdaki sonuçlar raporlanmıştır [6]:

| Yöntem | Top-1 | Top-3 |
|---|---:|---:|
| Random Forest | %40,42 | %64,20 |
| Geçmişe dayalı karşılaştırma | %42,07 | %65,89 |

Geçmişi olan 14.477 müşterinin 8.621'i hedef penceresinde satın alma yapmadığından rota başarısı hesabına alınmamıştır. Genel sonuçta karşılaştırma yöntemi daha başarılıdır. Keşifsel alt grupta 1–2 geçmiş satın alımı olan müşterilerde RF Top-3 %55,63, karşılaştırma %41,28; altı ve üzeri geçmiş satın alımda sırasıyla %69,01 ve %76,33'tür. Bu bulgular modelin her grupta aynı düzeyde performans göstermediğine işaret eder; alt grupların belirsizliği ayrıca incelenmelidir. Model kullanıcı kararıyla uygulamada rota önerisine bağlanmıştır; bu seçim genel performans üstünlüğü anlamına gelmez.

### 6.2. Apriori

Yeni rota hedefi olan 1.753 müşteri örneğinde Apriori temelli yöntemin Hit@3 değeri %62,07, aynı çıkış şehrindeki popüler yeni rotaları öneren yöntemin değeri %61,78'dir [7]. Fark küçük olduğundan Apriori'nin üstünlüğü gösterilmiş kabul edilemez. Yeni rota hedefi gerçekleşme sonrasında bilindiği için bu oran tüm müşterilerdeki başarı oranı değildir. Popüler rotalarla tamamlanan sürüm üç öneri kapsamını artırmıştır.

### 6.3. İçerik tabanlı sıralama

Satın alma ile sonuçlanan ve en az dört aday içeren 13.200 sonraki dönem aramasında seçilen ağırlıklı sıralama ve karşılaştırmalar şöyledir [8]:

| Yöntem | Top-1 | Top-3 | MRR |
|---|---:|---:|---:|
| Seçili kişiselleştirilmiş sıralama | %39,95 | %86,42 | 0,6285 |
| En ucuz önce | %35,45 | %83,88 | 0,5959 |
| En kısa önce | %30,44 | %71,21 | 0,5411 |
| Fiyat–süre dengeli karşılaştırma | %39,33 | %79,59 | 0,6134 |

Bu sonuçlar yalnızca satın almalı ve en az dört adaylı aramalar için geçerlidir; çoğu aramada aday sayısının sınırlı olması Top-3 yorumunda dikkate alınmalıdır. Satın almayla sonuçlanmayan aramalar için aynı başarı iddia edilemez.

### 6.4. K-Means

Satın alma geçmişi bulunan 14.107 müşterilik eğitim kesitinde, log fiyat ve altı özellik kullanan dört kümeli aday için yaklaşık silhouette 0,314 bulunmuştur [9]. Farklı rastgele başlangıçlara karşı ARI 0,9983–1,0000 aralığındadır; bu sonuç yalnızca aynı veri ve ön işlemedeki başlangıç kararlılığını gösterir. Küme profillerinden ekonomi, direkt uçuş, Business ve sık seyahat temalı kampanyalar türetilmiştir. Kampanyaların dönüşüme veya kullanıcı memnuniyetine etkisi ölçülmemiştir.

## 7. İşlevsel test ve doğrulama

| Kontrol edilen işlev | Yerel gözlem | Sınır |
|---|---|---|
| Kayıt ve oturum | Kayıt ve giriş kullanıcı tarafından denenmiştir; hatalı giriş mesajı kontrol edilmiştir. | Kapsamlı güvenlik testi ve dış ortam doğrulaması yapılmamıştır. |
| Uçuş arama | Sonuç ve boş sonuç durumları kullanıcı tarafından kontrol edilmiştir. | Tüm rota/tarih birleşimleri ve yük koşulları incelenmemiştir. |
| Rezervasyon | Tek yön, gidiş-dönüş, oluşturma, onay ve süre dolumu yerel senaryolarda denenmiştir. | Gerçek havayolu sistemiyle entegrasyon yoktur. |
| Kapasite | Ekonomi ve Business için doluluk sonrasında uçuşun görünmemesi kullanıcı tarafından denenmiştir. | Testler gerçek envanteri temsil etmez. |
| Öneriler | Random Forest, popüler rota ve rezervasyon sonrası keşif örnekleri kullanıcı tarafından görüntülenmiştir. | Örnek çıktıların görünmesi istatistiksel başarı testi değildir. |
| Kampanya ve yönetim | Yetki kapsamı, kampanya gösterimi, indirim ve rezervasyon süresince sabit tutar yerel olarak denenmiştir. | Otomatik ve manuel denemeler kapsamlı bağımsız güvenlik denetimi değildir. |
| Arayüz | Frontend derlemesi ve lint kontrolü son değişikliklerde başarılıdır. | Tarayıcı, ekran boyutu ve erişilebilirlik için kapsamlı test matrisi yoktur. |

Yukarıdaki testler yerel geliştirme ortamındaki kayıtlara ve kullanıcının bildirdiği gözlemlere dayanmaktadır. Tarih, test ortamı, adımlar ve beklenen/gerçek sonuçların ekran görüntüleri teslim öncesinde kurumsal test şablonuna eklenmelidir. Canlı ortamda yük, kesinti, eşzamanlı kullanım, gerçek e-posta ve gerçek ödeme testi yapılmış gibi değerlendirilmemelidir.

## 8. Tartışma ve sınırlamalar

Birinci bulgu, karmaşık bir yöntemin her zaman basit bir karşılaştırma yönteminden daha iyi olmadığıdır. RF genel Top-3'te geçmiş yönteminin gerisinde kalırken daha az geçmişi bulunan grupta daha yüksek sonuç üretmiştir. Apriori ile popülerlik yöntemi arasındaki küçük fark da yeni rota görevi için ek değerlendirme gerektirmektedir.

İkinci olarak, içerik tabanlı sıralama incelenen satın almalı aramalarda en ucuz sıralamasına göre iyileşme göstermiştir; ancak ağırlıklar kural tabanlıdır ve seçilmiş sentetik oturumlarda değerlendirilmiştir. K-Means'in kararlı kümeler üretmesi kampanyaların müşterilere fayda sağladığını tek başına göstermez.

Başlıca sınırlama, müşteri davranışlarının simülasyonla oluşturulmasıdır. Model, simülatörün kurallarını öğrenmiş olabilir. Deney döneminin daha önce görülmesi, satın alma olmayan örneklerin bazı ölçümlerden çıkarılması, gerçek zamanlı uçuş saatleri ve envanterin bulunmaması ve gerçek kullanıcı değerlendirmesinin yapılmamış olması genellenebilirliği sınırlar. Bağımsız simülasyon tohumları, farklı zaman pencereleri ve mümkünse uygun izinlere sahip gerçek verilerle yeni değerlendirme gelecekteki çalışmadır.

## 9. Tamamlanma durumu ve gelecek çalışmalar

Yerel uygulamada arama, öneri, simülasyon rezervasyonu ve ödeme, kampanya yönetimi ve yetki kapsamları çalışır durumdadır. Aşağıdakiler bu rapor tarihinde **henüz tamamlanmamıştır**:

1. Uygulamanın internete açık ortamda yayınlanması ve tüm servislerin bu ortamda birlikte doğrulanması.
2. Gerçek e-posta sağlayıcısı ile parola sıfırlama entegrasyonu.
3. İyzico test ortamı entegrasyonu; mevcut ödeme yerel simülasyondur.
4. Yayın ortamı için veri aktarımı, yedekleme, gizli anahtar yönetimi, HTTPS ve kalıcı veri koruma ayarlarının doğrulanması.
5. Bağımsız model değerlendirmesi, performans/yük ve kapsamlı kullanılabilirlik testleri.

Bazı öneri ve parola sıfırlama uç noktaları geliştirme ortamına özgüdür; yayın öncesinde kontrollü olarak yeniden ele alınmaları gerekir. Sunum ve teslim tarihleri paylaşılmadığından kalan işler için kesin süre veya maliyet verilmemiştir.

## 10. Sonuç

FlightAI, sentetik veriye dayalı kişiselleştirme yöntemlerinin bir uçuş arama ve simülasyon rezervasyonu akışı içinde nasıl kullanılabileceğini gösteren yerel bir prototiptir. Deney sonuçları içerik tabanlı sıralamada belirli bir karşılaştırmaya göre iyileşme gösterirken, RF ve Apriori için basit yöntemlerin güçlü karşılaştırma noktaları olduğunu ortaya koymuştur. Bu nedenle çalışmanın katkısı yalnızca model kullanımı değil, modellerin uygulamadaki rollerinin ayrılması ve sonuçlarının sınırlamalarıyla birlikte değerlendirilmesidir. Gerçek dünya başarısı, çevrim içi işletim ve gerçek ödeme ise bu çalışmada henüz doğrulanmamıştır.

## Kaynakça

[1] L. Breiman, “Random Forests,” *Machine Learning*, c. 45, ss. 5–32, 2001. https://doi.org/10.1023/A:1010933404324

[2] R. Agrawal ve R. Srikant, “Fast Algorithms for Mining Association Rules,” *Proceedings of the 20th International Conference on Very Large Data Bases*, ss. 487–499, 1994. https://www.vldb.org/conf/1994/P487.PDF

[3] J. MacQueen, “Some Methods for Classification and Analysis of Multivariate Observations,” *Proceedings of the Fifth Berkeley Symposium on Mathematical Statistics and Probability*, 1967. https://sci2s.ugr.es/keel/pdf/algorithm/congreso/1967-MacQueen-MSP.pdf

[4] FlightAI proje dosyası, “Rota ve teklif varsayımları,” `reports/flight_booking_route_assumptions.md`.

[5] FlightAI proje dosyası, “Müşteri simülasyonu,” `src/customer_simulation/README.md`.

[6] FlightAI proje dosyası, “Random Forest: 30 günlük yeniden değerlendirme,” `reports/random_forest_yeniden_degerlendirme_raporu.md`.

[7] FlightAI proje dosyası, “Apriori: 30 günlük yeniden değerlendirme,” `reports/apriori_yeniden_degerlendirme_raporu.md`.

[8] FlightAI proje dosyası, “İçerik tabanlı uçuş sıralaması: revizyon,” `reports/icerik_siralama_revizyon_raporu.md`.

[9] FlightAI proje dosyası, “K-Means müşteri segmentasyonu: ilk deney,” `reports/kmeans_musteri_segmentasyonu_raporu.md`.

[10] Ham uçuş veri kümesi: **[Yayımlayıcı, veri kümesi adı, bağlantı, lisans ve erişim tarihi doğrulanarak eklenecek.]**

## Ekler — Teslim öncesi tamamlanacaklar

- Kurumun tez şablonuna göre kapak, içindekiler, numaralandırma ve sayfa biçimi.
- Öğrenci ve danışman bilgileri; varsa ders ve proje teslim tarihi.
- Veri kümesinin özgün kaynağı ve kullanım koşulları.
- Sistem mimarisi, arama, rezervasyon, kampanya ve admin ekran görüntüleri; her şekil için numara ve açıklama.
- Gerekiyorsa veri aktarımı ve test senaryolarının ayrıntılı tabloları.
- Yayın ve dış servisler tamamlanırsa bu rapordaki durum ve test bulgularının güncellenmesi.
