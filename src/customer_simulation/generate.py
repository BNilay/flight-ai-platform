"""Generate reproducible synthetic customers, searches, reservations and purchases.

This is a behavioral simulator, not a record of real travelers, dates or demand.
Only NumPy and pandas are required (both are already used by the project).
"""

from __future__ import annotations

import argparse
import json
from collections import Counter, defaultdict
from dataclasses import dataclass
from pathlib import Path
from typing import Any

import numpy as np
import pandas as pd

SEED = 42
SIMULATION_START = pd.Timestamp("2025-01-01")
SIMULATION_DAYS = 365
SEGMENT_SHARES = {"business": 0.25, "economic": 0.30, "holiday": 0.30, "premium": 0.15}
SEGMENT_TRIP_PARAMS = {
    # Triangular distributions overlap around the original reference ranges.
    "business": (5, 14, 23),
    "economic": (0, 5, 10),
    "holiday": (0, 3, 7),
    "premium": (2, 8, 14),
}
SEGMENT_PRICE_SENSITIVITY = {"business": (0.22, 0.12), "economic": (0.78, 0.14), "holiday": (0.62, 0.18), "premium": (0.30, 0.15)}
SEGMENT_TIME_SENSITIVITY = {"business": (0.82, 0.12), "economic": (0.30, 0.16), "holiday": (0.38, 0.18), "premium": (0.68, 0.15)}
SEGMENT_BUSINESS_CABIN_P = {"business": 0.14, "economic": 0.025, "holiday": 0.07, "premium": 0.62}
SEGMENT_PURCHASE_P = {"business": 0.88, "economic": 0.80, "holiday": 0.78, "premium": 0.90}
AIRPORT_TO_CITY = {
    "AMD": "Ahmedabad", "BLR": "Bangalore", "BBI": "Bhubaneswar", "MAA": "Chennai",
    "DEL": "Delhi", "GOI": "Goa", "GAU": "Guwahati", "HYD": "Hyderabad",
    "JAI": "Jaipur", "COK": "Kochi", "CCU": "Kolkata", "LKO": "Lucknow",
    "BOM": "Mumbai", "PNQ": "Pune", "SXR": "Srinagar",
}
DEPARTURE_PREFS = {
    "business": {"Early_Morning": .20, "Morning": .28, "Afternoon": .20, "Evening": .20, "Night": .10, "Late_Night": .02},
    "economic": {"Early_Morning": .20, "Morning": .20, "Afternoon": .15, "Evening": .20, "Night": .20, "Late_Night": .05},
    "holiday": {"Early_Morning": .12, "Morning": .22, "Afternoon": .20, "Evening": .24, "Night": .17, "Late_Night": .05},
    "premium": {"Early_Morning": .15, "Morning": .28, "Afternoon": .22, "Evening": .22, "Night": .10, "Late_Night": .03},
}


@dataclass
class SimulationResult:
    tables: dict[str, pd.DataFrame]
    hidden_parameters: pd.DataFrame
    diagnostics: dict[str, Any]


def _normal01(rng: np.random.Generator, mean: float, sd: float) -> float:
    return float(np.clip(rng.normal(mean, sd), 0.01, 0.99))


def _source_labels(data_source: str) -> str:
    return "original_route" if data_source == "original" else "synthetic_route"


def load_offers(path: Path) -> tuple[pd.DataFrame, dict[tuple[str, str], dict[str, Any]]]:
    offers = pd.read_csv(path, low_memory=False)
    required = {"offer_id", "source_city", "destination_city", "airline", "flight", "departure_time", "arrival_time", "stops", "class", "duration", "days_left", "price", "data_source", "route_distance_km"}
    missing = required - set(offers.columns)
    if missing:
        raise ValueError(f"Flight offer file missing required fields: {sorted(missing)}")
    if offers["offer_id"].isna().any() or offers["offer_id"].duplicated().any():
        raise ValueError("offer_id must be non-null and unique in the input offers")

    routes: dict[tuple[str, str], dict[str, Any]] = {}
    # Split each route into days_left groups once so generation does not repeatedly scan 400k rows.
    for route, route_df in offers.groupby(["source_city", "destination_city"], sort=False):
        by_day = {int(day): frame.reset_index(drop=True) for day, frame in route_df.groupby("days_left", sort=False)}
        days = np.array(sorted(by_day), dtype=int)
        source_flags = route_df.groupby("data_source").size().to_dict()
        routes[(str(route[0]), str(route[1]))] = {
            "days": days,
            "by_day": by_day,
            "count": len(route_df),
            "sources": source_flags,
        }
    return offers, routes


