"""Features for the 30-day Random Forest route experiment.

The caller supplies one customer's observed purchase history, with the same
route keys and city names used for training. This module does not fit or load
a model and does not read the database.
"""
from collections import Counter
from datetime import date
from math import isfinite
from statistics import median


MODEL_FEATURES = (
    "last_route", "favorite_route", "last_origin", "purchase_count",
    "distinct_routes", "favorite_share", "days_since_last", "median_price",
    "business_share", "direct_share", "snapshot_month",
)


def build_features(purchases, snapshot_date):
    """Return notebook-equivalent features, or None when there is no prior history.

    Dates must be ISO calendar dates. Input must contain one user's records;
    only purchases strictly before the snapshot date are used. The caller is
    responsible for filtering by user and applying the appropriate time zone.
    Required fields: purchase_date, route_key, origin_city, price_at_purchase,
    class, stops. No target or future data is used to calculate features.
    """
    snapshot = date.fromisoformat(snapshot_date)
    prior = []
    for row in purchases:
        purchase_date = date.fromisoformat(row["purchase_date"])
        if purchase_date >= snapshot:
            continue
        route = row["route_key"]
        origin = row["origin_city"]
        price = float(row["price_at_purchase"])
        cabin = row["class"]
        stops = row["stops"]
        if (not isinstance(route, str) or not route or not isinstance(origin, str) or not origin
                or not isfinite(price) or price <= 0 or cabin not in {"Economy", "Business"}
                or stops not in {"zero", "one", "two_or_more"}):
            raise ValueError("Invalid purchase history field")
        prior.append((purchase_date, route, origin, price, cabin, stops))
    if not prior:
        return None

    counts = Counter(row[1] for row in prior)
    favorite = min(counts, key=lambda route: (-counts[route], route))
    last_date = max(row[0] for row in prior)
    last_routes = {row[1] for row in prior if row[0] == last_date}
    last_origins = {row[2] for row in prior if row[0] == last_date}
    n = len(prior)
    return {
        "purchase_count": n,
        "distinct_routes": len(counts),
        "favorite_route": favorite,
        "favorite_share": counts[favorite] / n,
        "days_since_last": (snapshot - last_date).days,
        "last_route": next(iter(last_routes)) if len(last_routes) == 1 else "__AMBIGUOUS__",
        "last_origin": next(iter(last_origins)) if len(last_origins) == 1 else "__AMBIGUOUS__",
        "median_price": median(row[3] for row in prior),
        "business_share": sum(row[4] == "Business" for row in prior) / n,
        "direct_share": sum(row[5] == "zero" for row in prior) / n,
        "snapshot_month": snapshot.month,
    }
