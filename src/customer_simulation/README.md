# FlightAI customer simulation

This package generates synthetic customer profiles and travel/search/purchase histories from `data/processed/flight_booking_extended.csv`. It does not edit the offer source. Profiles, dates, intents, bookings and purchases are simulation assumptions, not observed travelers, actual flight schedules, or market demand.

## Outputs

`data/processed/customer_simulation/` receives prefixed CSV tables: `customers`, `search_sessions`, `offer_impressions`, `reservations`, `purchase_history`, and a separate `simulation_parameters` file. The latter contains the simulation segment, intended trip count, preferred routes and hidden choice parameters for auditing/reporting only; do not use it as model input. Offer impressions deliberately omit hidden choice scores/probabilities. Purchase rows snapshot fare and offer attributes at purchase time, and preserve whether the selected offer belongs to an original or synthetic route. As-of purchase aggregates on searches include only purchases strictly before that search. Search rows also have a date-ordered 70/15/15 train/validation/test label; no calendar date is split across sets.

## Reproducible run

```powershell
python -m src.customer_simulation.generate --customers 100 --seed 42 --label pilot
python -m src.customer_simulation.generate --customers 15000 --seed 42 --label full
```

The second command should be run only after the pilot quality report is successful and reviewed. No customer recommender or ML model is trained by these commands.

## Behavioral assumptions and limits

- Initial shares: business 25%, economic 30%, holiday 30%, premium 15%.
- Annual trip intent counts use overlapping triangular distributions centered around the requested reference ranges (business 5/14/23; economic 0/5/10; holiday 0/3/7; premium 2/8/14), rather than hard segment boundaries.
- Customers have a home city and one to three soft preferred routes. A customer may travel to other destinations; a minority have only one route in their generated history.
- Offer selection is a softmax over fare, duration, cabin, carrier, stops and departure category. Taste shocks and temperature vary by search. The simulator first samples a travel intent and then selects from offers on that directed route and exact `days_left`.
- The simulation calendar is 2025. `flight_date = search_date + days_left`; `purchase_date` is on/after search and strictly before flight. These are invented dates because the source contains no actual dates.
- No inventory, real availability, customer demographics, cancellations or actual booking behavior are observed. Simulated conversion and preferences must not be presented as measured behavior. Routes with synthetic offers remain explicitly identified.