def _build_profiles(n_customers: int, routes: dict, rng: np.random.Generator) -> tuple[pd.DataFrame, pd.DataFrame, dict[str, list[str]]]:
    segments = list(SEGMENT_SHARES)
    raw = np.array([SEGMENT_SHARES[s] * n_customers for s in segments])
    counts = np.floor(raw).astype(int)
    for idx in np.argsort(-(raw - counts))[: n_customers - counts.sum()]:
        counts[idx] += 1
    labels = np.concatenate([np.repeat(seg, count) for seg, count in zip(segments, counts)])
    rng.shuffle(labels)

    origin_counts = Counter()
    dests_by_origin: dict[str, list[str]] = defaultdict(list)
    route_weights: dict[tuple[str, str], float] = {}
    for (origin, destination), info in routes.items():
        origin_counts[origin] += info["count"]
        dests_by_origin[origin].append(destination)
        route_weights[(origin, destination)] = max(1.0, info["count"]) ** 0.45
    cities = sorted(dests_by_origin)
    city_probs = np.array([origin_counts[c] ** 0.45 for c in cities], dtype=float)
    city_probs /= city_probs.sum()

    customers, hidden, preferences = [], [], {}
    airline_names = ["Air_India", "Indigo", "SpiceJet", "Vistara", "AirAsia", "GO_FIRST"]
    airline_base = np.array([.32, .30, .10, .18, .06, .04])
    for i, segment in enumerate(labels, start=1):
        cid = f"CUS-{i:06d}"
        home = str(rng.choice(cities, p=city_probs))
        possible = dests_by_origin[home]
        weights = np.array([route_weights[(home, d)] for d in possible], dtype=float)
        weights /= weights.sum()
        # A variable number of preferred routes keeps single-route and multi-route profiles.
        route_n = int(rng.choice([1, 2, 3], p=[.35, .43, .22]))
        picked_n = min(route_n, len(possible))
        preferred_dests = rng.choice(possible, size=picked_n, replace=False, p=weights).tolist()
        pref_routes = [f"{home} → {d}" for d in preferred_dests]
        mu, sd = SEGMENT_PRICE_SENSITIVITY[segment]
        price_sens = _normal01(rng, mu, sd)
        mu, sd = SEGMENT_TIME_SENSITIVITY[segment]
        time_sens = _normal01(rng, mu, sd)
        p_business = float(np.clip(rng.normal(SEGMENT_BUSINESS_CABIN_P[segment], .08), .01, .95))
        trip_lo, trip_mid, trip_hi = SEGMENT_TRIP_PARAMS[segment]
        annual_trips = int(np.clip(round(rng.triangular(trip_lo, trip_mid, trip_hi)), 0, 25))
        # Each person has a persistent carrier affinity, but it is a soft preference.
        carrier_weights = airline_base * rng.lognormal(0, .42, size=len(airline_names))
        carrier_weights /= carrier_weights.sum()
        fav_carriers = [airline_names[j] for j in np.argsort(carrier_weights)[-2:][::-1]]
        customer = {
            "customer_id": cid,
            "home_city": home,
            "profile_created_date": SIMULATION_START.strftime("%Y-%m-%d"),
            "profile_is_synthetic": True,
        }
        customers.append(customer)
        hidden.append({
            "customer_id": cid,
            "simulation_segment": segment,
            "annual_trip_intent_count": annual_trips,
            "preferred_routes": "|".join(pref_routes),
            "price_sensitivity": price_sens,
            "time_sensitivity": time_sens,
            "business_cabin_probability": p_business,
            "max_stops_tendency": float(rng.beta(2.5 if segment == "economic" else 1.6, 2.2)),
            "preferred_airlines": "|".join(fav_carriers),
            "preferred_airline_weights": "|".join(f"{a}:{carrier_weights[j]:.5f}" for j, a in enumerate(airline_names)),
            "purchase_probability": float(np.clip(rng.normal(SEGMENT_PURCHASE_P[segment], .06), .5, .99)),
            "route_repeat_probability": float(np.clip(rng.normal(.72 if segment == "business" else .58, .12), .20, .95)),
            "preferred_destinations": "|".join(preferred_dests),
        })
        preferences[cid] = pref_routes
    return pd.DataFrame(customers), pd.DataFrame(hidden), preferences


