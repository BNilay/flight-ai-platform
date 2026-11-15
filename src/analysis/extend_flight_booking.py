"""Generate a clearly labeled synthetic extension of the Indian flight offers.

All output is written beside the source tree. The source CSV is opened read-only.
The route network and operating carrier assignments are simulation assumptions,
not a timetable or evidence of actual service on every city pair.
"""
from __future__ import annotations

import hashlib
import json
import math
from pathlib import Path

import numpy as np
import pandas as pd
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

RANDOM_STATE = 42
N_SYNTHETIC = 100_000
ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "data" / "Flight_Booking.csv"
OUT = ROOT / "data" / "processed"
REPORTS = ROOT / "reports"

CITIES = {
    "Delhi": ("DEL", 28.5562, 77.1000), "Mumbai": ("BOM", 19.0896, 72.8656),
    "Bangalore": ("BLR", 13.1986, 77.7066), "Kolkata": ("CCU", 22.6547, 88.4467),
    "Hyderabad": ("HYD", 17.2403, 78.4294), "Chennai": ("MAA", 12.9941, 80.1709),
    "Ahmedabad": ("AMD", 23.0772, 72.6347), "Pune": ("PNQ", 18.5822, 73.9197),
    "Jaipur": ("JAI", 26.8242, 75.8122), "Goa": ("GOI", 15.3808, 73.8314),
    "Kochi": ("COK", 10.1520, 76.4019), "Lucknow": ("LKO", 26.7606, 80.8893),
    "Guwahati": ("GAU", 26.1061, 91.5859), "Bhubaneswar": ("BBI", 20.2444, 85.8178),
    "Srinagar": ("SXR", 33.9871, 74.7742),
}
AIRPORT_NAMES = {
    "DEL":"Indira Gandhi International", "BOM":"Chhatrapati Shivaji Maharaj International",
    "BLR":"Kempegowda International", "CCU":"Netaji Subhas Chandra Bose International",
    "HYD":"Rajiv Gandhi International", "MAA":"Chennai International",
    "AMD":"Sardar Vallabhbhai Patel International", "PNQ":"Pune Airport", "JAI":"Jaipur International",
    "GOI":"Dabolim Airport", "COK":"Cochin International", "LKO":"Chaudhary Charan Singh International",
    "GAU":"Lokpriya Gopinath Bordoloi International", "BBI":"Biju Patnaik International",
    "SXR":"Sheikh ul Alam International",
}
OLD = {"Delhi", "Mumbai", "Bangalore", "Kolkata", "Hyderabad", "Chennai"}
NEW = set(CITIES) - OLD
HUB_EDGES = {
    "Ahmedabad":["Delhi","Mumbai","Bangalore","Hyderabad","Chennai"],
    "Pune":["Delhi","Mumbai","Bangalore","Hyderabad","Chennai"],
    "Jaipur":["Delhi","Mumbai","Bangalore","Hyderabad","Kolkata"],
    "Goa":["Delhi","Mumbai","Bangalore","Hyderabad","Chennai"],
    "Kochi":["Delhi","Mumbai","Bangalore","Hyderabad","Chennai"],
    "Lucknow":["Delhi","Mumbai","Bangalore","Hyderabad","Kolkata"],
    "Guwahati":["Delhi","Mumbai","Bangalore","Kolkata","Hyderabad"],
    "Bhubaneswar":["Delhi","Mumbai","Bangalore","Kolkata","Hyderabad"],
    "Srinagar":["Delhi","Mumbai","Bangalore","Hyderabad","Kolkata"],
}
NEW_EDGES = [("Ahmedabad","Pune"),("Jaipur","Lucknow"),("Goa","Kochi"),
             ("Guwahati","Bhubaneswar"),("Kochi","Bhubaneswar")]
TIME_CATS = ["Early_Morning","Morning","Afternoon","Evening","Night","Late_Night"]
TIME_PROBS = np.array([.22,.24,.16,.21,.16,.01])
STOP_CATS = ["zero","one","two_or_more"]


def haversine(city_a: str, city_b: str) -> float:
    _, lat1, lon1 = CITIES[city_a]; _, lat2, lon2 = CITIES[city_b]
    p1,p2=math.radians(lat1),math.radians(lat2)
    dlat,dlon=math.radians(lat2-lat1),math.radians(lon2-lon1)
    a=math.sin(dlat/2)**2+math.cos(p1)*math.cos(p2)*math.sin(dlon/2)**2
    return 6371*2*math.atan2(math.sqrt(a),math.sqrt(1-a))


def make_routes() -> pd.DataFrame:
    pairs = [(a,b,"existing") for i,a in enumerate(sorted(OLD)) for b in sorted(OLD)[i+1:]]
    for city, hubs in HUB_EDGES.items():
        pairs.extend((city, hub, "added") for hub in hubs)
    pairs.extend((a,b,"added") for a,b in NEW_EDGES)
    assert len(pairs)==65 and sum(k=="existing" for _,_,k in pairs)==15
    rows=[]
    for a,b,kind in pairs:
        for src,dst in ((a,b),(b,a)):
            d=haversine(src,dst); short=d<650
            density=("low" if kind=="added" and (d>1800 or (src in NEW and dst in NEW)) else
                     "high" if kind=="added" and (d<=1000 or src in {"Delhi","Mumbai"} or dst in {"Delhi","Mumbai"}) else
                     "medium" if kind=="added" else "source")
            rows.append({"source_city":src,"destination_city":dst,"source_airport":CITIES[src][0],
                "source_airport_name":AIRPORT_NAMES[CITIES[src][0]],"destination_airport":CITIES[dst][0],
                "destination_airport_name":AIRPORT_NAMES[CITIES[dst][0]],"distance_km":round(d,1),
                "network_tier":kind,"connection_type":"direct_and_connection_options",
                "synthetic_density_tier":density,
                "direct_service_status":"present_in_source" if kind=="existing" else "unverified_simulation_candidate",
                "route_validation":"city_airport_and_distance_checked; schedule_not_verified" if kind=="added" else "route_pair_present_in_source_data",
                "goa_airport_rule":"GOI" if "Goa" in (src,dst) else "not_applicable",
                "suggested_service":"direct_candidate" if short else "direct_candidate_or_hub_connection"})
    return pd.DataFrame(rows)


