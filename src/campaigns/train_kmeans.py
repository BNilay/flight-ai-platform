"""Reproduce the report's exploratory K-Means and export portable parameters."""
import json
from pathlib import Path

import numpy as np
import pandas as pd
from sklearn.cluster import KMeans
from sklearn.preprocessing import StandardScaler

root = Path(__file__).resolve().parents[2]
p = pd.read_csv(root / 'data/processed/customer_simulation/full_purchase_history.csv', parse_dates=['purchase_date'])
p = p.loc[p.purchase_date <= '2025-08-28'].copy()
p['business'] = p['class'].eq('Business').astype(int)
p['direct'] = p['stops'].eq('zero').astype(int)
features = p.groupby('customer_id').agg(purchase_count=('purchase_id', 'size'), distinct_routes=('route_key', 'nunique'), median_price=('price_at_purchase', 'median'), mean_duration=('duration', 'mean'), business_share=('business', 'mean'), direct_share=('direct', 'mean'))
x = features.copy()
x['median_price'] = np.log1p(x['median_price'])
scaler = StandardScaler().fit(x)
model = KMeans(n_clusters=4, random_state=42, n_init=10).fit(scaler.transform(x))
counts = np.bincount(model.labels_, minlength=4).tolist()
if counts != [5175, 3409, 1758, 3765]:
    raise SystemExit(f'Küme etiketleri raporla eşleşmiyor: {counts}')
output = {'cutoff': '2025-08-28', 'features': list(x.columns), 'mean': scaler.mean_.tolist(), 'scale': scaler.scale_.tolist(), 'centers': model.cluster_centers_.tolist(), 'counts': counts}
path = root / 'backend/FlightAI.API/kmeans-model.json'
path.write_text(json.dumps(output, indent=2) + '\n', encoding='utf-8')
print('Model parametreleri üretildi:', path)
