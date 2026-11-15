# Veri analizi scriptleri

Bu klasördeki scriptler kaynak dosyaları değiştirmeden envanter ve CSV profili çıkarır.

```powershell
python src/analysis/inspect_project.py
python src/analysis/analyze_flight_data.py
python src/analysis/analyze_flight_data.py data/flightai_sample_v2.csv --output reports/flightai_profile.json
python src/analysis/prepare_flight_data.py
python src/analysis/simplify_flight_data.py
```

`analyze_flight_data.py` varsayılan olarak `notebooks/flightai_sample.csv` dosyasını inceler. İstenirse CSV yolu argüman olarak verilir.

`prepare_flight_data.py` varsayılan olarak `data/flightai_sample_v2.csv` dosyasını okur ve satır silmeden notebook için `data/processed/flightai_analysis.csv` ile kalite raporu `data/processed/flightai_analysis_profile.json` üretir. Kaynak CSV değişmez.

`simplify_flight_data.py`, hazırlanan tabloyu `flight_id`, `route`, `airline`, `price`, `duration_min`, `stops`, `cabin` sütunlarından oluşan `data/processed/flights_simple.csv` görünümüne dönüştürür. `stops`, havayolu segment sayısından hesaplanır; tekrar eden `flight_id` satırları gözlem olarak korunur.
