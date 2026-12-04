# FlightAI backend

Requires the .NET 10 SDK. From the repository root:

```sh
dotnet build FlightAI.sln
dotnet run --project backend/FlightAI.API
```

The application uses PostgreSQL. Create a local database named `flightai` and configure a complete connection string securely for development, for example through .NET user secrets (do not commit passwords):

```sh
dotnet user-secrets init --project backend/FlightAI.API
dotnet user-secrets set "ConnectionStrings:FlightAI" "Host=localhost;Port=5432;Database=flightai;Username=postgres;Password=<your-password>" --project backend/FlightAI.API
```

Replace the placeholder locally; do not share the password. The development secret applies when the environment is Development. Alternatively configure `ConnectionStrings__FlightAI` as an environment variable. Request `/health` at the URL printed by the application. It returns 200 if it can open the configured database connection, or 503 if it cannot. This check does not create a database, schema, or apply migrations.

After applying migrations and preparing the local CSV data, run the small fixed sample from the repository root with `dotnet run --project backend/FlightAI.SampleImport`. It imports three synthetic customers, their purchases, and the offers referenced by those purchases. It reads the API project's development secret or the connection-string environment variable. Repeated runs skip existing IDs and verify stored values against the sample; mismatches fail instead of silently overwriting records. This is not the full-data importer.

Run `dotnet run --project backend/FlightAI.OfferImport` from the repository root to import all offers after applying migrations. It loads a temporary table, rejects duplicate source IDs and conflicting existing values, compares all imported fields before commit, and leaves the CSV unchanged. Existing matching offers are skipped. It checks that the route/days-left index exists; actual query performance still needs measurement with realistic searches.
