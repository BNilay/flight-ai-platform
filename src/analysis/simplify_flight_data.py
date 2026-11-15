"""Build a compact seven-column flight-offer table for notebook exploration."""
import argparse
from pathlib import Path

import pandas as pd


ROOT = Path(__file__).resolve().parents[2]
DEFAULT_INPUT = ROOT / "data" / "processed" / "flightai_analysis.csv"
DEFAULT_OUTPUT = ROOT / "data" / "processed" / "flights_simple.csv"


def simplify(input_path: Path, output_path: Path) -> pd.DataFrame:
    needed = [
        "legId", "routeCanonical", "segmentsAirlineName", "totalFare",
        "travelDurationMinutes", "segmentsCabinCode",
    ]
    df = pd.read_csv(input_path, usecols=needed, low_memory=False)
    airline_segments = df["segmentsAirlineName"].fillna("").str.split("||", regex=False)
    cabin_segments = df["segmentsCabinCode"].fillna("").str.split("||", regex=False)
    segment_counts = airline_segments.str.len()

    # Refuse to invent a stop count if the segment fields are incomplete or inconsistent.
    if (segment_counts < 1).any() or (segment_counts != cabin_segments.str.len()).any():
        raise ValueError("Airline and cabin segment counts are incomplete or inconsistent.")

    simple = pd.DataFrame({
        "flight_id": df["legId"],
        "route": df["routeCanonical"],
        "airline": df["segmentsAirlineName"],
        "price": df["totalFare"],
        "duration_min": df["travelDurationMinutes"],
        "stops": segment_counts - 1,
        "cabin": df["segmentsCabinCode"],
    })

    output_path.parent.mkdir(parents=True, exist_ok=True)
    simple.to_csv(output_path, index=False, encoding="utf-8")
    print(f"Saved: {output_path}")
    print(f"Rows: {len(simple):,}; columns: {', '.join(simple.columns)}")
    print(f"Repeated flight_id rows retained: {int(simple['flight_id'].duplicated().sum()):,}")
    print("Stops distribution:")
    print(simple["stops"].value_counts().sort_index().to_string())
    return simple


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=Path, default=DEFAULT_INPUT)
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    args = parser.parse_args()
    simplify(args.input, args.output)


if __name__ == "__main__":
    main()
