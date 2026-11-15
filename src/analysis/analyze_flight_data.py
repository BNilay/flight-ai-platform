"""Profile a flight CSV: schema, missingness, duplicates, routes, and dates.

Usage: python src/analysis/analyze_flight_data.py [path/to/file.csv]
Defaults to the currently available notebooks/flightai_sample.csv.
"""
import argparse
import json
from pathlib import Path

import pandas as pd


ROOT = Path(__file__).resolve().parents[2]
DEFAULT_CSV = ROOT / "notebooks" / "flightai_sample.csv"


def analyze(path: Path) -> dict:
    df = pd.read_csv(path, low_memory=False)
    missing = df.isna().sum()
    result = {
        "file": str(path),
        "rows": int(len(df)),
        "columns_count": int(len(df.columns)),
        "columns": [
            {"name": c, "dtype": str(df[c].dtype), "missing": int(missing[c]),
             "missing_pct": round(float(missing[c] / len(df) * 100), 4),
             "distinct_non_null": int(df[c].nunique(dropna=True))}
            for c in df.columns
        ],
        "exact_duplicate_rows": int(df.duplicated().sum()),
        "duplicate_legId_rows": int(df["legId"].duplicated().sum()) if "legId" in df else None,
    }
    for column in ("searchDate", "flightDate"):
        if column in df:
            dates = pd.to_datetime(df[column], errors="coerce")
            result[column] = {
                "invalid_or_missing": int(dates.isna().sum()),
                "min": dates.min().date().isoformat() if dates.notna().any() else None,
                "max": dates.max().date().isoformat() if dates.notna().any() else None,
                "distinct_dates": int(dates.nunique()),
            }
    for column in ("route", "startingAirport", "destinationAirport"):
        if column in df:
            result[f"{column}_distinct"] = int(df[column].nunique(dropna=True))
            result[f"{column}_top20"] = [
                {"value": str(key), "count": int(value)}
                for key, value in df[column].value_counts(dropna=False).head(20).items()
            ]
    if {"startingAirport", "destinationAirport"}.issubset(df.columns):
        result["unique_od_pairs"] = int(df[["startingAirport", "destinationAirport"]].drop_duplicates().shape[0])
    return result


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("csv", nargs="?", type=Path, default=DEFAULT_CSV)
    parser.add_argument("--output", type=Path, help="Optional JSON report path")
    args = parser.parse_args()
    report = analyze(args.csv)
    rendered = json.dumps(report, ensure_ascii=False, indent=2)
    print(rendered)
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(rendered + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