def weighted_days(rng, source: pd.DataFrame, n: int, cabin: str) -> np.ndarray:
    s=source[source["class"]==cabin]["days_left"].astype(int).to_numpy()
    return rng.choice(s,size=n,replace=True)


DAY_BINS = [0,7,14,21,28,35,42,49]
DAY_LABELS = ["1-7","8-14","15-21","22-28","29-35","36-42","43-49"]
RESIDUAL_KEYS = ["class","airline","stops","days_bin"]


def add_day_bins(frame: pd.DataFrame) -> pd.DataFrame:
    out=frame.copy()
    out["days_bin"]=pd.cut(out.days_left,bins=DAY_BINS,labels=DAY_LABELS,include_lowest=True).astype(str)
    return out


def fare_design(frame: pd.DataFrame, columns: list[str] | None=None) -> pd.DataFrame:
    """Feature matrix for a data-fitted log-fare model with nonlinear day bins."""
    x=pd.DataFrame(index=frame.index)
    x["intercept"]=1.0
    x["intercept"]=1.0
    distance=np.maximum(frame.route_distance_km.to_numpy(dtype=float),1.)
    is_business=frame["class"].eq("Business").to_numpy(dtype=float)
    x["log_distance"]=np.log(distance)
    x["business_distance_interaction"]=np.log(distance)*is_business
    categories=pd.DataFrame({
        "airline_class":frame.airline.astype(str)+"|"+frame["class"].astype(str),
        "stops_class":frame.stops.astype(str)+"|"+frame["class"].astype(str),
        "days_class":frame.days_bin.astype(str)+"|"+frame["class"].astype(str),
    },index=frame.index)
    # Keep the full fixed set of source categories: drop_first=True would pick
    # a different omitted reference when a synthetic batch lacks source levels.
    dummies=pd.get_dummies(categories,drop_first=False,dtype=float)
    x=pd.concat([x,dummies],axis=1)
    if columns is not None:
        x=x.reindex(columns=columns,fill_value=0.0)
    return x.astype(float)


def fit_fare_calibrator(source: pd.DataFrame, routes: pd.DataFrame) -> dict:
    """Learn price-distance, cabin, carrier, stops, and lead-time effects from source rows."""
    distances=routes.set_index(["source_city","destination_city"]).distance_km
    train=source.copy()
    train["route_distance_km"]=[float(distances.loc[(a,b)]) for a,b in zip(train.source_city,train.destination_city)]
    train=add_day_bins(train)
    x=fare_design(train); y=np.log(train.price.to_numpy(dtype=float))
    coefficients,_,_,_=np.linalg.lstsq(x.to_numpy(dtype=float),y,rcond=None)
    residual=y-x.to_numpy(dtype=float)@coefficients
    train["log_residual"]=residual
    pools={}
    for size,keys in ((4,RESIDUAL_KEYS),(3,["class","airline","stops"]),(2,["class","stops"]),(1,["class"])):
        for group,rows in train.groupby(keys,observed=True,sort=False):
            key=group if isinstance(group,tuple) else (group,)
            arr=rows.log_residual.to_numpy(dtype=float)
            if len(arr)>=60:
                pools[(size,)+key]=arr-arr.mean()
    return {"columns":list(x.columns),"coefficients":coefficients,"residual_pools":pools,
            "distance_slope_economy":float(coefficients[list(x.columns).index("log_distance")]),
            "distance_slope_business":float(coefficients[list(x.columns).index("log_distance")]+
                coefficients[list(x.columns).index("business_distance_interaction")]),
            "training_rows":len(train),"training_log_rmse":float(np.sqrt(np.mean(residual**2)))}


def predict_fares(rng: np.random.Generator, offers: pd.DataFrame, model: dict) -> np.ndarray:
    frame=add_day_bins(offers)
    x=fare_design(frame,model["columns"])
    log_prediction=x.to_numpy(dtype=float)@model["coefficients"]
    grouped=frame.groupby(RESIDUAL_KEYS,observed=True,sort=False).indices
    noise=np.empty(len(frame),dtype=float)
    pools=model["residual_pools"]
    fallback_groups=[RESIDUAL_KEYS,["class","airline","stops"],["class","stops"],["class"]]
    for group,positions in grouped.items():
        key=group if isinstance(group,tuple) else (group,)
        selected=None
        row=frame.iloc[int(positions[0])]
        for keys in fallback_groups:
            candidate=pools.get((len(keys),)+tuple(row[col] for col in keys))
            if candidate is not None:
                selected=candidate; break
        if selected is None:
            raise ValueError(f"No residual pool available for fare group {key}")
        noise[positions]=rng.choice(selected,size=len(positions),replace=True)
    # Residual bootstrap carries source variability; the independent small
    # multiplicative component prevents offers in a route/cabin cell collapsing
    # to repeated fitted values.
    noise+=rng.normal(0,.035,size=len(frame))
    return np.maximum(1,np.rint(np.exp(log_prediction+noise))).astype("int64")


