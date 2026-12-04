"""Compare C# results with Python reference for fixed eligible-offer cases."""
import json
import math
from pathlib import Path
import subprocess
import sys

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root))
from src.flight_ranking.ranker import rank_flights

offers = [
    {"offer_id": "B", "price": 200, "duration": 2, "class": "Economy", "airline": "A"},
    {"offer_id": "A", "price": 100, "duration": 3, "class": "Business", "airline": "B"},
    {"offer_id": "C", "price": 200, "duration": 2, "class": "Economy", "airline": "B"},
]
history = {"history_count": 4, "mean_price": 180, "economy_share": 0.75, "carrier_shares": {"A": 0.8, "B": 0.2}}
no_history = {"history_count": 0}
cases = [
    ("bos", [], no_history),
    ("tek", offers[:1], history),
    ("cok-gecmisli", offers, history),
    ("gecmissiz-esit-fiyat", offers, no_history),
    ("esit-puan-ve-fiyat", [dict(offers[0], offer_id="Z"), dict(offers[0], offer_id="A")], history),
    ("tek-gecmissiz", offers[:1], no_history),
]
payload = [{"candidates": c, "profile": p} for _, c, p in cases]
process = subprocess.run(
    ["dotnet", "run", "--project", str(root / "backend/FlightAI.RankingTrial"), "--no-build"],
    input=json.dumps(payload), text=True, capture_output=True, check=True,
)
actual = json.loads(process.stdout)
assert len(actual) == len(cases)
for (name, candidates, profile), result in zip(cases, actual):
    expected = rank_flights(candidates, profile)
    assert [x["offer_id"] for x in result] == [x["offer_id"] for x in expected], name
    for csharp, python in zip(result, expected):
        assert math.isclose(csharp["ranking_score"], python["ranking_score"], rel_tol=1e-12, abs_tol=1e-12), name
    print(f"{name}: OK ({len(result)} aday)")
