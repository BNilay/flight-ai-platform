"""Build the Turkish FlightAI work guide PDF from the current project reports."""

from __future__ import annotations

import json
import sys
from pathlib import Path

import pandas as pd

sys.path.insert(0, r"C:\Users\ybelk\AppData\Local\Temp\flightai-reportlab")
from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import mm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Image, PageBreak, Paragraph, SimpleDocTemplate, Spacer, Table, TableStyle


ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "reports" / "FlightAI_Gunluk_Calisma_Rehberi.pdf"
FONT_DIR = Path(r"C:\Windows\Fonts")
pdfmetrics.registerFont(TTFont("ArialTR", str(FONT_DIR / "arial.ttf")))
pdfmetrics.registerFont(TTFont("ArialTR-Bold", str(FONT_DIR / "arialbd.ttf")))

NAVY = colors.HexColor("#15324B")
BLUE = colors.HexColor("#2673A6")
PALE = colors.HexColor("#EAF2F7")
INK = colors.HexColor("#20303C")
MUTED = colors.HexColor("#5C6B75")
GRID = colors.HexColor("#D6E0E6")

flight = json.loads((ROOT / "reports/flight_booking_quality_report.json").read_text(encoding="utf-8"))
customer = json.loads((ROOT / "data/processed/customer_simulation/full_quality_report.json").read_text(encoding="utf-8"))
comparison = pd.read_csv(ROOT / "reports/flight_booking_calibration_comparison.csv")
summary = customer["summary"]

styles = getSampleStyleSheet()
styles.add(ParagraphStyle(name="Cover", fontName="ArialTR-Bold", fontSize=25, leading=31, textColor=NAVY, spaceAfter=8))
styles.add(ParagraphStyle(name="Deck", fontName="ArialTR", fontSize=12, leading=18, textColor=MUTED, spaceAfter=10))
styles.add(ParagraphStyle(name="Heading1TR", fontName="ArialTR-Bold", fontSize=17, leading=22, textColor=NAVY, spaceBefore=5, spaceAfter=10, keepWithNext=True))
styles.add(ParagraphStyle(name="Heading2TR", fontName="ArialTR-Bold", fontSize=12, leading=16, textColor=BLUE, spaceBefore=8, spaceAfter=5, keepWithNext=True))
styles.add(ParagraphStyle(name="BodyTR", fontName="ArialTR", fontSize=9.2, leading=14, textColor=INK, spaceAfter=6))
styles.add(ParagraphStyle(name="SmallTR", fontName="ArialTR", fontSize=7.6, leading=10, textColor=MUTED, spaceAfter=3))
styles.add(ParagraphStyle(name="CellTR", fontName="ArialTR", fontSize=7.5, leading=10, textColor=INK))
styles.add(ParagraphStyle(name="HeaderTR", fontName="ArialTR-Bold", fontSize=7.5, leading=10, textColor=colors.white))
styles.add(ParagraphStyle(name="CalloutTR", fontName="ArialTR", fontSize=9.2, leading=14, textColor=NAVY, backColor=PALE, borderColor=BLUE, borderWidth=.5, borderPadding=8, spaceBefore=4, spaceAfter=8))
styles.add(ParagraphStyle(name="CodeTR", fontName="ArialTR", fontSize=8.5, leading=12, textColor=NAVY, backColor=PALE, borderPadding=6, leftIndent=8, spaceAfter=6))


def p(text: str, style: str = "BodyTR") -> Paragraph:
    return Paragraph(text, styles[style])


def tr_number(value: int) -> str:
    return f"{int(value):,}".replace(",", ".")


def table(rows: list[list[str]], widths: list[float]) -> Table:
    cells = []
    for i, row in enumerate(rows):
        cells.append([p(str(x), "HeaderTR" if i == 0 else "CellTR") for x in row])
    result = Table(cells, colWidths=widths, repeatRows=1, hAlign="LEFT")
    result.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"), ("GRID", (0, 0), (-1, -1), .35, GRID),
        ("BACKGROUND", (0, 0), (-1, 0), NAVY), ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, PALE]),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 5), ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
    ]))
    return result


