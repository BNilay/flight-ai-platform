# Uçuş sıralama bileşeni

`rank_flights(candidates, profile)`, önceden aynı arama için uygunluğu doğrulanmış adayları sıralar. Kalkış/varış, tarih, envanter ve geçmişin zaman sınırını çağıran katman kontrol eder; bu fonksiyon sefer oluşturmaz. Adaylar `offer_id`, `price`, `duration`, `class` ve `airline` içerir. Profil `history_count` ve geçmiş varsa `mean_price`, `economy_share`, `carrier_shares` içerir. Oranlar arama gününden önceki satın almalardan türetilmelidir.

İlk aday puanlama, doğrulamada aktarma bileşeni çıkarılmış mevcut ağırlıkları kullanır. Geçmişsiz kullanıcı için fiyat sırası, eşitlikte teklif kimliği kullanılır. Boş liste boş, tek aday tek sonuç döner. Sonuçtaki `ranking_score` olasılık değildir. Bu yöntem henüz bağımsız son test veya gerçek müşteri değerlendirmesinden geçmemiştir.

Fonksiyon Python bileşenidir; ASP.NET Core bağlantısı veya API henüz uygulanmamıştır.