def _season_weight(date: pd.Timestamp, segment: str) -> float:
    month = date.month
    if segment == "business":
        return 1.15 if date.dayofweek < 5 else .72
    if segment in ("holiday", "premium"):
        return 1.25 if month in (4, 5, 11, 12) else 1.0
    return 1.10 if month in (5, 10, 11, 12) else 1.0


def _choose_route(home: str, destinations: list[str], repeat_p: float, routes: dict, rng: np.random.Generator) -> tuple[str, str]:
    outgoing = [dest for (origin, dest) in routes if origin == home]
    if not outgoing:
        raise ValueError(f"No outgoing offers for home city {home}")
    if destinations and rng.random() < repeat_p:
        dest = str(rng.choice(destinations))
        if (home, dest) in routes:
            return home, dest
    weights = np.array([routes[(home, d)]["count"] ** .45 for d in outgoing], dtype=float)
    weights /= weights.sum()
    return home, str(rng.choice(outgoing, p=weights))


def _sample_candidates(route_day: pd.DataFrame, rng: np.random.Generator, max_each_class: int = 3) -> pd.DataFrame:
    pieces = []
    for cabin, group in route_day.groupby("class", sort=False):
        take = min(max_each_class, len(group))
        if take:
            # Keep both original and synthetic offer sources represented where available.
            source_pieces = []
            for _, source_group in group.groupby("data_source", sort=False):
                source_pieces.append(source_group.sample(n=min(2, len(source_group)), random_state=int(rng.integers(0, 2**32 - 1))))
            pool = pd.concat(source_pieces, ignore_index=True).drop_duplicates("offer_id")
            if len(pool) < take:
                remainder = group[~group.offer_id.isin(pool.offer_id)]
                if len(remainder):
                    pool = pd.concat([pool, remainder.sample(n=min(take-len(pool), len(remainder)), random_state=int(rng.integers(0, 2**32-1)))])
            if len(pool) > take:
                pool = pool.sample(n=take, random_state=int(rng.integers(0, 2**32-1)))
            pieces.append(pool)
    if not pieces:
        return route_day.sample(n=min(6, len(route_day)), random_state=int(rng.integers(0, 2**32 - 1)))
    return pd.concat(pieces, ignore_index=True).drop_duplicates("offer_id")