def page(canvas, doc):
    canvas.saveState()
    width, height = A4
    if doc.page > 1:
        canvas.setStrokeColor(GRID)
        canvas.line(18 * mm, height - 14 * mm, width - 18 * mm, height - 14 * mm)
        canvas.setFont("ArialTR-Bold", 7.5)
        canvas.setFillColor(NAVY)
        canvas.drawString(18 * mm, height - 11 * mm, "FLIGHTAI  /  ÇALIŞMA REHBERİ")
    canvas.setStrokeColor(GRID)
    canvas.line(18 * mm, 13 * mm, width - 18 * mm, 13 * mm)
    canvas.setFont("ArialTR", 7.5)
    canvas.setFillColor(MUTED)
    canvas.drawString(18 * mm, 8.5 * mm, "Proje içi sentetik veri çalışması  |  1 Kasım 2026")
    canvas.drawRightString(width - 18 * mm, 8.5 * mm, f"Sayfa {doc.page}")
    canvas.restoreState()


story = [Spacer(1, 17 * mm), p("FlightAI<br/>Bugünkü Çalışmaların Rehberi", "Cover"),
         p("Uçuş veri setini genişletme ve sentetik müşteri/seyahat geçmişi üretme sürecini adım adım açıklar. Dosyaların ne işe yaradığını, sonuçların nasıl yorumlanacağını ve çalışmanın sınırlarını anlatır.", "Deck")]
cards = [[p("<font color='#5C6B75'>UÇUŞ TEKLİFİ</font><br/><font name='ArialTR-Bold' size='16' color='#15324B'>400.153</font>"),
          p("<font color='#5C6B75'>ŞEHİR</font><br/><font name='ArialTR-Bold' size='16' color='#15324B'>15</font>"),
          p("<font color='#5C6B75'>YÖNLÜ ROTA</font><br/><font name='ArialTR-Bold' size='16' color='#15324B'>130</font>"),
          p("<font color='#5C6B75'>SENTETİK MÜŞTERİ</font><br/><font name='ArialTR-Bold' size='16' color='#15324B'>15.000</font>")]]
card = Table(cards, colWidths=[42 * mm] * 4)
card.setStyle(TableStyle([("BACKGROUND", (0, 0), (-1, -1), PALE), ("BOX", (0, 0), (-1, -1), .5, GRID),
                          ("INNERGRID", (0, 0), (-1, -1), .5, colors.white), ("VALIGN", (0, 0), (-1, -1), "MIDDLE"),
                          ("LEFTPADDING", (0, 0), (-1, -1), 8), ("TOPPADDING", (0, 0), (-1, -1), 9),
                          ("BOTTOMPADDING", (0, 0), (-1, -1), 7)]))
story += [card, Spacer(1, 7 * mm), p("Önce büyük resmi anlayalım", "Heading1TR"),
          p("Bugün iki veri katmanı hazırlandı. İlkinde gerçek kaynak uçuş kayıtları korunarak yeni rotalara sentetik uçuş teklifleri eklendi. İkincisinde bu teklifleri kullanabilen sentetik müşteri profilleri, arama oturumları ve satın alma geçmişleri üretildi. Bunlar gerçek kişileri veya gerçekleşmiş uçuşları temsil etmez; model geliştirme ve veri akışını deneme amaçlı simülasyondur."),
          p("<b>Akış:</b> önce müşteri seyahat niyetini belirler; örneğin Delhi’den Mumbai’ye gitmek ister. Sistem bu yön ve gün farkına uyan teklifleri aday yapar. Müşterinin eğilimlerine göre biri olasılıksal olarak seçilir. Satın alma olursa teklifin o andaki fiyatı ve özellikleri geçmiş kaydına kopyalanır.", "CalloutTR"),
          p("Bu rehber, kodu açmadan çalışmanın amacını ve dosyaların rolünü anlamana yardımcı olacak şekilde yazıldı."), PageBreak()]

