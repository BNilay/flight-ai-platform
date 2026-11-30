# İçerik tabanlı uçuş sıralaması: ilk deney

## Amaç ve veri

Bir aramada gösterilen uygun teklifler arasından satın alınan teklifin kişiselleştirilmiş sıralamada ne kadar üstte olduğunu ölçmek. Güncel sentetik arama, gösterim, satın alma ve genişletilmiş teklif verileri kullanılmıştır. Ana değerlendirme satın alma yapılan ve en az dört aday içeren aramalardan oluşur: 62.774 eğitim, 13.416 doğrulama ve 13.200 test araması. Daha az adaylı 2.295 satın almalı arama ana değerlendirmeden çıkarılmıştır.

## Yöntem

Kullanıcı profili yalnızca arama gününden önceki satın almaları içerir: ortalama fiyat, ekonomi ve direkt uçuş oranları ile aday havayolunun geçmiş satın almalardaki payı. Aynı gün kayıtları gün içi sırası bilinmediğinden dışlanır. Gizli simülasyon tercihleri kullanılmaz.

Adayların fiyat ve süre sırası, geçmiş ortalama fiyata yakınlığı, kabin ve direkt uçuş tercihine uyumu ile havayolu payı ağırlıklandırılır. Ağırlıklar öğrenilmiş model parametreleri değil, önceden belirlenen üç alternatif arasından doğrulama Top-3 başarısına göre seçilen kurallardır. Eşitlikte MRR kullanılır. Geçmişi olmayanlar için en ucuz önce sıralaması uygulanır.

Doğrulamada seçilen dengeli ağırlıklar: fiyat sırası 0,25; süre sırası 0,15; geçmiş fiyatına yakınlık 0,15; kabin uyumu 0,20; aktarma uyumu 0,15; havayolu payı 0,10. Aktarma özelliği direkt ve aktarmalı ayrımı yapar. Aday içi sıralamalarda eşit değerler ortalama sıra alır; nihai puan eşitliğinde fiyat ve ardından teklif kimliği kullanılır.

## Sonuçlar

Doğrulamada dengeli yöntemin Top-1'i %37,65, Top-3'ü %85,99 ve MRR değeri 0,6144'tür. En ucuz baseline sırasıyla %35,26, %83,92 ve 0,5944'tür. Seçim sonrasında testte:

| Yöntem | Test araması | Top-1 | Top-3 | MRR |
|---|---:|---:|---:|---:|
| Kişiselleştirilmiş | 13.200 | %37,36 | %86,01 | 0,6127 |
| En ucuz önce | 13.200 | %35,45 | %83,88 | 0,5959 |
| En kısa önce | 13.200 | %30,44 | %71,21 | 0,5411 |

Geçmişi olan 12.986 test aramasında kişiselleştirilmiş Top-3 %85,86; en ucuz Top-3 %83,70'tir. Geçmişi olmayan 214 aramada kişiselleştirilmiş yöntem en ucuz sıralamasına döner; sonuçları aynıdır.

## Sınırlamalar

Sonuçlar simülatörün sentetik seçim ve satın alma kurallarına özgüdür; gerçek kullanıcı performansı olarak yorumlanamaz. Yalnızca satın almayla sonuçlanan ve en az dört adaylı aramalar değerlendirilmiştir; satın alma gerçekleşmeyen oturumlara veya daha az adaylı aramalara genellenemez. Çoğu aramada altı aday bulunduğu için Top-3 karşılaştırması buna göre yorumlanmalıdır. Farkların belirsizliği, müşteri bazında bağımlılık ve farklı zaman aralıklarındaki kararlılık henüz ölçülmemiştir. Test sonuçlarına bakarak tekrar ayar yapılacaksa bağımsız bir son değerlendirme gerekir.

Tekrarlanabilir kod: `notebooks/04_icerik_adim1_veri_hazirligi.ipynb`.
