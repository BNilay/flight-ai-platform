# İçerik tabanlı uçuş sıralaması: revizyon

## Senaryo ve veri

Kullanıcının arama gününden önceki satın almalarından çıkarılan profil, o aramada gösterilmiş uygun adayların sıralanmasında kullanılır. Aynı gün satın almaları gün içi sırası bilinmediğinden geçmişe alınmaz. Satın alma etiketi ve seçilmiş teklif işareti puanlama girdilerinden ayrıdır. Güncel simülasyonda 628.020 gösterim ve 91.685 satın alma eşleşmesi doğrulanmıştır.

Ana değerlendirme, satın alma ile sonuçlanan ve en az dört aday içeren aramalarla sınırlıdır: 13.416 doğrulama, 13.200 sonraki dönem örneği. Satın alma olmayan aramalar ve daha az adaylı aramalar ayrı tutulur. Bu seçim nedeniyle sonuçlar tüm aramalara genellenmez.

## Yöntem ve doğrulama

Eski ağırlıklar korunarak profil bileşenleri doğrulamada tek tek çıkarıldı. Aktarma bileşeni çıkarıldığında doğrulama Top-1 %40,03, Top-3 %86,20 ve MRR 0,6290 bulundu. Bu sürüm sonraki dönem için sabitlendi. Kalan ağırlıklar: fiyat sırası 0,25; süre sırası 0,15; geçmiş ortalama fiyatına yakınlık 0,15; kabin uyumu 0,20; havayolu geçmiş payı 0,10. Ağırlıklar yeniden normalize edilmez. Geçmişsiz kullanıcıya en ucuz aday önce gösterilir.

Kişisel geçmiş kullanmayan fiyat–süre baseline'ı için 0,25, 0,50 ve 0,75 fiyat ağırlıkları doğrulamada incelendi; 0,50 örnek bir dengeli karşılaştırma olarak raporlanır. Rastgele skorlar, her oturumdaki aday sayısına göre teorik beklentidir.

## Sonraki dönem sonuçları

Bu dönem önceki deneylerde görülmüştür; bağımsız nihai test değildir. 13.200 satın almalı ve en az dört adaylı oturumun sonuçları:

| Yöntem | Top-1 | Top-3 | MRR |
|---|---:|---:|---:|
| Seçili kişisel, aktarma bileşeni yok | %39,95 | %86,42 | 0,6285 |
| Önceki tüm bileşenli yöntem | %37,36 | %86,01 | 0,6127 |
| En ucuz | %35,45 | %83,88 | 0,5959 |
| En kısa | %30,44 | %71,21 | 0,5411 |
| Fiyat %50 + süre %50 | %39,33 | %79,59 | 0,6134 |
| Rastgele sıralama beklentisi | %17,02 | %51,07 | — |

Fiyat–süre baseline'ının ağırlığı doğrulamada Top-1 veya MRR kazananı seçilerek tanımlanmış bir nihai model değildir; farklı metriklerde uygun baseline seçimi karşılaştırma tasarımının parçasıdır.

## Uygulama ve sınırlamalar

`src/flight_ranking/ranker.py`, uygunluğu önceden belirlenmiş tek aramanın adaylarıyla tahmin anında bilinen profili alır. Boş ve tek aday durumları desteklenir. 13.416 doğrulama aramasında notebook ile aday sıralaması eşleşmiştir. API, profil üretiminin servis entegrasyonu ve aday uygunluk kontrolü henüz yoktur.

Yöntem ağırlıklı kural tabanlıdır; skor satın alma olasılığı değildir. Veri sentetiktir, seçilmiş aday listesi küçüktür ve sonuçlar gerçek davranışa genellenemez. Daha önce görülen sonraki dönemden bağımsız bir nihai değerlendirme elde edilmemiştir; sabit yöntem farklı simülasyon tohumlarında incelenebilir. Güven aralıkları, alt grup karşılaştırmalarının belirsizliği ve satın alma olmayan oturumlarda ayrı seçim analizi yapılmamıştır.

Kod: `notebooks/11_icerik_siralama_revizyon.ipynb`.