def _choice_probabilities(candidates: pd.DataFrame, hidden: dict[str, Any], segment: str, rng: np.random.Generator) -> tuple[np.ndarray, np.ndarray]:
    price = candidates["price"].to_numpy(dtype=float)
    duration = candidates["duration"].to_numpy(dtype=float)
    price_rel = np.log1p(price / max(np.median(price), 1))
    duration_rel = duration / max(np.median(duration), .1)
    score = -float(hidden["price_sensitivity"]) * price_rel - float(hidden["time_sensitivity"]) * duration_rel
    is_business = candidates["class"].to_numpy() == "Business"
    p_bus = float(hidden["business_cabin_probability"])
    score += np.where(is_business, np.log(max(p_bus, .01)), np.log(max(1-p_bus, .01)))
    airline_pref = str(hidden["preferred_airlines"]).split("|")
    score += np.where(candidates.airline.isin(airline_pref), .38, 0.0)
    maxstops = float(hidden["max_stops_tendency"])
    score += np.where(candidates.stops.eq("zero"), .25 + .35 * (1-maxstops), np.where(candidates.stops.eq("one"), .16, -.12 * maxstops))
    dep_pref = DEPARTURE_PREFS[segment]
    score += candidates.departure_time.map(dep_pref).fillna(.08).to_numpy(dtype=float)
    # Per-search taste shock and softmax retain preference while avoiding deterministic argmax.
    score += rng.normal(0, .24, size=len(candidates))
    temperature = float(rng.uniform(.72, 1.18))
    z = (score - score.max()) / temperature
    probs = np.exp(z)
    probs /= probs.sum()
    return score, probs