def choose_carrier(rng, cabin: str, src: str, dst: str) -> str:
    # Period-agnostic simulated market: avoid presenting legacy Vistara/GO FIRST
    # or AirAsia brands as current service; no schedule is claimed.
    choices=( ["Air_India","Indigo","SpiceJet"] if cabin=="Economy" else ["Air_India"] )
    probs=([.34,.52,.14] if cabin=="Economy" else [1.0])
    if src in {"Delhi","Mumbai"} or dst in {"Delhi","Mumbai"}:
        probs=([.40,.48,.12] if cabin=="Economy" else [1.0])
    return str(rng.choice(choices,p=probs))


def build_sample(source: pd.DataFrame, routes: pd.DataFrame, n: int, seed: int, fare_model: dict) -> pd.DataFrame:
    rng=np.random.default_rng(seed)
    days_pools={c:source.loc[source["class"]==c,"days_left"].astype(int).to_numpy() for c in ("Economy","Business")}
    duration_pools={(c,s):source.loc[(source["class"]==c)&(source.stops==s),"duration"].to_numpy(dtype=float)
                    for c in ("Economy","Business") for s in ("one","two_or_more")}
    # The historical frequencies among the carrier set eligible for simulation
    # set Economy market shares. Business simulation uses Air India, the current
    # full-service successor context; Vistara remains only in historical source.
    econ_airlines=["Air_India","Indigo","SpiceJet"]
    econ_counts=source.loc[(source["class"]=="Economy")&source.airline.isin(econ_airlines)].airline.value_counts()
    econ_probs=np.array([econ_counts.get(a,0) for a in econ_airlines],dtype=float); econ_probs/=econ_probs.sum()
    # Unequal counts are explicitly a synthetic network-density assumption.
    tier_weights={"high":2.2,"medium":1.35,"low":.65}
    w=np.array([tier_weights[r.synthetic_density_tier] for r in routes.itertuples()])
    counts=np.floor(n*w/w.sum()).astype(int); counts[:n-counts.sum()]+=1
    pieces=[]; offer_seq=1
    for route,count in zip(routes.itertuples(index=False),counts):
        if count==0: continue
        src,dst=route.source_city,route.destination_city; dist=route.distance_km
        # Short routes favor nonstop; long / lower-density links include
        # connection itineraries through an airport common to the candidate graph.
        pzero=float(np.clip(.42-dist/7000,.10,.36))
        pone=float(np.clip(.73-dist/18000,.46,.68))
        p_two=max(.035,1-pzero-pone)
        stop_probs=np.array([pzero,pone,p_two],dtype=float); stop_probs/=stop_probs.sum()
        stops=rng.choice(STOP_CATS,size=count,p=stop_probs)
        cabins=rng.choice(["Economy","Business"],size=count,p=[206666/300153,93487/300153])
        airlines=np.empty(count,dtype=object)
        for cab, opts, probs in (("Economy",econ_airlines,econ_probs),
                                 ("Business",["Air_India"],[1.0])):
            ix=np.where(cabins==cab)[0]
            if len(ix): airlines[ix]=rng.choice(opts,size=len(ix),p=probs)
        days=np.empty(count,dtype=int)
        for cab in ("Economy","Business"):
            ix=np.where(cabins==cab)[0]
            if len(ix): days[ix]=rng.choice(days_pools[cab],size=len(ix),replace=True)
        # Vectorized per-route timing keeps the 100k offer run practical.
        iszero=stops=="zero"; isone=stops=="one"; istwo=stops=="two_or_more"; nconn=int((~iszero).sum())
        leg1=np.full(count,np.nan); leg2=np.full(count,np.nan); leg3=np.full(count,np.nan)
        leg1d=np.full(count,np.nan); leg2d=np.full(count,np.nan); leg3d=np.full(count,np.nan)
        wait1=np.zeros(count); wait2=np.zeros(count); wait=np.zeros(count); transit_codes=np.full(count,"",dtype=object)
        duration=np.maximum(.55,dist/720+.42+rng.normal(0,.12,size=count))
        leg1[iszero]=duration[iszero]; leg1d[iszero]=dist
        if nconn:
            candidates=[x for x in CITIES if x not in (src,dst) and
                        haversine(src,x)<dist*1.35+2500 and haversine(x,dst)<dist*1.35+2500]
            candidates=candidates or ["Delhi","Mumbai","Bangalore"]
            transit=rng.choice(candidates,size=nconn)
            conn_idx=np.where(~iszero)[0]
            one_mask=stops[conn_idx]=="one"
            two_mask=~one_mask
            d1=np.array([haversine(src,x) for x in transit]); d2=np.array([haversine(x,dst) for x in transit])
            leg1[conn_idx]=np.maximum(.55,d1/720+.42+rng.normal(0,.10,size=nconn)); leg1d[conn_idx]=d1
            w1=np.empty(nconn); w1[one_mask]=rng.triangular(1.0,2.2,5.0,size=int(one_mask.sum()))
            w1[two_mask]=rng.uniform(1.0,3.0,size=int(two_mask.sum()))
            if two_mask.any():
                conn_two=conn_idx[two_mask]; first=transit[two_mask]
                options=np.array(candidates,dtype=object)
                second=[]
                for first_stop in first:
                    allowed=options[options!=first_stop]
                    second.append(str(rng.choice(allowed)))
                second=np.asarray(second,dtype=object)
                a=np.array([haversine(src,x) for x in first]); b=np.array([haversine(x,y) for x,y in zip(first,second)])
                c=np.array([haversine(y,dst) for y in second])
                leg2[conn_two]=np.maximum(.50,b/720+.35+rng.normal(0,.10,size=len(second))); leg2d[conn_two]=b
                leg3[conn_two]=np.maximum(.50,c/720+.42+rng.normal(0,.10,size=len(second))); leg3d[conn_two]=c
                w2=rng.uniform(1.0,3.0,size=len(second)); wait1[conn_two]=w1[two_mask]; wait2[conn_two]=w2
                transit_codes[conn_two]=[f"{CITIES[x][0]}|{CITIES[y][0]}" for x,y in zip(first,second)]
                duration[conn_two]=leg1[conn_two]+leg2[conn_two]+leg3[conn_two]+wait1[conn_two]+wait2[conn_two]
            one_idx=conn_idx[one_mask]
            leg2[one_idx]=np.maximum(.55,d2[one_mask]/720+.42+rng.normal(0,.10,size=len(one_idx)))
            leg2d[one_idx]=d2[one_mask]; wait1[one_idx]=w1[one_mask]
            wait[one_idx]=wait1[one_idx]
            duration[one_idx]=leg1[one_idx]+leg2[one_idx]+wait1[one_idx]
            transit_codes[one_idx]=[CITIES[x][0] for x in transit[one_mask]]
            wait[conn_idx[two_mask]]=wait1[conn_idx[two_mask]]+wait2[conn_idx[two_mask]]
        # Calibrate connection dwell time to source class/stop duration behavior.
        # Flight legs remain distance-based; the difference is represented as one
        # or two positive layovers, never as unexplained extra flight time.
        for cab in ("Economy","Business"):
            for stop_kind in ("one","two_or_more"):
                ix=np.where((cabins==cab)&(stops==stop_kind))[0]
                if not len(ix): continue
                target=rng.choice(duration_pools[(cab,stop_kind)],size=len(ix),replace=True)
                target=np.clip(target,0.5,30.0)
                if stop_kind=="one":
                    wait1[ix]=np.maximum(1.0,target-(leg1[ix]+leg2[ix]))
                    wait[ix]=wait1[ix]
                    duration[ix]=leg1[ix]+leg2[ix]+wait1[ix]
                else:
                    flight_time=leg1[ix]+leg2[ix]+leg3[ix]
                    total_wait=np.maximum(2.0,target-(flight_time))
                    fraction=rng.uniform(.25,.75,size=len(ix))
                    wait1[ix]=np.maximum(1.0,total_wait*fraction)
                    wait2[ix]=np.maximum(1.0,total_wait-wait1[ix])
                    wait[ix]=wait1[ix]+wait2[ix]
                    duration[ix]=flight_time+wait[ix]
        durations=np.round(duration,2); leg1s=np.round(leg1,2); leg2s=np.round(leg2,2); layovers=np.round(wait,2)
        dep=rng.choice(TIME_CATS,size=count,p=TIME_PROBS)
        # Preserve categories; arrival category is sampled from observed source distribution.
        arrvals=source.arrival_time.value_counts(normalize=True).reindex(TIME_CATS,fill_value=0).to_numpy()
        arr=rng.choice(TIME_CATS,size=count,p=arrvals/arrvals.sum())
        flights=[]
        for carrier in airlines:
            prefix={"Air_India":"AI","Indigo":"6E","SpiceJet":"SG"}[carrier]
            flights.append(f"{prefix}-SYN-{rng.integers(1000,9999)}")
        part=pd.DataFrame({"airline":airlines,"flight":flights,"source_city":src,"departure_time":dep,
            "stops":stops,"arrival_time":arr,"destination_city":dst,"class":cabins,
            "duration":np.round(durations,2),"days_left":days,
            "data_source":"synthetic","offer_id":[f"SYN-{offer_seq+k:08d}" for k in range(count)],
            "route_distance_km":round(dist,1),"synthetic_density_tier":route.synthetic_density_tier,"transit_airport":transit_codes,
            "leg1_duration_hours":np.round(leg1,2),"leg2_duration_hours":np.round(leg2,2),"leg3_duration_hours":np.round(leg3,2),
            "leg1_distance_km":np.round(leg1d,1),"leg2_distance_km":np.round(leg2d,1),"leg3_distance_km":np.round(leg3d,1),
            "layover1_hours":np.round(wait1,2),"layover2_hours":np.round(wait2,2),"layover_hours":np.round(wait,2),
            "flight_code_status":"synthetic_code"})
        part["price"]=predict_fares(rng,part,fare_model)
        offer_seq+=count; pieces.append(part)
    return pd.concat(pieces,ignore_index=True)


