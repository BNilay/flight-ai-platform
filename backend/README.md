# FlightAI backend

Requires the .NET 10 SDK. From the repository root:

```sh
dotnet build FlightAI.sln
dotnet run --project backend/FlightAI.API
```

In the Development environment, open `http://localhost:5224/swagger` to explore and try the API. For `GET /api/flights`, enter `origin`, `destination`, and a `date` between tomorrow and 49 days ahead (Istanbul time). Optional `sort` values are `price`, `duration`, and `personalized`; `page` starts at 1. Personalized sorting requires login, ranks all eligible offers before pagination, and returns `ordering: price_fallback` for users without history. The ranking score is not a purchase probability. The Swagger interface and OpenAPI document are disabled outside Development.

Apply migrations before testing authentication: `dotnet ef database update --project backend/FlightAI.DataAccess --startup-project backend/FlightAI.API`. In Swagger, call `GET /api/auth/csrf`, copy its token to the `X-CSRF-TOKEN` header of register or login, and keep the same browser session. After login, obtain a fresh token before calling logout. `GET /api/auth/me` returns the signed-in user. Registration requires first name, last name, telephone, unique email, and a password of at least eight characters containing uppercase, lowercase and a digit; email and phone confirmation are not implemented. Do not use real passwords for local tests. Cookie deployment, cross-origin policy, HTTPS and persistent data-protection keys must be configured for the eventual hosting setup.

The application uses PostgreSQL. Create a local database named `flightai` and configure a complete connection string securely for development, for example through .NET user secrets (do not commit passwords):

```sh
dotnet user-secrets init --project backend/FlightAI.API
dotnet user-secrets set "ConnectionStrings:FlightAI" "Host=localhost;Port=5432;Database=flightai;Username=postgres;Password=<your-password>" --project backend/FlightAI.API
```

Replace the placeholder locally; do not share the password. The development secret applies when the environment is Development. Alternatively configure `ConnectionStrings__FlightAI` as an environment variable. Request `/health` at the URL printed by the application. It returns 200 if it can open the configured database connection, or 503 if it cannot. This check does not create a database, schema, or apply migrations.

After applying migrations and preparing the local CSV data, run the small fixed sample from the repository root with `dotnet run --project backend/FlightAI.SampleImport`. It imports three synthetic customers, their purchases, and the offers referenced by those purchases. It reads the API project's development secret or the connection-string environment variable. Repeated runs skip existing IDs and verify stored values against the sample; mismatches fail instead of silently overwriting records. This is not the full-data importer.

Run `dotnet run --project backend/FlightAI.OfferImport` from the repository root to import all offers after applying migrations. It loads a temporary table, rejects duplicate source IDs and conflicting existing values, compares all imported fields before commit, and leaves the CSV unchanged. Existing matching offers are skipped. It checks that the route/days-left index exists; actual query performance still needs measurement with realistic searches.

After the offer import, run `dotnet run --project backend/FlightAI.HistoryImport` to import all synthetic customers and purchases. The importer checks source counts and IDs, customer and offer references, all selected fields, and source CSV hashes within a transaction. Matching records are skipped; conflicting values cause a rollback. Search and reservation simulation records are not imported.

The API refreshes the demo calendar in the background on startup and after the Istanbul date changes, checking once per minute and retrying failures. Each offer with `days_left` 1–49 gets an occurrence on today plus that many days. Repeated runs add no duplicates; existing occurrences are retained. To refresh manually, run `dotnet run --project backend/FlightAI.Calendar`; to check the following day's refresh without committing it, add `-- --check-next-day`.

After registering a dedicated demo account, link it to a synthetic customer with `dotnet run --project backend/FlightAI.DemoLink -- demo@example.com CUS-000001`. Replace the email with the actual demo account. The tool only connects to a local PostgreSQL server, does not create accounts or change existing links, and does not need the account password. Add `--check` to validate and roll back the link. Normal registrations receive no synthetic history; recommendation integration is planned separately.

After signing in, `GET /api/ranking-profile` returns the current user's ranking profile. It combines linked synthetic purchases dated before today with the user's own reservations confirmed before today's midnight in Istanbul. Pending, expired, unconfirmed and same-day records are excluded. An empty history has count and numeric fields set to zero and an empty airline map. The profile is used by personalized flight search.

## Local administrator role setup

Apply the airline-manager migration to the target database before using the updated API. Normal registered accounts are customers; they receive no administrator role. This local-only tool grants roles only to existing accounts and does not create passwords:

```powershell
dotnet run --project backend/FlightAI.AdminTool -- admin@example.com general --check
dotnet run --project backend/FlightAI.AdminTool -- admin@example.com general
dotnet run --project backend/FlightAI.AdminTool -- manager@example.com airline AirAsia --check
dotnet run --project backend/FlightAI.AdminTool -- manager@example.com airline AirAsia
dotnet run --project backend/FlightAI.AdminTool -- manager@example.com customer
```

`--check` rolls back the operation; omit it to apply. Airline names must match the dataset exactly. Changing a role invalidates the user's security stamp; the user should sign in again. Only a trusted operator with local database access should run this tool. `/api/admin/access` and `/api/admin/airlines/{airline}/access` currently test authorization only; they do not implement admin views or airline data management. Any future management endpoints must enforce authorization and airline-scoped data filtering on the server.
