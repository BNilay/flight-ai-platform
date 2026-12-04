# Sprint 1: Teklif, uçuş ve rezervasyon kararları

Bu kararlar demo için ilk tasarımdır. Kaynak veri gerçek bir uçuş takvimi, envanter veya aynı uçuşun zaman içindeki fiyat geçmişini içermediğinden bunları oluşturmaz ya da kanıtlamaz.

## Kavramlar

- **Teklif:** Veri setindeki `offer_id` ile tanımlanan kayıt; rota, havayolu, kabin, süre, `days_left` ve o gözlemdeki fiyatı içerir. `flight` kodu tek başına benzersiz değildir. Teklifin kaynak veya sentetik olduğu korunur.
- **Tarihli demo uçuşu:** Bir rota ve kalkış tarihi için uygulamanın ürettiği simülasyon kaydıdır. Teklif kaydı tek başına gerçek veya tarihli bir uçuş değildir. Aynı uçuş için farklı günlerdeki teklifleri eşleştirecek güvenilir bir anahtar veri setinde yoktur.
- **Rezervasyon:** Giriş yapmış kullanıcının seçtiği demo uçuşu ve o anda sunulan teklifle kurduğu simülasyon ilişkisidir. Gerçek ödeme veya koltuk garantisi yoktur. Uçuş bilgileri ve fiyat rezervasyon anında kopyalanarak sonraki değişikliklerden bağımsız saklanır.

Kullanıcı, gerçek rezervasyon deneyimine daha yakın olması için iki adımlı akışı seçti: uçuş seçildiğinde veritabanında bekleyen simülasyon rezervasyonu oluşturulur ve bilgiler gösterilir; kullanıcı ayrıca onayladıktan sonra rezervasyon tamamlanır. Bekleyen rezervasyon oluşturulduğu andan itibaren 10 dakika geçerlidir; süre dolduktan sonra onaylanamaz ve kullanıcı yeniden uçuş seçer. Seçim anında gösterilen fiyat bekleyen kayda kopyalanır ve bu süre içinde onaylandığında aynı fiyat kullanılır; sonradan teklifin fiyatı değişse de kayıtlı fiyat değişmez. Bu süre ve fiyat sabitleme proje için seçilen demo kurallarıdır. Bekleyen kayıt gerçek koltuk ayırmaz; gerçek ödeme ve biletleme yapılmaz.

## Arama günü, kalkış günü ve fiyat

`days_left`, arama ve kalkışın takvim tarihleri arasındaki gün farkıdır: `kalkış tarihi - arama tarihi`. İlk demo kuralında yalnızca `days_left` değeri bu farka eşit olan ve aranan rota ile eşleşen teklifler adaydır. Fiyat, eşleşen teklifin kendi fiyatıdır; gün farkına ikinci bir katsayı uygulanmaz. Geçmiş tarihler ve aynı gün için kaynakta teklif yoksa sonuç boş döner. Takvim sınırları ve saat dilimi ayrıca kararlaştırılacaktır.

Örneğin 1 Mayıs'ta 10 Mayıs için arama yapıldığında fark 9 gündür ve o rota için `days_left = 9` teklifleri seçilir. Bu teklifler arasında fiyatı 5.000 olan biri seçilirse rezervasyona 5.000 kaydedilir. 2 Mayıs'ta aynı kalkış tarihi için fark 8 gündür; bu kez `days_left = 8` kayıtları kullanılır. Bunların fiyatı farklı olabilir, ancak kayıtlar arasında aynı fiziksel uçuşun fiyatının değiştiği sonucuna varılamaz. Rezervasyonun önceki 5.000 tutarı değişmez. Rakamlar açıklama amaçlıdır; para birimi ayrıca kaynaktan doğrulanacaktır.

Bu tasarımda her tarih için aynı teklif havuzu gün farkına göre yeniden kullanılabilir; bu, gerçek müsaitlik veya fiyat tahmini değildir. Kullanıcıya simülasyon olduğu açıkça gösterilmelidir. Takvim üretiminde aynı tarihli demo uçuşu ile teklifi nasıl ilişkilendireceğimiz ve veri bulunmayan günlerin davranışı Sprint 2–3 uygulamasında doğrulanacaktır.

## Para birimi ve saat gösterimi

- Fiyatlar demoda Hint rupisi (INR, ₹) olarak gösterilecek; TL'ye veya başka bir para birimine dönüştürülmeyecek. Proje analizleri fiyatları INR olarak kullanır ve aynı şema ve satır sayısına sahip veri kümesini inceleyen [bir çalışma](https://github.com/Stanley-Chow/flight-price-prediction-and-pricing-analysis) fiyatları ₹ ile gösterir. Bununla birlikte yerel CSV para birimini belirtmez ve yerel dosyanın tam kökeni bağımsız olarak kesinleştirilmemiştir; INR bu nedenle belgelenmiş bir varsayımdır.
- Kalkış ve varış için veri setindeki günün bölümü kategorileri Türkçe gösterilecek; kesin saat üretilmeyecek. `Early_Morning`: sabah erken, `Morning`: sabah, `Afternoon`: öğleden sonra, `Evening`: akşam, `Night`: gece, `Late_Night`: gece geç saatler. Bu etiketlere doğrulanmamış saat aralıkları atanmaz.
- `duration` saat cinsinden süreyi ifade eder; günün bölümü kategorileri kesin saat veya varış tarihini hesaplamaya yetmez. Kullanıcıya uçuşların simülasyon olduğu gösterilecektir.

## Dayanaklar

- [Müşteri simülasyonu açıklaması](../src/customer_simulation/README.md): aynı rota ve tam `days_left` eşleşmesi; simüle edilmiş tarihler.
- [Rota ve teklif varsayımları](flight_booking_route_assumptions.md): kaynakta seyahat tarihi, takvim ve envanter bulunmaması; fiyat üretiminin sınırlamaları.
- [Simülasyon kalite kontrolleri](../src/customer_simulation/quality.py): tarih farkı ve satın alma fiyatı kontrolleri.