def audit(source: pd.DataFrame, synthetic: pd.DataFrame, routes: pd.DataFrame, checksum: str,
          expected_synthetic: int, model: dict) -> dict:
    checks={}
    checks["source_row_count"]=(len(source)==300153,len(source))
    checks["source_index_is_row_ordinal"]=(np.array_equal(source["Unnamed: 0"].to_numpy(),np.arange(len(source))),True)
    checks["source_checksum_recorded"]=(bool(checksum),checksum)
    checks["synthetic_count"]=(len(synthetic)==expected_synthetic,len(synthetic))
    checks["cities_15"]=(len(set(source.source_city)|set(source.destination_city)|set(synthetic.source_city)|set(synthetic.destination_city))==15,15)
    expected_routes=routes.loc[routes.network_tier.eq("added"),["source_city","destination_city"]]
    actual_routes=synthetic[["source_city","destination_city"]].drop_duplicates()
    checks["full_network_130_directions"]=(len(routes)==130 and routes[["source_city","destination_city"]].drop_duplicates().shape[0]==130,len(routes))
    checks["synthetic_only_on_100_added_directions"]=(len(expected_routes)==100 and set(map(tuple,expected_routes.to_numpy()))==set(map(tuple,actual_routes.to_numpy())),len(actual_routes))
    checks["no_synthetic_offers_on_original_routes"]=(int((synthetic.source_city.isin(OLD)&synthetic.destination_city.isin(OLD)).sum())==0,
        int((synthetic.source_city.isin(OLD)&synthetic.destination_city.isin(OLD)).sum()))
    checks["distinct_city_ends"]=(bool((synthetic.source_city!=synthetic.destination_city).all()),int((synthetic.source_city==synthetic.destination_city).sum()))
    checks["positive_prices"]=(bool((synthetic.price>0).all()),int((synthetic.price<=0).sum()))
    checks["duration_range_0_5_to_30"]=(bool(synthetic.duration.between(.5,30).all()),[float(synthetic.duration.min()),float(synthetic.duration.max())])
    checks["days_left_1_49"]=(bool(synthetic.days_left.between(1,49).all()),[int(synthetic.days_left.min()),int(synthetic.days_left.max())])
    checks["valid_stops"]=(bool(synthetic.stops.isin(STOP_CATS).all()),synthetic.stops.value_counts().to_dict())
    checks["valid_classes"]=(bool(synthetic["class"].isin(["Economy","Business"]).all()),synthetic["class"].value_counts().to_dict())
    checks["time_categories"]=(bool(synthetic.departure_time.isin(TIME_CATS).all() and synthetic.arrival_time.isin(TIME_CATS).all()),True)
    checks["unique_offer_ids"]=(synthetic.offer_id.is_unique,int(synthetic.offer_id.duplicated().sum()))
    checks["synthetic_offer_id_namespace"]=(bool(synthetic.offer_id.str.startswith("SYN-").all()),int(synthetic.offer_id.nunique()))
    checks["synthetic_source_flag"]=(bool(synthetic.data_source.eq("synthetic").all()),synthetic.data_source.unique().tolist())
    checks["flight_codes_reusable"]=(synthetic.flight.duplicated().any(),int(synthetic.flight.nunique()))
    stopmask=synthetic.stops.ne("zero")
    checks["nonstop_has_no_transit"]=(bool(synthetic.loc[~stopmask,"transit_airport"].eq("").all()),int((~stopmask).sum()))
    checks["connecting_has_transit_and_legs"]=(bool(synthetic.loc[stopmask,"transit_airport"].ne("").all() and synthetic.loc[stopmask,"leg1_duration_hours"].notna().all() and synthetic.loc[stopmask,"leg2_duration_hours"].notna().all()),int(stopmask.sum()))
    twoplus=synthetic[synthetic.stops.eq("two_or_more")]
    checks["two_or_more_has_two_transit_airports_and_three_legs"]=(bool(
        twoplus.transit_airport.str.count("\\|").eq(1).all() and twoplus.leg3_duration_hours.notna().all()),int(len(twoplus)))
    expected=(synthetic.leg1_duration_hours.fillna(0)+synthetic.leg2_duration_hours.fillna(0)+
              synthetic.leg3_duration_hours.fillna(0)+synthetic.layover1_hours.fillna(0)+synthetic.layover2_hours.fillna(0))
    checks["leg_and_layover_sum_consistent"]=(bool(np.allclose(synthetic.duration,expected,atol=.026)),True)
    distance_sum=(synthetic.leg1_distance_km.fillna(0)+synthetic.leg2_distance_km.fillna(0)+synthetic.leg3_distance_km.fillna(0))
    conn=synthetic.stops.ne("zero")
    checks["leg_distance_not_shorter_than_route"]=(bool((distance_sum[conn]>=synthetic.loc[conn,"route_distance_km"]*.94).all()),
        float((distance_sum[conn]/synthetic.loc[conn,"route_distance_km"]).min()))
    carrier_mix={f"{a}|{c}":int(v) for (a,c),v in synthetic.groupby(["airline","class"]).size().items()}
    checks["carrier_cabin_compatibility"]=(bool(not ((synthetic.airline!="Air_India") & (synthetic["class"]=="Business")).any()),carrier_mix)
    source_combinations=set(zip(source.airline,source["class"]))
    synthetic_combinations=set(zip(synthetic.airline,synthetic["class"]))
    checks["carrier_class_exists_in_source"]=(synthetic_combinations.issubset(source_combinations),sorted(f"{a}|{c}" for a,c in synthetic_combinations))
    prefix_map={"Air_India":"AI","Indigo":"6E","SpiceJet":"SG"}
    code_ok=synthetic.flight.str.split("-",n=1).str[0].eq(synthetic.airline.map(prefix_map)) & synthetic.flight.str.contains("-SYN-")
    checks["synthetic_flight_code_matches_carrier"]=(bool(code_ok.all()),int((~code_ok).sum()))
    expected_econ=source.loc[(source["class"]=="Economy")&source.airline.isin(["Air_India","Indigo","SpiceJet"])].airline.value_counts(normalize=True)
    observed_econ=synthetic.loc[synthetic["class"]=="Economy"].airline.value_counts(normalize=True)
    mix_delta=max(abs(observed_econ.get(a,0)-expected_econ.get(a,0)) for a in ["Air_India","Indigo","SpiceJet"])
    checks["economy_carrier_mix_matches_eligible_source_share"]=(mix_delta<.01,float(mix_delta))
    route_counts=synthetic.groupby(["source_city","destination_city"]).size()
    checks["all_new_routes_have_offers"]=(len(route_counts)==100 and bool((route_counts>0).all()),int(route_counts.min()))
    checks["unequal_route_density_allocation"]=(bool(route_counts.max()>route_counts.min()),[int(route_counts.min()),int(route_counts.max())])
    diversity=synthetic.groupby(["source_city","destination_city","class"]).price.nunique()
    checks["route_cabin_price_diversity"]=(bool((diversity>=min(20,max(3,expected_synthetic//10000))).all()),int(diversity.min()))
    checks["class_fare_separation_plausible"]=(bool(synthetic.groupby("class").price.median()["Business"]>synthetic.groupby("class").price.median()["Economy"]*2),synthetic.groupby("class").price.median().to_dict())
    checks["distance_model_fitted_from_source"]=(bool(np.isfinite(model["distance_slope_economy"]) and np.isfinite(model["distance_slope_business"])),
        {"economy_log_distance_slope":model["distance_slope_economy"],"business_log_distance_slope":model["distance_slope_business"],"training_rows":model["training_rows"]})
    expected_airports={city:CITIES[city][0] for city in CITIES}
    airport_ok=all(row.source_airport==expected_airports[row.source_city] and row.destination_airport==expected_airports[row.destination_city]
                   for row in routes.itertuples())
    checks["route_city_airport_mapping"]=(bool(airport_ok),int(routes.shape[0]))
    checks["economy_last_week_pricing_rises"]=(bool(synthetic.loc[synthetic["class"].eq("Economy")&synthetic.days_left.le(7),"price"].median()>
        synthetic.loc[synthetic["class"].eq("Economy")&synthetic.days_left.ge(43),"price"].median()),
        {"days_1_7":float(synthetic.loc[synthetic["class"].eq("Economy")&synthetic.days_left.le(7),"price"].median()),
         "days_43_49":float(synthetic.loc[synthetic["class"].eq("Economy")&synthetic.days_left.ge(43),"price"].median())})
    return {k:{"passed":bool(v[0]),"observed":v[1]} for k,v in checks.items()}


def save_comparisons(source: pd.DataFrame, synthetic: pd.DataFrame, routes: pd.DataFrame) -> None:
    REPORTS.mkdir(parents=True,exist_ok=True)
    distance_map=routes.set_index(["source_city","destination_city"]).distance_km
    original=source.copy()
    original["route_distance_km"]=[float(distance_map.loc[(a,b)]) for a,b in zip(original.source_city,original.destination_city)]
    original=add_day_bins(original); generated=add_day_bins(synthetic)
    distance_bins=[0,500,1000,1500,2000,2500,3500,5000]
    distance_labels=["0-500","501-1000","1001-1500","1501-2000","2001-2500","2501-3500","3501+"]
    for frame in (original,generated):
        frame["distance_bin"]=pd.cut(frame.route_distance_km,bins=distance_bins,labels=distance_labels,include_lowest=True)
    summary=[]
    def add_group(kind,keys):
        for group_key,group in original.groupby(keys,observed=True,sort=False):
            key=group_key if isinstance(group_key,tuple) else (group_key,)
            match=generated
            for col,val in zip(keys,key): match=match[match[col].astype(str)==str(val)]
            summary.append({"group_type":kind,"group":"|".join(map(str,key)),"source_n":len(group),"synthetic_n":len(match),
                "source_price_median":float(group.price.median()),"synthetic_price_median":float(match.price.median()) if len(match) else np.nan,
                "source_price_q10":float(group.price.quantile(.1)),"synthetic_price_q10":float(match.price.quantile(.1)) if len(match) else np.nan,
                "source_price_q90":float(group.price.quantile(.9)),"synthetic_price_q90":float(match.price.quantile(.9)) if len(match) else np.nan,
                "source_duration_median":float(group.duration.median()),"synthetic_duration_median":float(match.duration.median()) if len(match) else np.nan,
                "source_distance_median_km":float(group.route_distance_km.median()),"synthetic_distance_median_km":float(match.route_distance_km.median()) if len(match) else np.nan})
    add_group("class",["class"]); add_group("stops",["stops"]); add_group("airline",["airline"])
    add_group("class_airline",["class","airline"]); add_group("class_stops",["class","stops"])
    add_group("class_stops_airline",["class","stops","airline"]); add_group("class_days_left_bin",["class","days_bin"])
    add_group("class_distance_bin",["class","distance_bin"])
    pd.DataFrame(summary).to_csv(REPORTS/"flight_booking_calibration_comparison.csv",index=False)
    overall=[]
    for label,frame in (("original_source_routes",original),("synthetic_added_routes",generated)):
        overall.append({"route_domain":label,"offers":len(frame),"price_median_inr":float(frame.price.median()),
            "price_mean_inr":float(frame.price.mean()),"duration_median_hours":float(frame.duration.median()),
            "duration_mean_hours":float(frame.duration.mean()),"route_distance_median_km":float(frame.route_distance_km.median()),
            "economy_share":float(frame["class"].eq("Economy").mean()),"business_share":float(frame["class"].eq("Business").mean()),
            **{f"stops_{stop}_share":float(frame.stops.eq(stop).mean()) for stop in STOP_CATS}})
    pd.DataFrame(overall).to_csv(REPORTS/"flight_booking_distribution_summary.csv",index=False)

    fig,axs=plt.subplots(4,2,figsize=(14,17)); axs=axs.ravel()
    for label,df in (("Original 30 routes",original),("Synthetic 100 new directions",generated)):
        axs[0].hist(np.log10(df.price.clip(lower=1)),bins=50,density=True,histtype="step",label=label)
        axs[1].hist(df.duration,bins=50,density=True,histtype="step",label=label)
        axs[6].hist(df.route_distance_km,bins=np.arange(0,5001,250),density=True,histtype="step",label=label)
    axs[0].set_title("Price distribution (log10 INR)"); axs[1].set_title("Duration (hours)")
    axs[6].set_title("Route distance distribution (km)")
    for ax,key,labels in ((axs[2],"class",["Economy","Business"]),(axs[3],"stops",STOP_CATS)):
        width=.36; x=np.arange(len(labels))
        for offset,(name,df) in enumerate((("Original",original),("Synthetic",generated))):
            shares=df[key].value_counts(normalize=True).reindex(labels,fill_value=0)
            ax.bar(x+(offset-.5)*width,shares.values,width=width,label=name)
        ax.set_xticks(x,labels); ax.set_title(f"{key} share")
    carrier_order=sorted(set(original.airline)|set(generated.airline)); x=np.arange(len(carrier_order)); width=.36
    for offset,(name,df) in enumerate((("Original",original),("Synthetic",generated))):
        shares=df.airline.value_counts(normalize=True).reindex(carrier_order,fill_value=0)
        axs[4].bar(x+(offset-.5)*width,shares.values,width=width,label=name)
    axs[4].set_xticks(x,carrier_order,rotation=35,ha="right"); axs[4].set_title("Airline share")
    for name,df in (("Original",original),("Synthetic",generated)):
        line=df[df["class"].eq("Economy")].groupby("days_bin",observed=True).price.median()
        axs[5].plot(line.index.astype(str),line.values,marker="o",label=f"{name} Economy")
        line=df[df["class"].eq("Business")].groupby("days_bin",observed=True).price.median()
        axs[7].plot(line.index.astype(str),line.values,marker="o",label=f"{name} Business")
    axs[5].set_title("Economy median fare by days_left"); axs[7].set_title("Business median fare by days_left")
    for ax in axs:
        ax.grid(alpha=.2); ax.legend(fontsize=8)
    fig.suptitle("Source vs synthetic: new routes have no route-level source comparator")
    fig.tight_layout(); fig.savefig(REPORTS/"flight_booking_distribution_comparison.png",dpi=150); plt.close(fig)


def run(pilot_only: bool=False) -> dict:
    OUT.mkdir(parents=True,exist_ok=True); REPORTS.mkdir(parents=True,exist_ok=True)
    checksum=hashlib.sha256(SOURCE.read_bytes()).hexdigest()
    source=pd.read_csv(SOURCE)
    original_columns=source.columns.tolist()
    routes=make_routes()
    added_routes=routes.loc[routes.network_tier.eq("added")].reset_index(drop=True)
    existing_routes=routes.loc[routes.network_tier.eq("existing")].reset_index(drop=True)
    fare_model=fit_fare_calibrator(source,existing_routes)
    source["data_source"]="original"
    source["offer_id"]="ORG-"+source["Unnamed: 0"].astype(str).str.zfill(8)
    distance_map=routes.set_index(["source_city","destination_city"]).distance_km
    source_pairs=pd.MultiIndex.from_arrays([source.source_city,source.destination_city])
    source["route_distance_km"]=distance_map.reindex(source_pairs).to_numpy(dtype=float)
    source["synthetic_density_tier"]="source"; source["transit_airport"]=""
    for col in ["leg1_duration_hours","leg2_duration_hours","leg3_duration_hours","leg1_distance_km","leg2_distance_km","leg3_distance_km","layover1_hours","layover2_hours","layover_hours"]:
        source[col]=np.nan
    source["flight_code_status"]="source_code"
    routes.to_csv(REPORTS/"flight_booking_route_manifest.csv",index=False)
    (REPORTS/"flight_booking_route_assumptions.md").write_text(route_document(routes),encoding="utf-8")
    if pilot_only:
        pilot=build_sample(pd.read_csv(SOURCE),added_routes,1300,RANDOM_STATE,fare_model)
        check=audit(pd.read_csv(SOURCE),pilot,routes,checksum,1300,fare_model)
        # Pilot spans all new directions with small per-route cell counts.
        check["route_cabin_price_diversity"]["passed"]=bool(pilot.groupby("class").price.nunique().min()>10)
        check["economy_carrier_mix_matches_eligible_source_share"]["passed"]=check["economy_carrier_mix_matches_eligible_source_share"]["observed"]<.06
        failed=[k for k,v in check.items() if not v["passed"]]
        return {"pilot_rows":len(pilot),"checks":check,"failed":failed,"routes":routes,
                "fare_model":{"distance_slope_economy":fare_model["distance_slope_economy"],
                    "distance_slope_business":fare_model["distance_slope_business"],"training_log_rmse":fare_model["training_log_rmse"]}}
    synthetic=build_sample(pd.read_csv(SOURCE),added_routes,N_SYNTHETIC,RANDOM_STATE,fare_model)
    check=audit(pd.read_csv(SOURCE),synthetic,routes,checksum,N_SYNTHETIC,fare_model)
    failed=[k for k,v in check.items() if not v["passed"]]
    if failed:
        result={"status":"failed_checks_no_final_csv_written","failed":failed,"checks":check}
        (REPORTS/"flight_booking_quality_report.json").write_text(json.dumps(result,indent=2,default=str),encoding="utf-8")
        return result
    combined=pd.concat([source,synthetic],ignore_index=True,sort=False)
    target=OUT/"flight_booking_extended.csv"
    combined.to_csv(target,index=False)
    checksum_after=hashlib.sha256(SOURCE.read_bytes()).hexdigest()
    check["source_unchanged"]={"passed":checksum==checksum_after,"observed":checksum_after}
    check["source_rows_preserved_exactly"]={"passed":len(combined)-len(synthetic)==len(source),"observed":len(combined)-len(synthetic)}
    original_cols=pd.read_csv(SOURCE,nrows=1).columns.tolist()
    persisted_original=pd.read_csv(target,nrows=len(source),usecols=original_cols)
    source_values=pd.read_csv(SOURCE,usecols=original_cols)
    try:
        pd.testing.assert_frame_equal(persisted_original,source_values,check_dtype=False,check_exact=False,rtol=1e-12,atol=1e-12)
        values_match=True
    except AssertionError:
        values_match=False
    check["source_values_preserved_exactly"]={"passed":values_match,"observed":"first 300153 rows compared across all 12 source columns"}
    save_comparisons(pd.read_csv(SOURCE),synthetic,routes)
    result={"status":"success" if all(v["passed"] for v in check.values()) else "failed_post_write_check",
        "source_rows":len(source),"synthetic_rows":len(synthetic),"total_rows":len(combined),"city_count":15,
        "directed_route_count":len(routes),"new_directed_routes":int((routes.network_tier=="added").sum()),
        "source_sha256_before":checksum,"source_sha256_after":checksum_after,"checks":check,
        "fare_model":{"distance_slope_economy":fare_model["distance_slope_economy"],"distance_slope_business":fare_model["distance_slope_business"],"training_log_rmse":fare_model["training_log_rmse"]},
        "outputs":[str(target),str(REPORTS/"flight_booking_quality_report.json"),str(REPORTS/"flight_booking_route_manifest.csv"),str(REPORTS/"flight_booking_route_assumptions.md"),str(REPORTS/"flight_booking_distribution_comparison.png"),str(REPORTS/"flight_booking_calibration_comparison.csv"),str(REPORTS/"flight_booking_distribution_summary.csv")]}
    (REPORTS/"flight_booking_quality_report.json").write_text(json.dumps(result,indent=2,default=str),encoding="utf-8")
    return result


def route_document(routes: pd.DataFrame) -> str:
    return """# Flight Booking extension: routes and assumptions\n\n""" + \
      f"- 65 unordered pairs / 130 directed routes: 15 source pairs and 50 added pairs.\n- The extended CSV retains all source offers and adds synthetic offers only to the 100 added directions. There are no synthetic offers on the 30 source directions.\n- Goa is represented by GOI (Dabolim). Distances are approximate great-circle distances from airport coordinates, not flown-track distances.\n- Added city pairs are network candidates; direct service is **unverified** and must not be read as an actual schedule.\n- High, medium, and low route-density tiers determine unequal synthetic counts. These are simulation assumptions, not real capacity or demand.\n- Connection itineraries record transfer airport code(s), leg distances/durations, and layovers. `two_or_more` uses two transfer airports and three flight legs.\n- Economy airline shares are normalized from source frequencies among Air_India, Indigo, and SpiceJet. Business uses Air_India; Vistara, GO_FIRST, and AirAsia are retained only in historical source rows because the observation period is unclear. This is not a route-operation claim.\n- No travel date is generated. `days_left` is sampled from the source class distribution.\n- Fares use a log-price regression fit to source-route great-circle distance, cabin/carrier, stops, and nonlinear seven-day `days_left` groups. Source residuals are bootstrapped within carrier/cabin/stop/day groups with progressively pooled fallbacks for sparse groups. This estimates synthetic offer prices; it does not establish market prices on new routes.\n- Flight codes contain `SYN` and may repeat; offer_id is the unique offer key.\n\n## Network table\n\nSee `flight_booking_route_manifest.csv` for airport pairs, distance, validation labels, and density tier. `flight_booking_calibration_comparison.csv` and `flight_booking_distribution_comparison.png` summarize source versus synthetic distributions by class, stops, airline, days_left, and distance.\n\n## Limitations\n\nThe input has no travel dates, schedule, inventory, or route capacity. The new network and fares are synthetic. Source route prices include route-specific conditions that cannot be observed on unseen directions; model extrapolation uncertainty remains. Airport mappings and great-circle distances are approximate, and Goa is limited to GOI.\n"""


if __name__=="__main__":
    print(json.dumps(run(),indent=2,default=str))
