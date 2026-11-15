"""Create a notebook-ready copy of the Expedia sample without deleting rows.

Usage: python src/analysis/prepare_flight_data.py [input.csv] [--output path.csv]
"""
import argparse
import json
from pathlib import Path

import pandas as pd


ROOT = Path(__file__).resolve().parents[2]
DEFAULT_INPUT = ROOT / "data" / "flightai_sample_v2.csv"
DEFAULT_OUTPUT = ROOT / "data" / "processed" / "flightai_analysis.csv"


def prepare(input_path: Path, output_path: Path) -> dict:
    df = pd.read_csv(input_path, low_memory=False)
    original_rows = len(df)
    df.columns = [column.strip() for column in df.columns]

    for column in df.select_dtypes(include="object").columns:
        df[column] = df[column].str.strip()

    parse_errors = {}
    for column in ("searchDate", "flightDate"):
        if column in df:
            parsed = pd.to_datetime(df[column], errors="coerce")
            parse_errors[column] = int(parsed.isna().sum())
            df[column] = parsed.dt.strftime("%Y-%m-%d")
            df.loc[parsed.isna(), column] = pd.NA

    if "travelDuration" in df:
        duration = pd.to_timedelta(df["travelDuration"], errors="coerce")
        parse_errors["travelDuration"] = int(duration.isna().sum())
        df["travelDurationMinutes"] = (duration.dt.total_seconds() / 60).round().astype("Int64")

    for column in ("baseFare", "totalFare", "seatsRemaining", "elapsedDays", "totalTravelDistance"):
        if column in df:
            converted = pd.to_numeric(df[column], errors="coerce")
            parse_errors[column] = int(converted.isna().sum() - df[column].isna().sum())
            df[column] = converted

    if {"startingAirport", "destinationAirport"}.issubset(df.columns):
        df["routeCanonical"] = df["startingAirport"].astype("string") + " -> " + df["destinationAirport"].astype("string")
    if {"searchDate", "flightDate"}.issubset(df.columns):
        search = pd.to_datetime(df["searchDate"], errors="coerce")
        flight = pd.to_datetime(df["flightDate"], errors="coerce")
        df["daysBeforeFlight"] = (flight - search).dt.days.astype("Int64")

    output_path.parent.mkdir(parents=True, exist_ok=True)
    df.to_csv(output_path, index=False, encoding="utf-8")

    report = {
        "source": str(input_path),
        "output": str(output_path),
        "rows": int(len(df)),
        "rows_removed": int(original_rows - len(df)),
        "columns": list(df.columns),
        "missing_by_column": {key: int(value) for key, value in df.isna().sum().items()},
        "parse_errors": parse_errors,
        "exact_duplicate_rows": int(df.duplicated().sum()),
        "duplicate_legId_rows": int(df["legId"].duplicated().sum()) if "legId" in df else None,
        "date_ranges": {},
        "routes": int(df["routeCanonical"].nunique(dropna=True)) if "routeCanonical" in df else None,
    }
    for column in ("searchDate", "flightDate"):
        if column in df and df[column].notna().any():
            dates = pd.to_datetime(df[column], errors="coerce")
            report["date_ranges"][column] = {
                "min": dates.min().date().isoformat(),
                "max": dates.max().date().isoformat(),
                "distinct": int(dates.nunique()),
            }
    report_path = output_path.with_name("flightai_analysis_profile.json")
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, ensure_ascii=False, indent=2))
    print(f"\nProfile saved to: {report_path}")
    return report


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", nargs="?", type=Path, default=DEFAULT_INPUT)
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    args = parser.parse_args()
    prepare(args.input, args.output)


if __name__ == "__main__":
    main()
