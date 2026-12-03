"""Deterministic route baseline using only purchases before the prediction day."""

from collections import Counter
from datetime import date


def rank_popular(purchases, cutoff):
    """Rank training routes using purchases strictly before the cutoff date."""
    cutoff = date.fromisoformat(cutoff)
    counts = Counter(
        item["route_key"] for item in purchases
        if date.fromisoformat(item["purchase_date"]) < cutoff
    )
    return sorted(counts, key=lambda route: (-counts[route], route))


def recommend(purchases, snapshot_date, popular_routes, limit=3):
    """Return known routes first and fill with a precomputed popularity ranking.

    purchases must contain only the target customer's records. The function
    excludes the prediction day because the data has no intraday timestamps.
    """
    if limit < 1:
        raise ValueError("limit must be positive")
    snapshot = date.fromisoformat(snapshot_date)
    history = [item for item in purchases if date.fromisoformat(item["purchase_date"]) < snapshot]
    counts = Counter(item["route_key"] for item in history)
    latest = []
    if history:
        latest_day = max(date.fromisoformat(item["purchase_date"]) for item in history)
        latest = sorted({item["route_key"] for item in history
                         if date.fromisoformat(item["purchase_date"]) == latest_day})
    recent = latest if len(latest) == 1 else []
    frequent = sorted(counts, key=lambda route: (-counts[route], route))
    result = []
    for route in recent + frequent + list(popular_routes):
        if route not in result:
            result.append(route)
        if len(result) == limit:
            break
    return {"method": "history_baseline", "snapshot_date": snapshot_date,
            "history_count": len(history), "recommendations": result}
