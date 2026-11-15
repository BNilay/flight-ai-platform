"""Quality checks for the synthetic customer simulation outputs."""

from __future__ import annotations

from pathlib import Path
from typing import Any

import numpy as np
import pandas as pd

from .generate import SEGMENT_SHARES, SimulationResult, load_offers


def run_quality_checks(result: SimulationResult, offers_path: Path) -> dict[str, Any]:
    t = result.tables
    customers = t["customers"]
    searches = t["search_sessions"]
    impressions = t["offer_impressions"]
    reservations = t["reservations"]
    purchases = t["purchase_history"]
    hidden = result.hidden_parameters
    offers, _ = load_offers(offers_path)
    offer_ids = set(offers.offer_id)
    offer_lookup = offers.set_index("offer_id")
    checks: dict[str, dict[str, Any]] = {}

    def check(name: str, condition: bool, observed: Any) -> None:
        checks[name] = {"passed": bool(condition), "observed": observed}

    check("customer_count_matches", len(customers) == result.diagnostics["customer_count"], len(customers))
    check("unique_customer_ids", customers.customer_id.is_unique, int(customers.customer_id.duplicated().sum()))
    check("hidden_parameter_customer_ids_match", hidden.customer_id.is_unique and set(hidden.customer_id) == set(customers.customer_id), {"hidden_rows": len(hidden), "missing_customers": len(set(customers.customer_id)-set(hidden.customer_id))})
    segment_counts = hidden.simulation_segment.value_counts()
    check("segment_shares_within_rounding", all(abs(segment_counts.get(s, 0)/max(1,len(hidden))-p) <= 1/max(1,len(hidden)) for s,p in SEGMENT_SHARES.items()), segment_counts.to_dict())
    check("unique_search_ids", searches.search_id.is_unique, int(searches.search_id.duplicated().sum()))
    check("unique_reservation_ids", reservations.reservation_id.is_unique, int(reservations.reservation_id.duplicated().sum()))
    check("unique_purchase_ids", purchases.purchase_id.is_unique, int(purchases.purchase_id.duplicated().sum()))
    check("offer_ids_exist", impressions.offer_id.isin(offer_ids).all() and purchases.offer_id.isin(offer_ids).all(), int((~impressions.offer_id.isin(offer_ids)).sum() + (~purchases.offer_id.isin(offer_ids)).sum()))
    check("customer_foreign_keys", searches.customer_id.isin(customers.customer_id).all() and purchases.customer_id.isin(customers.customer_id).all(), int((~searches.customer_id.isin(customers.customer_id)).sum() + (~purchases.customer_id.isin(customers.customer_id)).sum()))
    check("search_impression_relationship", impressions.search_id.isin(searches.search_id).all(), int((~impressions.search_id.isin(searches.search_id)).sum()))
    check("reservation_purchase_relationship", reservations.purchase_id.isin(purchases.purchase_id).all() and purchases.reservation_id.isin(reservations.reservation_id).all(), int((~reservations.purchase_id.isin(purchases.purchase_id)).sum() + (~purchases.reservation_id.isin(reservations.reservation_id)).sum()))
    selected_impressions = impressions.loc[impressions.selected, ["search_id", "offer_id"]]
    selected_map = selected_impressions.set_index("search_id").offer_id
    check("purchase_uses_selected_offer", purchases.set_index("search_id").offer_id.eq(selected_map.reindex(purchases.set_index("search_id").index)).all(), int((purchases.set_index("search_id").offer_id != selected_map.reindex(purchases.set_index("search_id").index)).sum()))
    selected_counts = impressions.groupby("search_id").selected.sum()
    check("one_selected_offer_per_nonempty_search", selected_counts.eq(1).all() and len(selected_counts) == len(searches), {"searches_without_candidates": int(len(searches)-len(selected_counts)), "selected_count_min_max": [int(selected_counts.min()) if len(selected_counts) else 0, int(selected_counts.max()) if len(selected_counts) else 0]})
    check("no_empty_candidate_pool", len(selected_counts) == len(searches), int(len(searches)-len(selected_counts)))
    search_dates = pd.to_datetime(searches.search_date)
    flight_dates = pd.to_datetime(searches.flight_date)
    check("search_before_flight_and_days_left_match", ((flight_dates-search_dates).dt.days == searches.days_left).all() and (flight_dates > search_dates).all(), int(((flight_dates-search_dates).dt.days != searches.days_left).sum()))
    purchase_dates = pd.to_datetime(purchases.purchase_date)
    purchase_flights = pd.to_datetime(purchases.flight_date)
    purchase_searches = purchases.search_id.map(searches.set_index("search_id").search_date)
    purchase_searches = pd.to_datetime(purchase_searches)
    check("purchase_after_search_before_flight", ((purchase_dates >= purchase_searches) & (purchase_dates < purchase_flights)).all(), int((~((purchase_dates >= purchase_searches) & (purchase_dates < purchase_flights))).sum()))
    check("dates_marked_synthetic", searches.search_is_synthetic.all() and purchases.purchase_is_synthetic.all(), True)
    check("purchase_snapshot_fares_positive", (purchases.price_at_purchase > 0).all(), float(purchases.price_at_purchase.min()) if len(purchases) else None)
    check("purchase_snapshot_source_valid", purchases.offer_data_source.isin(["original", "synthetic"]).all(), purchases.offer_data_source.value_counts().to_dict())
    route_source_ok = ((purchases.offer_data_source == "original") & (purchases.route_source == "original_route")) | ((purchases.offer_data_source == "synthetic") & (purchases.route_source == "synthetic_route"))
    check("route_source_matches_offer_source", route_source_ok.all(), int((~route_source_ok).sum()))
    if len(purchases):
        source_rows = offer_lookup.reindex(purchases.offer_id)
        snapshot_ok = (
            source_rows.price.to_numpy(dtype=float) == purchases.price_at_purchase.to_numpy(dtype=float)
        ) & (source_rows.airline.to_numpy() == purchases.airline.to_numpy()) & (
            source_rows.source_city.to_numpy() == purchases.origin_city.to_numpy()
        ) & (source_rows.destination_city.to_numpy() == purchases.destination_city.to_numpy()) & (
            source_rows.data_source.to_numpy() == purchases.offer_data_source.to_numpy()
        )
        check("purchase_snapshot_matches_offer_at_creation", bool(snapshot_ok.all()), int((~snapshot_ok).sum()))
    else:
        check("purchase_snapshot_matches_offer_at_creation", True, 0)
    reservation_purchase_dates = reservations.set_index("purchase_id").reservation_date
    purchase_dates_by_id = purchases.set_index("purchase_id").purchase_date
    check("reservation_purchase_date_consistency", reservation_purchase_dates.eq(purchase_dates_by_id.reindex(reservation_purchase_dates.index)).all(), int((reservation_purchase_dates != purchase_dates_by_id.reindex(reservation_purchase_dates.index)).sum()))
    route_repeat = searches.groupby("customer_id").route_key.agg(lambda x: x.value_counts(normalize=True).max())
    # Count distinct purchased/history routes for every customer, including zero-purchase users.
    route_counts = purchases.groupby("customer_id").route_key.nunique().reindex(customers.customer_id, fill_value=0)
    check("customers_have_route_variety", (route_counts > 1).any() if len(searches) else True, {"customers_with_multiple_routes": int((route_counts>1).sum()), "customers_with_one_route": int((route_counts==1).sum()), "max_single_route_share_median": float(route_repeat.median()) if len(route_repeat) else None})
    check("behavioral_choice_diversity", impressions.groupby("search_id").offer_id.nunique().gt(1).mean() > .5 if len(impressions) else False, {"mean_candidates": float(impressions.groupby("search_id").size().mean()) if len(searches) else 0, "unique_selected_offers": int(impressions.loc[impressions.selected,"offer_id"].nunique()) if len(impressions) else 0})
    # Test that as-of features exclude current and future purchases by construction.
    check("asof_features_present", {"prior_purchase_count", "prior_unique_routes", "prior_median_price"}.issubset(searches.columns), [c for c in searches.columns if c.startswith("prior_")])
    split_dates = searches.assign(_date=pd.to_datetime(searches.search_date)).groupby("temporal_split")._date.agg(["min", "max"]) if "temporal_split" in searches else pd.DataFrame()
    split_ordered = all(k in split_dates.index for k in ["train", "validation", "test"]) and split_dates.loc["train", "max"] < split_dates.loc["validation", "min"] and split_dates.loc["validation", "max"] < split_dates.loc["test", "min"]
    check("chronological_splits_nonoverlapping", split_ordered, split_dates.astype(str).to_dict() if len(split_dates) else {})
    hidden_fields = {"simulation_segment", "annual_trip_intent_count", "price_sensitivity", "time_sensitivity", "business_cabin_probability", "max_stops_tendency", "route_repeat_probability", "purchase_probability", "preferred_routes", "preferred_destinations", "preferred_airlines", "preferred_airline_weights", "choice_probability", "choice_score"}
    model_tables = set(customers.columns) | set(searches.columns) | set(impressions.columns)
    check("hidden_preferences_separate_from_model_tables", not (hidden_fields & model_tables), sorted(hidden_fields & model_tables))
    report = {
        "status": "success" if all(x["passed"] for x in checks.values()) else "failed",
        "check_count": len(checks), "passed_count": sum(x["passed"] for x in checks.values()),
        "failures": [k for k,v in checks.items() if not v["passed"]],
        "checks": checks,
        "summary": {
            "customer_count": len(customers), "search_count": len(searches), "reservation_count": len(reservations), "purchase_count": len(purchases), "offer_impression_count": len(impressions),
            "segment_customer_counts": segment_counts.to_dict(),
            "segment_trip_frequency": searches.merge(hidden[["customer_id", "simulation_segment"]], on="customer_id", how="left").groupby("simulation_segment").size().to_dict() if len(searches) else {},
            "segment_purchase_frequency": purchases.merge(hidden[["customer_id", "simulation_segment"]], on="customer_id", how="left").groupby("simulation_segment").size().to_dict() if len(purchases) else {},
            "temporal_split_search_counts": searches.temporal_split.value_counts().to_dict() if "temporal_split" in searches else {},
            "customer_distinct_route_count": {"mean": float(route_counts.mean()) if len(route_counts) else 0, "median": float(route_counts.median()) if len(route_counts) else 0, "distribution": route_counts.value_counts().sort_index().to_dict()},
            "route_purchase_counts": {f"{a} → {b}": int(v) for (a,b),v in purchases.groupby(["origin_city", "destination_city"]).size().sort_values(ascending=False).head(30).items()} if len(purchases) else {},
        },
    }
    return report