def simulate(n_customers: int, offers_path: Path, seed: int = SEED) -> SimulationResult:
    rng = np.random.default_rng(seed)
    offers, route_index = load_offers(offers_path)
    customers, hidden_df, preferred_routes = _build_profiles(n_customers, route_index, rng)
    hidden_map = hidden_df.set_index("customer_id").to_dict("index")
    customer_map = customers.set_index("customer_id").to_dict("index")

    sessions, impressions, reservations, purchases = [], [], [], []
    route_counter: Counter = Counter()
    purchased_route_counter: Counter = Counter()
    purchased_per_customer: Counter = Counter()
    target_intents = int(hidden_df.annual_trip_intent_count.sum())

    for customer in customers.itertuples(index=False):
        c = customer_map[customer.customer_id]
        h = hidden_map[customer.customer_id]
        segment = h["simulation_segment"]
        destinations = str(h["preferred_destinations"]).split("|") if h["preferred_destinations"] else []
        for trip_idx in range(int(h["annual_trip_intent_count"])):
            origin, dest = _choose_route(c["home_city"], destinations, float(h["route_repeat_probability"]), route_index, rng)
            route = route_index[(origin, dest)]
            lead = int(rng.choice(route["days"], p=None))
            # Search is scheduled before the simulated departure and kept inside the simulation year.
            max_search_day = max(0, SIMULATION_DAYS - 1 - lead)
            dates = [SIMULATION_START + pd.Timedelta(days=int(rng.integers(0, max_search_day + 1))) for _ in range(8)]
            weights = np.array([_season_weight(d + pd.Timedelta(days=lead), segment) for d in dates])
            weights /= weights.sum()
            search_date = dates[int(rng.choice(len(dates), p=weights))]
            flight_date = search_date + pd.Timedelta(days=lead)
            route_day = route["by_day"].get(lead)
            if route_day is None or route_day.empty:
                # Route's observed day support is the admissible offer calendar for this simulated search.
                lead = int(rng.choice(route["days"]))
                flight_date = search_date + pd.Timedelta(days=lead)
                if flight_date >= SIMULATION_START + pd.Timedelta(days=SIMULATION_DAYS):
                    search_date = SIMULATION_START + pd.Timedelta(days=SIMULATION_DAYS-1-lead)
                    flight_date = search_date + pd.Timedelta(days=lead)
                route_day = route["by_day"][lead]
            search_id = f"SEA-{len(sessions)+1:08d}"
            session_row = {
                "search_id": search_id, "customer_id": customer.customer_id,
                "search_date": search_date.strftime("%Y-%m-%d"), "flight_date": flight_date.strftime("%Y-%m-%d"),
                "days_left": lead, "origin_city": origin, "destination_city": dest,
                "route_key": f"{origin} → {dest}", "route_source": "original_route" if route["sources"].get("original", 0) else "synthetic_route",
                "search_is_synthetic": True,
            }
            sessions.append(session_row)
            route_counter[(origin, dest)] += 1
            candidates = _sample_candidates(route_day, rng)
            scores, probs = _choice_probabilities(candidates, h, segment, rng)
            selected_idx = int(rng.choice(len(candidates), p=probs))
            selected = candidates.iloc[selected_idx]
            for j, (_, offer) in enumerate(candidates.iterrows()):
                impressions.append({
                    "search_id": search_id, "customer_id": customer.customer_id,
                    "offer_id": offer.offer_id, "candidate_rank": j+1,
                    "selected": bool(j == selected_idx), "offer_source": offer.data_source,
                    "route_source": _source_labels(offer.data_source),
                })
            # Convert selected intent into reservation/purchase with segment-level stochastic conversion.
            if rng.random() < float(h["purchase_probability"]):
                reservation_id = f"RES-{len(reservations)+1:08d}"
                purchase_id = f"PUR-{len(purchases)+1:08d}"
                purchase_lag = int(rng.integers(0, max(1, min(lead, 5))))
                purchase_date = search_date + pd.Timedelta(days=purchase_lag)
                snapshot = {
                    "offer_id": selected.offer_id, "airline": selected.airline, "flight": selected.flight,
                    "class": selected["class"], "stops": selected.stops,
                    "departure_time": selected.departure_time, "arrival_time": selected.arrival_time,
                    "duration": float(selected.duration), "price_at_purchase": float(selected.price),
                    "route_distance_km": float(selected.route_distance_km), "offer_data_source": selected.data_source,
                    "route_source": _source_labels(selected.data_source),
                    "transit_airport": selected.get("transit_airport", np.nan),
                }
                reservations.append({
                    "reservation_id": reservation_id, "search_id": search_id,
                    "customer_id": customer.customer_id, "offer_id": selected.offer_id,
                    "purchase_id": purchase_id, "reservation_date": purchase_date.strftime("%Y-%m-%d"),
                    "reservation_status": "purchased", "route_source": snapshot["route_source"],
                })
                purchases.append({
                    "purchase_id": purchase_id, "reservation_id": reservation_id,
                    "search_id": search_id, "customer_id": customer.customer_id,
                    "purchase_date": purchase_date.strftime("%Y-%m-%d"),
                    "flight_date": flight_date.strftime("%Y-%m-%d"),
                    "origin_city": origin, "destination_city": dest,
                    "route_key": f"{origin} → {dest}", "days_left_at_search": lead,
                    **snapshot, "purchase_is_synthetic": True,
                })
                purchased_route_counter[(origin, dest)] += 1
                purchased_per_customer[customer.customer_id] += 1

    tables = {
        "customers": customers,
        "search_sessions": pd.DataFrame(sessions),
        "offer_impressions": pd.DataFrame(impressions),
        "reservations": pd.DataFrame(reservations),
        "purchase_history": pd.DataFrame(purchases),
    }
    tables["search_sessions"] = add_temporal_split(tables["search_sessions"])
    # Observable, strictly as-of search features; hidden simulator preferences never enter this table.
    tables["search_sessions"] = add_asof_features(tables["search_sessions"], tables["purchase_history"])
    diagnostics = {
        "seed": seed, "simulation_period_start": SIMULATION_START.strftime("%Y-%m-%d"),
        "simulation_period_end": (SIMULATION_START + pd.Timedelta(days=SIMULATION_DAYS-1)).strftime("%Y-%m-%d"),
        "customer_count": n_customers, "trip_intent_count": len(sessions),
        "purchase_count": len(purchases), "reservation_count": len(reservations),
        "offer_impression_count": len(impressions), "intent_count_expected_from_profiles": target_intents,
        "segment_customer_counts": hidden_df.simulation_segment.value_counts().to_dict(),
        "segment_trip_intent_counts": hidden_df.set_index("customer_id").simulation_segment.reindex(tables["search_sessions"].customer_id).value_counts().to_dict(),
        "intent_route_counts": {f"{a} → {b}": n for (a,b),n in route_counter.items()},
        "purchase_route_counts": {f"{a} → {b}": n for (a,b),n in purchased_route_counter.items()},
        "customer_purchase_counts": list(purchased_per_customer.values()),
    }
    return SimulationResult(tables, hidden_df, diagnostics)