story += [p("1. Uçuş teklifleri nasıl genişletildi?", "Heading1TR"),
          p("Başlangıç noktası <b>data/Flight_Booking.csv</b> dosyasındaki 300.153 kayıttı. Bu kaynak değiştirilmeden genişletilmiş tabloda 300.153 orijinal ve 100.000 sentetik teklif birleştirildi: toplam 400.153 kayıt. Ağ 15 şehir ve 130 yönlü rotadan oluşuyor."),
          p("Rota ağı 15 mevcut şehir çifti ve 50 yeni şehir çiftinden kuruldu. Her çift iki yönde sayıldığı için 30 orijinal ve 100 yeni yönlü rota var. Sentetik teklifler yalnızca 100 yeni yönde üretildi. Goa için GOI kullanıldı. Mesafeler yaklaşık coğrafi mesafeler; rota manifestosundaki yeni doğrudan hizmetler doğrulanmış gerçek tarifeler değildir."),
          p("Fiyat ve uçuş alanları", "Heading2TR"),
          p("Kaynak 30 rotadaki mesafe, kabin, aktarma, havayolu ve <font name='ArialTR'>days_left</font> ilişkileri öğrenildi. Eski, aktarma sürelerinden türetilmiş hatalı referans mesafe yaklaşımı kaldırıldı. Fiyatlar log-fiyat regresyonu ve benzer kaynak gruplarındaki artıkların örneklenmesiyle oluşturuluyor; tek bir sabit katsayıya bağlı değil. Economy ve Business farklı fiyat davranışlarına sahip. Economy’de son 7 günlük artış kaynak veriye göre modelleniyor; Business daha ılımlı. Sentetik <font name='ArialTR'>duration</font> saat cinsindedir. <font name='ArialTR'>offer_id</font> teklife özgüdür; uçuş kodu <font name='ArialTR'>flight</font> tekrar edebilir."),
          table([["Kabin", "Orijinal fiyat medyanı", "Sentetik fiyat medyanı", "Sentetik rota mesafe medyanı"],
                 ["Economy", "5.772 INR", "4.901 INR", "887 km"], ["Business", "53.164 INR", "45.569 INR", "887 km"]], [33 * mm, 42 * mm, 42 * mm, 45 * mm]), Spacer(1, 3 * mm),
          p("Sentetik rotaların medyan mesafesi yaklaşık 887 km; kaynak rotaların medyanı kabaca 1.207 km. Fiyat farkı bu rota bileşimiyle de ilişkilidir. Yeni rotalarda gerçek fiyat gözlemi olmadığı için bu fiyatlar piyasa fiyatı değil, tahmindir.", "SmallTR")]
chart = ROOT / "reports/flight_booking_distribution_comparison.png"
if chart.exists():
    story += [Spacer(1, 3 * mm), Image(str(chart), width=164 * mm, height=112 * mm),
              p("Şekil: Kaynak ve sentetik tekliflerin sınıf, fiyat, süre ve diğer dağılımlarını karşılaştıran grafik. Yeni rotaların orijinal veride karşılığı olmadığından rota bileşimleri farklıdır.", "SmallTR")]
story += [p(f"Uçuş verisinin otomatik kalite raporunda <b>{sum(x['passed'] for x in flight['checks'].values())}/{len(flight['checks'])}</b> kontrol başarılı. Kaynak satır sayısı/özeti, rota ve şehir sayıları, kimlikler, fiyat/süre aralıkları ve aktarma bacak tutarlılığı denetlendi.") , PageBreak()]

story += [p("2. Sentetik müşteriler ve seyahat geçmişi", "Heading1TR"),
          p("15.000 sentetik profil üretildi. Segment oranları gerçek müşteri araştırması değil, başlangıç simülasyon varsayımıdır."),
          table([["Profil", "Müşteri", "Seyahat niyeti", "Satın alma", "Niyet/müşteri"],
                 ["İş", "3.750", "52.531", "46.107", "14,01"], ["Ekonomik", "4.500", "22.335", "17.910", "4,96"],
                 ["Tatil", "4.500", "14.905", "11.627", "3,31"], ["Premium", "2.250", "17.902", "16.041", "7,96"]], [32 * mm, 26 * mm, 33 * mm, 30 * mm, 34 * mm]),
          Spacer(1, 4 * mm), p("Yıllık seyahat sayıları çakışan dağılımlardan çekiliyor. Örneğin iş profili kesin olarak belirli bir aralıkla sınırlandırılmıyor; bazı müşteriler az, bazıları sık seyahat ediyor. Segment etiketi sadece simülasyon başlangıç davranışını belirliyor."),
          p("Rota ve teklif seçimi", "Heading2TR"),
          p("Her müşterinin ana şehri ve bir ila üç tercih rotası var. Önce seyahat niyeti (yön ve tarih) belirleniyor, sonra o rotada ve <font name='ArialTR'>days_left</font> değerinde bulunan teklifler aday havuzuna alınıyor. Fiyat, süre, kabin, havayolu, aktarma ve kalkış saati tercihlerinden olasılıksal skor üretiliyor. Böylece müşteri her zaman en ucuz teklifi seçmiyor ve davranışlar tamamen rastgele de kalmıyor."),
          p("Satın alınan farklı rota sayısı müşteri başına ortalama 2,86, medyan 3. 288 müşterinin henüz satın alması yok; bazı müşteriler tek rotalı geçmişe sahip, çoğunlukta birden fazla rota bulunuyor."),
          p("Tarihler ve kronolojik bölme", "Heading2TR"),
          p("Gerçek uçuş tarihi olmadığından <font name='ArialTR'>search_date</font>, <font name='ArialTR'>flight_date</font> ve <font name='ArialTR'>purchase_date</font> 2025 simülasyon takviminde üretildi. Kalkış günü, arama tarihine <font name='ArialTR'>days_left</font> eklenerek bulunur; satın alma aramadan sonra veya aynı gün, uçuş öncesindedir. Gerçek tarih gibi yorumlanmamalıdır."),
          p("Aramalar tarihe göre yaklaşık %70 eğitim, %15 doğrulama ve %15 test olarak işaretlendi. <font name='ArialTR'>prior_*</font> özellikleri sadece aramadan daha önce yapılan satın almalardan hesaplanır; gelecekteki işlemler geçmiş özelliğe sızmaz."), PageBreak()]

