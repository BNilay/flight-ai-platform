"""Deterministic reference comparisons, including invalid inputs.

Run after building the RankingTrial project from the repository root.
"""
import json
import math
from pathlib import Path
import random
import subprocess
import sys

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root))
from src.flight_ranking.ranker import rank_flights

dll = root / "backend/FlightAI.RankingTrial/bin/Debug/net10.0/FlightAI.RankingTrial.dll"
if not dll.exists():
    raise SystemExit("Build backend/FlightAI.RankingTrial first.")


def csharp(cases):
    return subprocess.run(["dotnet", str(dll)], input=json.dumps(cases, ensure_ascii=True),
                          text=True, capture_output=True)


def candidate(offer_id, price=100, duration=2, cabin="Economy", airline="A"):
    return {"offer_id": offer_id, "price": price, "duration": duration,
            "class": cabin, "airline": airline}


history = {"history_count": 5, "mean_price": 200, "economy_share": .6,
           "carrier_shares": {"A": .4, "B": .6}}
no_history = {"history_count": 0}
cases = [
    ("equal values", [candidate("A"), candidate("B"), candidate("C")], history),
    ("unseen airline and cabin", [candidate("A", 50, 4, "Business", "C"),
                                  candidate("B", 300, 1, "Economy", "A")], history),
    ("all business", [candidate("A", 90, 2, "Business"), candidate("B", 200, 2, "Business")],
     dict(history, economy_share=0)),
    ("all economy", [candidate("A", 90, 2), candidate("B", 200, 2)],
     dict(history, economy_share=1)),
    ("ASCII identifier ties", [candidate("z"), candidate("A"), candidate("a"), candidate("0")], history),
    ("empty candidates", [], no_history),
]
rng = random.Random(20261215)
for n in range(1, 101):
    offers = [candidate(f"O-{n:03}-{i:03}", rng.choice([50, 100, 150, 300, 1000]),
                        rng.choice([1, 2, 2.5, 6]), rng.choice(["Economy", "Business"]),
                        rng.choice(["A", "B", "unknown"])) for i in range(rng.randint(1, 40))]
    cases.append((f"generated-{n}", offers, history if n % 2 else no_history))

payload = [{"candidates": offers, "profile": profile} for _, offers, profile in cases]
process = csharp(payload)
if process.returncode:
    raise SystemExit(f"C# comparison failed: {process.stderr}")
actual = json.loads(process.stdout)
assert len(actual) == len(cases)
for (name, offers, profile), result in zip(cases, actual):
    expected = rank_flights(offers, profile)
    assert [x["offer_id"] for x in result] == [x["offer_id"] for x in expected], name
    for a, b in zip(result, expected):
        assert math.isclose(a["ranking_score"], b["ranking_score"], rel_tol=1e-12, abs_tol=1e-12), name
print(f"Valid cases matched: {len(cases)} (seed 20261215).")

invalid_cases = [
    ("duplicate identifiers", [candidate("A"), candidate("A")], history),
    ("empty identifier", [candidate("")], history),
    ("zero price", [candidate("A", price=0)], history),
    ("negative duration", [candidate("A", duration=-1)], history),
    ("unsupported cabin", [candidate("A", cabin="First")], history),
    ("negative history", [candidate("A")], {"history_count": -1}),
    ("invalid average price", [candidate("A")], dict(history, mean_price=0)),
    ("invalid economy share", [candidate("A")], dict(history, economy_share=1.1)),
    ("invalid carrier share", [candidate("A")], dict(history, carrier_shares={"A": -0.1})),
]
for name, offers, profile in invalid_cases:
    try:
        rank_flights(offers, profile)
    except (ValueError, TypeError, KeyError):
        pass
    else:
        raise AssertionError(f"Python accepted invalid case: {name}")
    result = csharp([{"candidates": offers, "profile": profile}])
    assert result.returncode != 0, f"C# accepted invalid case: {name}"
    print(f"Rejected by both: {name}")

# Python sorts Unicode code points; .NET Ordinal compares UTF-16 code units.
unicode_offers = [candidate("\ue000"), candidate("\U00010000")]
python_ids = [x["offer_id"] for x in rank_flights(unicode_offers, history)]
result = csharp([{"candidates": unicode_offers, "profile": history}])
assert result.returncode == 0
dotnet_ids = [x["offer_id"] for x in json.loads(result.stdout)[0]]
if python_ids != dotnet_ids:
    print("Known difference: non-BMP Unicode identifiers can sort differently on exact ties.")
else:
    print("Non-BMP Unicode tie order matched.")
