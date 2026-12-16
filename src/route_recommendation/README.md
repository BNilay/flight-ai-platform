# Rota önerisi: uygulamaya hazırlık

Geçmiş baseline'ı deneylerde karşılaştırma yöntemi olarak kullanılmıştır; değerlendirmede genel Top-3 başarısı RF'den yüksektir ve sonuçlar sentetik verilerle sınırlıdır. Kullanıcı kararıyla ilk uygulamada arama öncesi rota önerisi için Random Forest servisi kullanılır.

`recommend(purchases, snapshot_date, popular_routes, limit=3)` yalnızca ilgili müşterinin satın alma kayıtlarını ve önceden oluşturulmuş popüler rota listesini alır. Satın alma kayıtları `purchase_date` (ISO `YYYY-MM-DD`) ve `route_key` içerir. Tahmin günü ve sonrası geçmişe katılmaz. Son gün tek rota içeriyorsa önce o, ardından sıklığa göre diğer geçmiş rotalar, ardından popüler rotalar önerilir. Son gün birden fazla farklı rota varsa gün içi sırası uydurulmaz. Eşit sıklık alfabetiktir. Geçmiş yoksa popüler rotalara dönülür. Az rota varsa üçten az sonuç dönebilir.

`rank_popular(purchases, cutoff)` bütün müşterilerin satın alma kayıtlarından cutoff tarihinden kesinlikle önceki rota sıklıklarını sayar. Gelecek veri içermeyen sabit, sürümlenmiş liste kullanılması gerekir. Deneyin tekrarı için cutoff `2025-08-29` olmalıdır. Bu liste gerçek sefer veya uygunluk iddiası değildir; rota seçildikten sonra backend tarih ve rota için adayları ayrıca filtrelemelidir.

Yeni simülasyon tohumlarıyla bağımsız değerlendirme henüz yapılmamıştır. Geliştirme ortamındaki API entegrasyonu aşağıda açıklanmıştır.

## Random Forest özellik hazırlığı

`rf_features.build_features(purchases, snapshot_date)` tek kullanıcının kayıtlarından notebook'taki 11 özelliği çıkarır; kayıtların doğru kullanıcıya ait olduğunu çağıran kod doğrulamalıdır. `purchase_date`, `route_key`, `origin_city`, `price_at_purchase`, `class`, `stops` alanlarını ve ISO tarihini kullanır. Tahmin günü ve sonrasını dışlar; geçmiş yoksa `None` döndürür. Son günde birden fazla rota veya çıkış şehri varsa ilgili özellik `__AMBIGUOUS__` olur. Bu fonksiyon model eğitmez veya rota önerisi üretmez.

Depo kökünden `python src/route_recommendation/check_rf_features.py` komutu, örnekleri notebook'taki orijinal fonksiyonla karşılaştırır ve sınır durumlarını denetler. Bu kontrol yerel `full_purchase_history.csv` ve pandas gerektirir. Kaynak dosyalar değiştirilmez. Güncel tarihlerdeki tahmin başarısı ayrıca değerlendirilmelidir.

## Deney modelini yeniden eğitme

`python src/route_recommendation/train_rf.py --output-dir .tmp/rf-new-run` seçilen 2025 deneyini yeniden kurar; ön işleme ve Random Forest'ı birlikte `route_rf.joblib` dosyasına, tarihleri, örnek sayılarını, metrikleri, paket sürümlerini ve kaynak SHA-256 özetlerini `metadata.json` dosyasına kaydeder. Çıktı klasörü önceden bulunmamalı ve `data` dışında olmalıdır; kaynakların üzerine yazılmaz. Python ortamında pandas, numpy, scikit-learn ve joblib gerekir; sürümler metadata dosyasına kaydedilir. Joblib dosyaları yalnızca güvenilir kaynaktan yüklenmelidir.

15 Aralık 2026 yerel doğrulamasında 29.009 eğitim örneği, 5.478 doğrulama ve 5.807 sonraki dönem örneği üretildi. Doğrulama Top-1 %38,83 ve Top-3 %62,23; sonraki dönem Top-1 %40,42 ve Top-3 %64,20 ile rapordaki yuvarlanmış değerlere eşleşti. Kaydedilen model yeniden yüklenerek doğrulama metrikleri kontrol edildi. Sonraki dönem önceki deneylerde görüldüğü için bağımsız nihai test değildir; güncel tarihlerde kullanılabilirliği ayrıca değerlendirilmelidir.

## Yerel Random Forest servisi

Bu entegrasyon yalnızca geliştirme ortamı içindir. Python servisi yalnızca `127.0.0.1:8765` adresinde dinler ve API ile 32 karakterden uzun ortak bir gizli anahtar kullanır. API yalnızca oturumdaki kullanıcının önceki günlere ait bağlı sentetik satın almalarını ve onaylanmış rezervasyonlarını modele gönderir. Kimlik, e-posta ve parola gönderilmez. Güncel tarihli kullanım eğitim döneminden farklıdır; modelin gerçek kullanıcılar için başarısı doğrulanmış değildir. Önerilen rota gerçek sefer veya müsaitlik garantisi değildir.

Ön koşul: Kaynak veriler hazırlanmış, yerel veritabanı aktarılmış ve güvenilir bir eğitim çıktısı oluşturulmuş olmalıdır. Bir Python ortamında paketler `python -m pip install -r src/route_recommendation/requirements-rf.txt` ile kurulabilir. Model yoksa yukarıdaki eğitim komutuyla yeni bir çıktı klasörü oluşturun. Model dosyasını veya gizli anahtarı Git'e eklemeyin.

Depo kökünde PowerShell kullanan iki terminalle çalıştırma:

1. Birinci terminalde her iki bileşenin paylaşacağı rastgele anahtarı oluşturup API'nin .NET user secrets ayarına kaydedin:

   ```powershell
   $bytes = New-Object byte[] 32
   $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
   $rng.GetBytes($bytes)
   $rng.Dispose()
   $routeToken = [Convert]::ToBase64String($bytes)
   dotnet user-secrets set "RouteModel:Token" $routeToken --project backend/FlightAI.API
   $env:FLIGHTAI_ROUTE_MODEL_TOKEN = $routeToken
   ```

2. Aynı terminalde Python servisini başlatın. Aşağıdaki klasörü kendi eğitim çıktınızla değiştirin:

   ```powershell
   python src/route_recommendation/rf_service.py --model-dir .tmp/rf-experiment-20261215
   ```

3. İkinci terminalde `dotnet run --project backend/FlightAI.API` komutunu çalıştırın. Swagger'da kullanıcı olarak giriş yaptıktan sonra `GET /api/recommendations/routes` çağrısını deneyin. Servisi kapatmak için birinci terminalde `Ctrl+C` kullanın. Yeniden başlatırken yeni bir anahtar üretirseniz API'yi de yeniden başlatın.

Geçmişsiz kullanıcı için Python servisi gerekmez; 29 Ağustos 2025'ten önceki sentetik satın almalarda popüler rotalar kullanılır. Geçmişli kullanıcıda model servisi kapalıysa API 503 döndürür. Kişiselleştirilmiş sonuçlar önbelleğe alınmaz. Model dosyası ve çalışma ortamı proje kodundan ayrıdır; farklı bir bilgisayarda modeli güvenilir kaynaktan hazırlamak gerekir.
