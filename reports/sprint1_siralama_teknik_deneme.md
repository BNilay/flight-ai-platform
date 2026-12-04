# Sprint 1: Python–C# sıralama denemesi

Python referansı `src/flight_ranking/ranker.py` ile C# teknik denemesi `backend/FlightAI.Business/FlightRanker.cs`, aynı uygun adaylar ve profil üzerinden karşılaştırıldı. Deneme API'ye bağlanmadı; rota/tarih uygunluğu ve geçmişin zaman sınırı çağıranın sorumluluğundadır.

Altı sabit senaryo geçti: boş aday listesi, geçmişli tek aday, geçmişli çok aday, geçmişsiz kullanıcı ve eşit fiyat, eşit puan/fiyat ile kimliğe göre sıralama, geçmişsiz tek aday. Teklif sıraları aynı; puanlar `1e-12` toleransla eşleşti. Bu sonuç yalnızca bu örnekler için eşdeğerliği gösterir; tüm girdiler veya hata davranışları için kanıt değildir.

Tekrar çalıştırma (depo kökünden):

```sh
dotnet build backend/FlightAI.RankingTrial/FlightAI.RankingTrial.csproj
python backend/FlightAI.RankingTrial/compare.py
```

Sprint 5 öncesinde giriş doğrulaması, karakter sıralaması, ek sınır durumları ve entegrasyon kararı ayrıca değerlendirilmelidir. Sıralama puanı satın alma olasılığı değildir.
