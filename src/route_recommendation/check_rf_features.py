"""Compare extracted RF features with the original notebook on real and edge cases."""
import ast
import json
from pathlib import Path
import sys

import pandas as pd

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root))
from src.route_recommendation.rf_features import MODEL_FEATURES, build_features

notebook = json.loads((root / "notebooks/09_random_forest_yeniden_degerlendirme.ipynb").read_text(encoding="utf-8"))
functions = []
for cell in notebook["cells"]:
    if cell["cell_type"] != "code":
        continue
    tree = ast.parse("".join(cell["source"]))
    functions.extend(node for node in tree.body if isinstance(node, ast.FunctionDef) and node.name == "build_history_features")
if len(functions) != 1:
    raise RuntimeError("Expected exactly one notebook feature function.")

purchases = pd.read_csv(root / "data/processed/customer_simulation/full_purchase_history.csv", parse_dates=["purchase_date"])
namespace = {"pd": pd, "purchases": purchases, "Counter": __import__("collections").Counter}
exec(compile(ast.fix_missing_locations(ast.Module(body=functions, type_ignores=[])), "notebook", "exec"), namespace)
reference = namespace["build_history_features"]
ids = ["CUS-014137", "CUS-005664", "CUS-013462"]
ids += list(purchases.customer_id.drop_duplicates().sort_values().iloc[::137][:100])
ids = list(dict.fromkeys(ids))
snapshots = [pd.Timestamp("2025-08-29"), pd.Timestamp("2025-10-19"), pd.Timestamp("2026-12-15")]
checked = 0
for snapshot in snapshots:
    prior_ids = set(purchases.loc[purchases.purchase_date < snapshot, "customer_id"])
    examples = pd.DataFrame({"customer_id": [cid for cid in ids if cid in prior_ids], "snapshot_date": snapshot})
    expected = reference(examples).set_index("customer_id")
    for cid in examples.customer_id:
        rows = purchases.loc[purchases.customer_id == cid].copy()
        rows["purchase_date"] = rows.purchase_date.dt.strftime("%Y-%m-%d")
        actual = build_features(rows.to_dict("records"), snapshot.strftime("%Y-%m-%d"))
        for key in MODEL_FEATURES:
            left, right = actual[key], expected.loc[cid, key]
            if isinstance(left, (int, float)):
                assert abs(left - right) < 1e-9, (cid, snapshot, key, left, right)
            else:
                assert left == right, (cid, snapshot, key, left, right)
        checked += 1
print(f"Notebook comparison: {checked} customer/date profiles matched.")

rows = [
    {"purchase_date": "2025-01-01", "route_key": "B → C", "origin_city": "B", "price_at_purchase": 100, "class": "Economy", "stops": "zero"},
    {"purchase_date": "2025-01-02", "route_key": "A → C", "origin_city": "A", "price_at_purchase": 300, "class": "Business", "stops": "one"},
    {"purchase_date": "2025-01-02", "route_key": "B → C", "origin_city": "B", "price_at_purchase": 200, "class": "Economy", "stops": "one"},
    {"purchase_date": "2025-01-03", "route_key": "future", "origin_city": "X", "price_at_purchase": 1, "class": "Economy", "stops": "zero"},
]
out = build_features(rows, "2025-01-03")
assert out["purchase_count"] == 3 and out["last_route"] == out["last_origin"] == "__AMBIGUOUS__"
assert out["favorite_route"] == "B → C" and out["median_price"] == 200
assert build_features(rows, "2025-01-01") is None
print("Ambiguous last day, same-day exclusion, median and empty history: OK.")
