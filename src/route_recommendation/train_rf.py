"""Reproduce the selected 30-day Random Forest experiment and save its pipeline.

The output directory must not already exist. Source CSV files are read only.
"""
import argparse
from datetime import timedelta
import hashlib
import json
from pathlib import Path
import platform
import sys

import joblib
import numpy as np
import pandas as pd
import sklearn
from sklearn.compose import ColumnTransformer
from sklearn.ensemble import RandomForestClassifier
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import OneHotEncoder

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root))
from src.route_recommendation.rf_features import MODEL_FEATURES, build_features

TRAIN_DATES = ("2025-03-01", "2025-04-01", "2025-05-01", "2025-06-01", "2025-07-01", "2025-07-30")
VALIDATION_DATE = "2025-08-29"
TEST_DATE = "2025-10-19"
CATEGORICAL = ["last_route", "favorite_route", "last_origin"]
NUMERIC = ["purchase_count", "distinct_routes", "favorite_share", "days_since_last",
           "median_price", "business_share", "direct_share", "snapshot_month"]


def load_sources():
    base = root / "data/processed/customer_simulation"
    paths = [base / "full_customers.csv", base / "full_purchase_history.csv"]
    customers = pd.read_csv(paths[0], parse_dates=["profile_created_date"])
    purchases = pd.read_csv(paths[1], parse_dates=["purchase_date"])
    if not customers.customer_id.is_unique or not purchases.customer_id.isin(customers.customer_id).all():
        raise ValueError("Invalid source customer identifiers")
    if purchases[["customer_id", "purchase_date", "route_key"]].isna().any().any():
        raise ValueError("Missing purchase fields")
    return customers, purchases, paths


def examples_for(snapshot, customers, purchases):
    """Match notebook snapshot, future target, and history ordering."""
    snapshot = pd.Timestamp(snapshot)
    known = customers.loc[customers.profile_created_date < snapshot, ["customer_id"]]
    prior = purchases.loc[purchases.purchase_date < snapshot]
    last_dates = prior.groupby("customer_id")["purchase_date"].max().rename("last_purchase_date").reset_index()
    eligible = known.merge(last_dates, on="customer_id", how="inner", validate="one_to_one")
    end = snapshot + pd.Timedelta(days=30)
    window = purchases.loc[(purchases.purchase_date >= snapshot) & (purchases.purchase_date < end)
                           & purchases.customer_id.isin(eligible.customer_id)].copy()
    first_date = window.groupby("customer_id")["purchase_date"].transform("min")
    first = window.loc[window.purchase_date.eq(first_date)]
    targets = first.groupby("customer_id").agg(target_routes=("route_key", lambda x: sorted(set(x))))
    targets["target_route"] = targets.target_routes.map(lambda x: x[0] if len(x) == 1 else None)
    examples = eligible.merge(targets.reset_index(), on="customer_id", how="left", validate="one_to_one")
    examples = examples.loc[examples.target_route.notna()].copy()
    history = prior.copy()
    history["purchase_date"] = history.purchase_date.dt.strftime("%Y-%m-%d")
    groups = {cid: group.to_dict("records") for cid, group in history.groupby("customer_id", sort=False)}
    rows = []
    for row in examples.itertuples(index=False):
        features = build_features(groups[row.customer_id], snapshot.strftime("%Y-%m-%d"))
        if features is None:
            raise ValueError("A target customer has no prior history")
        rows.append({"customer_id": row.customer_id, "target_route": row.target_route, **features})
    return pd.DataFrame(rows)


def metrics(model, examples):
    probabilities = model.predict_proba(examples[list(MODEL_FEATURES)])
    classes = model.named_steps["forest"].classes_
    ranks = np.argsort(-probabilities, axis=1, kind="stable")[:, :3]
    targets = examples.target_route.to_numpy()
    return {"examples": len(examples), "top1": float((classes[ranks[:, 0]] == targets).mean()),
            "top3": float((classes[ranks] == targets[:, None]).any(axis=1).mean())}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output-dir", type=Path, required=True, help="New output directory; existing directories are never overwritten")
    args = parser.parse_args()
    output = args.output_dir.resolve()
    source_data = (root / "data").resolve()
    if output == source_data or source_data in output.parents:
        parser.error("Output must be outside the source data directory")
    if output.exists():
        parser.error("Output directory already exists; choose a new location")
    if any(pd.Timestamp(d) + timedelta(days=30) > pd.Timestamp(VALIDATION_DATE) for d in TRAIN_DATES):
        raise ValueError("Training targets overlap validation")
    customers, purchases, paths = load_sources()
    before_hashes = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in paths}
    training = pd.concat([examples_for(d, customers, purchases) for d in TRAIN_DATES], ignore_index=True)
    validation = examples_for(VALIDATION_DATE, customers, purchases)
    test = examples_for(TEST_DATE, customers, purchases)
    if len(training) != 29009 or len(validation) != 5478 or len(test) != 5807:
        raise ValueError("Unexpected example counts; check data and experiment version")
    pipeline = Pipeline([("preprocessor", ColumnTransformer([
        ("categorical", OneHotEncoder(handle_unknown="ignore"), CATEGORICAL),
        ("numeric", "passthrough", NUMERIC),
    ])), ("forest", RandomForestClassifier(n_estimators=100, random_state=42, n_jobs=-1,
                                          max_depth=None, min_samples_leaf=5, max_features="sqrt"))])
    pipeline.fit(training[list(MODEL_FEATURES)], training.target_route)
    validation_metrics = metrics(pipeline, validation)
    test_metrics = metrics(pipeline, test)
    after_hashes = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in paths}
    if before_hashes != after_hashes:
        raise ValueError("Source files changed during training")
    metadata = {"purpose": "30-day first route; conditional on a clear purchase target",
                "train_dates": TRAIN_DATES, "validation_date": VALIDATION_DATE, "test_date": TEST_DATE,
                "test_is_independent": False, "training_examples": len(training),
                "features": list(MODEL_FEATURES), "validation": validation_metrics, "later_period": test_metrics,
                "source_sha256": before_hashes, "python": platform.python_version(),
                "pandas": pd.__version__, "numpy": np.__version__, "scikit_learn": sklearn.__version__,
                "joblib": joblib.__version__}
    output.mkdir(parents=True, exist_ok=False)
    joblib.dump(pipeline, output / "route_rf.joblib")
    (output / "metadata.json").write_text(json.dumps(metadata, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps({"training_examples": len(training), "validation": validation_metrics,
                      "later_period": test_metrics, "output_dir": str(output)}, indent=2))


if __name__ == "__main__":
    main()