story += [p("3. Ayrı tablolar neden var?", "Heading1TR"),
          p("Her tablo tek bir görevi taşır. Müşteri, arama, teklif, rezervasyon ve satın alma kimlikleri farklıdır; böylece bir müşterinin çok sayıda araması ve satın alması birbirine karışmaz."),
          table([["Tablo", "İçeriği"], ["customers", "Müşteri kimliği, ana şehir ve sentetik profil işareti."],
                 ["search_sessions", "Seyahat niyeti, arama/kalkış tarihleri, rota ve geçmişten hesaplanan özellikler."],
                 ["offer_impressions", "Bir aramada gösterilen aday teklifler ve seçilen teklif."],
                 ["reservations", "Seçilen teklifin rezervasyon ilişkisi ve durumu."],
                 ["purchase_history", "Satın alma anındaki fiyat ve uçuş özelliklerinin snapshot kopyası."],
                 ["simulation_parameters", "Segment, niyet sayısı, tercih rotaları ve gizli seçim parametreleri; model girdisi değildir."]], [43 * mm, 119 * mm]),
          Spacer(1, 4 * mm), p("Satın alma tablosunda fiyat <font name='ArialTR'>price_at_purchase</font> olarak kopyalanır; böylece teklif tablosundaki fiyat sonradan değişse bile eski satın alma tutarı korunur. Orijinal/sentetik rota ve teklif kaynak ayrımı satın almaya kadar taşınır."),
          p("Simülatörün gizli tercih değerleri ML modeline verilmemeli. Aksi halde model, simülatörün kullandığı cevabı önceden görür ve başarısı yapay biçimde yükselir. Bu alanlar yalnızca üretim/denetim için ayrı dosyadadır."), PageBreak()]

