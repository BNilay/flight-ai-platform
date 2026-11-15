# Flight Booking extension: routes and assumptions

- 65 unordered pairs / 130 directed routes: 15 source pairs and 50 added pairs.
- The extended CSV retains all source offers and adds synthetic offers only to the 100 added directions. There are no synthetic offers on the 30 source directions.
- Goa is represented by GOI (Dabolim). Distances are approximate great-circle distances from airport coordinates, not flown-track distances.
- Added city pairs are network candidates; direct service is **unverified** and must not be read as an actual schedule.
- High, medium, and low route-density tiers determine unequal synthetic counts. These are simulation assumptions, not real capacity or demand.
- Connection itineraries record transfer airport code(s), leg distances/durations, and layovers. `two_or_more` uses two transfer airports and three flight legs.
- Economy airline shares are normalized from source frequencies among Air_India, Indigo, and SpiceJet. Business uses Air_India; Vistara, GO_FIRST, and AirAsia are retained only in historical source rows because the observation period is unclear. This is not a route-operation claim.
- No travel date is generated. `days_left` is sampled from the source class distribution.
- Fares use a log-price regression fit to source-route great-circle distance, cabin/carrier, stops, and nonlinear seven-day `days_left` groups. Source residuals are bootstrapped within carrier/cabin/stop/day groups with progressively pooled fallbacks for sparse groups. This estimates synthetic offer prices; it does not establish market prices on new routes.
- Flight codes contain `SYN` and may repeat; offer_id is the unique offer key.

## Network table

See `flight_booking_route_manifest.csv` for airport pairs, distance, validation labels, and density tier. `flight_booking_calibration_comparison.csv` and `flight_booking_distribution_comparison.png` summarize source versus synthetic distributions by class, stops, airline, days_left, and distance.

## Limitations

The input has no travel dates, schedule, inventory, or route capacity. The new network and fares are synthetic. Source route prices include route-specific conditions that cannot be observed on unseen directions; model extrapolation uncertainty remains. Airport mappings and great-circle distances are approximate, and Goa is limited to GOI.
