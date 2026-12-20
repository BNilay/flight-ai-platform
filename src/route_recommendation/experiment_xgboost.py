"""XGBoost ayarlarını RF veri ayrımı ve doğrulama kümesinde karşılaştırır."""
import argparse
import hashlib
import json
import sys
from pathlib import Path

import pandas as pd
import numpy as np
from sklearn.compose import ColumnTransformer
from sklearn.preprocessing import LabelEncoder, OneHotEncoder
from xgboost import XGBClassifier

EXPERIMENTS = [
    {"name": "sade","n_estimators":100, "max_depth":3},
    {"name":"orta","n_estimators":100, "max_depth":5},
    {"name":"daha_fazla_agac","n_estimators":200,"max_depth":5},
]

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))

from src.route_recommendation.rf_features import MODEL_FEATURES
from src.route_recommendation.train_rf import (
    CATEGORICAL,
    NUMERIC,    
    TEST_DATE,
    TRAIN_DATES,
    VALIDATION_DATE,
    examples_for,
    load_sources,
)


def source_hashes(paths):
    return {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in paths}


def calculate_metrics(model, features, targets):
    probabilities = model.predict_proba(features)
    ranks = np.argsort(-probabilities, axis=1, kind="stable")[:, :3]

    top1 = (ranks[:, 0] == targets).mean()
    top3 = (ranks == targets[:, None]).any(axis=1).mean()

    return {"top1": float(top1), "top3": float(top3)}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--selected-only",
        action="store_true",
        help="Yalnızca seçilen sade ayarı eğit ve sonraki dönemi değerlendir.",
    )
    args = parser.parse_args()

    customers, purchases, paths = load_sources()
    before = source_hashes(paths)
    training = pd.concat([examples_for(date, customers, purchases) for date in TRAIN_DATES], ignore_index=True)
    validation = examples_for(VALIDATION_DATE, customers, purchases)
    later = examples_for(TEST_DATE, customers, purchases)

    counts = {"training": len(training), "validation": len(validation), "later": len(later)}
    expected = {"training": 29009, "validation": 5478, "later": 5807}
    if counts != expected:
        raise ValueError(f"Örnek sayıları RF deneyinden farklı: {counts}")
    if source_hashes(paths) != before:
        raise ValueError("Kaynak dosyalar kontrol sırasında değişti.")

    trained_routes = set(training.target_route)
    preprocessor = ColumnTransformer([
        ("categorical",OneHotEncoder(
            handle_unknown="ignore",
            sparse_output=False,
            dtype=np.float32,            
        ),CATEGORICAL),
        ("numeric","passthrough",NUMERIC),
    ])
    x_train = preprocessor.fit_transform(
        training[list(MODEL_FEATURES)]
    ).astype(np.float32)

    x_validation = preprocessor.transform(
        validation[list(MODEL_FEATURES)]
    ).astype(np.float32)

    x_later = preprocessor.transform(
        later[list(MODEL_FEATURES)]
    ).astype(np.float32)

    labels = LabelEncoder()
    y_train = labels.fit_transform(training["target_route"])

    if not set(validation["target_route"]).issubset(trained_routes):
        raise ValueError("Doğrulamada eğitimde görülmeyen rota var.")

    if not set(later["target_route"]).issubset(trained_routes):
        raise ValueError("Sonraki dönemde eğitimde görülmeyen rota var.")

    y_validation = labels.transform(validation["target_route"])
    y_later = labels.transform(later["target_route"])

    results = []
    best_model = None
    best_score = (-1, -1)

    experiments = (
        [experiment for experiment in EXPERIMENTS if experiment["name"] == "sade"]
        if args.selected_only
        else EXPERIMENTS
    )

    for experiment in experiments:
        print(f"Eğitim başlıyor: {experiment['name']}", flush=True)

        model = XGBClassifier(
            n_estimators=experiment["n_estimators"],
            max_depth=experiment["max_depth"],
            learning_rate=0.1,
            objective="multi:softprob",
            eval_metric="mlogloss",
            tree_method="hist",
            n_jobs=2,
            random_state=42,
        )

        model.fit(x_train, y_train)
        scores = calculate_metrics(model, x_validation, y_validation)
        results.append({"name": experiment["name"], **scores})

        score = (scores["top3"], scores["top1"])
        if score > best_score:
            best_score = score
            best_model = model

        print(f"Doğrulama sonucu: {results[-1]}", flush=True)

    if args.selected_only:
        later_scores = calculate_metrics(best_model, x_later, y_later)
        print("Sonraki dönem sonucu:", later_scores)

    if source_hashes(paths) != before:
        raise ValueError("Kaynak dosyalar kontrol sırasında değişti.")

    summary = {
        "examples": counts,
        "features": list(MODEL_FEATURES),
        "training_route_count": len(trained_routes),
        "validation_unseen_targets": int((~validation.target_route.isin(trained_routes)).sum()),
        "later_unseen_targets": int((~later.target_route.isin(trained_routes)).sum()),
        "source_files_unchanged": True,
        "model_trained": best_model is not None,
        "validation_results": results,
    }
    print(json.dumps(summary, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
