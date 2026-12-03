# Rota önerisi: uygulamaya hazırlık

İlk uygulama adayı geçmiş baseline'ıdır. Değerlendirmede genel Top-3 başarısı RF'den yüksektir; fark sentetik ve daha önce görülmüş dönemle sınırlıdır. Bu modül basit Python fonksiyonları içerir; API, model servisi veya uçuş takvimi oluşturmaz.

`recommend(purchases, snapshot_date, popular_routes, limit=3)` yalnızca ilgili müşterinin satın alma kayıtlarını ve önceden oluşturulmuş popüler rota listesini alır. Satın alma kayıtları `purchase_date` (ISO `YYYY-MM-DD`) ve `route_key` içerir. Tahmin günü ve sonrası geçmişe katılmaz. Son gün tek rota içeriyorsa önce o, ardından sıklığa göre diğer geçmiş rotalar, ardından popüler rotalar önerilir. Son gün birden fazla farklı rota varsa gün içi sırası uydurulmaz. Eşit sıklık alfabetiktir. Geçmiş yoksa popüler rotalara dönülür. Az rota varsa üçten az sonuç dönebilir.

`rank_popular(purchases, cutoff)` bütün müşterilerin satın alma kayıtlarından cutoff tarihinden kesinlikle önceki rota sıklıklarını sayar. Gelecek veri içermeyen sabit, sürümlenmiş liste kullanılması gerekir. Deneyin tekrarı için cutoff `2025-08-29` olmalıdır. Bu liste gerçek sefer veya uygunluk iddiası değildir; rota seçildikten sonra backend tarih ve rota için adayları ayrıca filtrelemelidir.

RF karşılaştırma modelidir; seri hale getirilmiş RF ve model servisi bu adımda oluşturulmamıştır. Yeni simülasyon tohumlarıyla bağımsız değerlendirme henüz yapılmamıştır. Kullanıcı kimliği/sentetik müşteri eşleştirmesi, kimlik doğrulama ve API sözleşmesinin uygulanması backend aşamasındadır.