def add_asof_features(sessions: pd.DataFrame, purchases: pd.DataFrame) -> pd.DataFrame:
    """Attach only purchases strictly before each search to prevent future leakage."""
    if sessions.empty:
        return sessions
    sessions = sessions.copy()
    purchases = purchases.copy()
    sessions["search_date"] = pd.to_datetime(sessions.search_date)
    if purchases.empty:
        for col, default in {"prior_purchase_count": 0, "prior_unique_routes": 0, "prior_median_price": np.nan, "prior_economy_share": np.nan, "prior_direct_share": np.nan}.items():
            sessions[col] = default
        return sessions
    purchases["purchase_date"] = pd.to_datetime(purchases.purchase_date)
    purchases = purchases.sort_values("purchase_date")
    by_customer: dict[str, list[dict[str, Any]]] = defaultdict(list)
    for p in purchases.to_dict("records"):
        by_customer[p["customer_id"]].append(p)
    features = []
    for s in sessions.itertuples(index=False):
        prior = [p for p in by_customer.get(s.customer_id, []) if p["purchase_date"] < s.search_date]
        features.append({
            "prior_purchase_count": len(prior),
            "prior_unique_routes": len({p["route_key"] for p in prior}),
            "prior_median_price": float(np.median([p["price_at_purchase"] for p in prior])) if prior else np.nan,
            "prior_economy_share": float(np.mean([p["class"] == "Economy" for p in prior])) if prior else np.nan,
            "prior_direct_share": float(np.mean([p["stops"] == "zero" for p in prior])) if prior else np.nan,
        })
    return pd.concat([sessions.reset_index(drop=True), pd.DataFrame(features)], axis=1)


def add_temporal_split(sessions: pd.DataFrame) -> pd.DataFrame:
    """Assign train/validation/test labels by search date without splitting a date."""
    sessions = sessions.copy()
    dates = pd.to_datetime(sessions.search_date)
    daily = dates.value_counts().sort_index()
    cumulative = daily.cumsum() / max(1, len(sessions))
    train_idx = min(len(cumulative)-1, int(np.searchsorted(cumulative.to_numpy(), .70, side="left")))
    validation_idx = min(len(cumulative)-1, int(np.searchsorted(cumulative.to_numpy(), .85, side="left")))
    train_cut, validation_cut = cumulative.index[train_idx], cumulative.index[validation_idx]
    sessions["temporal_split"] = np.where(dates <= train_cut, "train", np.where(dates <= validation_cut, "validation", "test"))
    return sessions


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--offers", type=Path, default=Path("data/processed/flight_booking_extended.csv"))
    parser.add_argument("--customers", type=int, default=15_000)
    parser.add_argument("--seed", type=int, default=SEED)
    parser.add_argument("--output-dir", type=Path, default=Path("data/processed/customer_simulation"))
    parser.add_argument("--label", default="full", help="Output name prefix, e.g. pilot or full")
    args = parser.parse_args()

    result = simulate(args.customers, args.offers, args.seed)
    from .quality import run_quality_checks
    report = run_quality_checks(result, args.offers)
    args.output_dir.mkdir(parents=True, exist_ok=True)
    for name, frame in result.tables.items():
        frame.to_csv(args.output_dir / f"{args.label}_{name}.csv", index=False)
    result.hidden_parameters.to_csv(args.output_dir / f"{args.label}_simulation_parameters.csv", index=False)
    (args.output_dir / f"{args.label}_diagnostics.json").write_text(json.dumps(result.diagnostics, indent=2), encoding="utf-8")
    (args.output_dir / f"{args.label}_quality_report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps({"label": args.label, "customers": args.customers, "counts": {k: len(v) for k,v in result.tables.items()}, "quality": report["status"], "checks_passed": report["passed_count"], "checks_total": report["check_count"], "failures": report["failures"]}, indent=2))
    if report["status"] != "success":
        raise SystemExit(1)


if __name__ == "__main__":
    main()

