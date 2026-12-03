"""Rank already eligible flight offers using an observable customer profile."""

from math import isfinite


def _rank_scores(values):
    """Normalized ascending average ranks, matching pandas rank(method='average')."""
    n = len(values)
    if n == 1:
        return [1.0]
    ordered = sorted(range(n), key=lambda index: values[index])
    result = [0.0] * n
    start = 0
    while start < n:
        end = start + 1
        while end < n and values[ordered[end]] == values[ordered[start]]:
            end += 1
        mean_rank = ((start + 1) + end) / 2
        for index in ordered[start:end]:
            result[index] = 1 - (mean_rank - 1) / (n - 1)
        start = end
    return result


def rank_flights(candidates, profile):
    """Return eligible candidates sorted by fixed validation-selected scores.

    Each candidate requires offer_id, price, duration, class and airline.
    The profile requires history_count and, when positive, mean_price,
    economy_share and carrier_shares (airline -> proportion).
    Eligibility and profile timestamps must be verified by the caller.
    """
    candidates = list(candidates)
    if not candidates:
        return []
    forbidden = {"purchased", "selected", "purchase_date", "purchase_match"}
    ids = []
    for offer in candidates:
        if forbidden.intersection(offer):
            raise ValueError("Evaluation labels cannot be ranking inputs")
        ids.append(offer["offer_id"])
        if not isinstance(offer["offer_id"], str) or not offer["offer_id"]:
            raise ValueError("offer_id must be a nonempty string")
        if any(not isfinite(float(offer[key])) or float(offer[key]) <= 0 for key in ("price", "duration")):
            raise ValueError("price and duration must be finite and positive")
        if offer["class"] not in {"Economy", "Business"}:
            raise ValueError("unsupported cabin class")
    if len(ids) != len(set(ids)):
        raise ValueError("offer_id must be unique within the search")
    count = profile["history_count"]
    if not isinstance(count, int) or isinstance(count, bool) or count < 0:
        raise ValueError("history_count must be a nonnegative integer")
    if count:
        mean_price = float(profile["mean_price"])
        economy_share = float(profile["economy_share"])
        carrier_shares = profile["carrier_shares"]
        if not isfinite(mean_price) or mean_price <= 0 or not isfinite(economy_share) or not 0 <= economy_share <= 1:
            raise ValueError("invalid profile price or economy share")
        if any(not isfinite(float(v)) or not 0 <= float(v) <= 1 for v in carrier_shares.values()):
            raise ValueError("invalid carrier share")
    price_scores = _rank_scores([float(offer["price"]) for offer in candidates])
    duration_scores = _rank_scores([float(offer["duration"]) for offer in candidates])
    results = []
    for offer, price_score, duration_score in zip(candidates, price_scores, duration_scores):
        if count:
            price = float(offer["price"])
            price_match = 1 / (1 + abs(price - mean_price) / mean_price)
            cabin_match = economy_share if offer["class"] == "Economy" else 1 - economy_share
            carrier_share = float(carrier_shares.get(offer["airline"], 0))
            score = .25 * price_score + .15 * duration_score + .15 * price_match + .20 * cabin_match + .10 * carrier_share
        else:
            score = price_score
        results.append({**offer, "ranking_score": score})
    return sorted(results, key=lambda item: (-item["ranking_score"], float(item["price"]), item["offer_id"]))