story += [p("4. Oluşturulan dosyalar", "Heading1TR"),
          table([["Konum", "Ne işe yarar?"],
                 ["src/analysis/extend_flight_booking.py", "Rota ağı, sentetik uçuş üretimi ve fiyat kalibrasyonu."],
                 ["notebooks/01_data_preparation.ipynb", "Uçuş verisi hazırlama ve genişletme akışının açıklamalı notebook'u."],
                 ["data/processed/flight_booking_extended.csv", "400.153 satırlık ana uçuş teklif tablosu."],
                 ["reports/flight_booking_route_manifest.csv", "130 yönlü rotanın şehir/havalimanı, mesafe ve doğrulama tanımları."],
                 ["reports/flight_booking_route_assumptions.md", "Rota ve uçuş üretim varsayımları/sınırlamaları."],
                 ["reports/flight_booking_quality_report.json", "Uçuş verisi için 38 kalite kontrolünün sonucu."],
                 ["reports/flight_booking_calibration_comparison.csv", "Orijinal/sentetik fiyat, süre ve grup karşılaştırması."],
                 ["reports/flight_booking_distribution_comparison.png", "Uçuş tekliflerinin dağılım grafikleri."],
                 ["reports/flight_booking_distribution_summary.csv", "Kaynak ve sentetik dağılım özeti."],
                 ["src/customer_simulation/generate.py", "Müşteri profili, niyet, teklif seçimi ve satın alma tablosu üretimi."],
                 ["src/customer_simulation/quality.py", "Müşteri simülasyonunun otomatik kalite kontrolleri."],
                 ["src/customer_simulation/README.md", "Simülatör varsayımları ve çalıştırma notları."],
                 ["notebooks/02_customer_simulation.ipynb", "Pilot gözden geçirme ve tam üretim notebook'u."],
                 ["data/processed/customer_simulation/full_*", "Tam üretimin tabloları, parametreleri ve raporları."],
                 ["data/processed/customer_simulation/pilot_*", "100 müşterilik pilot tabloları ve raporları."],
                 ["reports/build_flightai_guide.py", "Bu PDF rehberini raporlardan yeniden oluşturan yardımcı script."]], [73 * mm, 89 * mm]),
          Spacer(1, 4 * mm), p(f"Tam müşteri üretiminde {tr_number(summary['search_count'])} arama, {tr_number(summary['offer_impression_count'])} teklif gösterimi ve {tr_number(summary['purchase_count'])} satın alma oluşturuldu. Müşteri kalite raporunda <b>{customer['passed_count']}/{customer['check_count']}</b> kontrol başarılı."), PageBreak()]

story += [p("5. Çalışmayı kendi sözlerinle özetle", "Heading1TR"),
          p("“300.153 kaynak uçuş kaydını koruyarak 15 şehir ve 130 yönlü rotadan oluşan bir ağ hazırladım. Kaynakta bulunan 30 yönde sentetik teklif üretmedim; yeni 100 yönde 100.000 teklif oluşturdum. Fiyatları sabit formülle değil, kaynak rotalardaki mesafe, kabin, aktarma, havayolu ve kalkışa kalan gün ilişkilerini öğrenerek kalibre ettim. Sonra 15.000 sentetik müşteri profili oluşturdum. Her seyahatte önce niyet, sonra olasılıksal teklif seçimi var. Arama, gösterim, rezervasyon ve satın alma tablolarını ayırdım; satın alma anındaki fiyatı snapshot olarak tuttum. Tarihler ve davranışlar simülasyon. Pilot ve tam üretim kalite kontrollerinden geçti; henüz ML modeli eğitmedim.”", "CalloutTR"),
          p("Sınırlar ve doğru yorum", "Heading2TR"),
          p("Yeni rotalarda gerçek fiyat, takvim, koltuk envanteri veya gerçek müşteri davranışı gözlemi yoktur. Rota yoğunluğu, segment oranları, satın alma olasılığı ve tercihler simülasyon varsayımlarıdır. Bu nedenle sonuçlar simülatör içi deneyler için kullanılmalı; gerçek pazar tahmini gibi sunulmamalıdır. K-Means, Apriori ve Content-Based Filtering henüz eğitilmedi."),
          p("Tekrar üretmek", "Heading2TR"),
          p("Proje kök klasöründe önce pilot komutu çalıştırılır ve kalite raporu gözden geçirilir. Başarılıysa 15.000 müşteri üretimi başlatılır. Sabit seed aynı koşullarda tekrarlanabilir sonuç verir. Tam üretim, çok sayıda arama ve teklif gösterimi oluşturduğu için pilot çalışmasından uzun sürer."),
          p("python -m src.customer_simulation.generate --customers 100 --seed 42 --label pilot", "CodeTR"),
          p("python -m src.customer_simulation.generate --customers 15000 --seed 42 --label full", "CodeTR"),
          p("En önemli iki hatırlatma: sentetik kayıtları gerçek veri gibi sunma; simülatörün gizli tercih parametrelerini ML girdisi yapma.", "BodyTR")]

doc = SimpleDocTemplate(str(OUTPUT), pagesize=A4, rightMargin=18 * mm, leftMargin=18 * mm,
                        topMargin=20 * mm, bottomMargin=19 * mm,
                        title="FlightAI - Günlük Çalışma Rehberi", author="FlightAI Project",
                        subject="Uçuş verisi genişletme ve sentetik müşteri simülasyonu")
doc.build(story, onFirstPage=page, onLaterPages=page)
print(OUTPUT)
