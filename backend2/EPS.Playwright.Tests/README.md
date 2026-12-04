# EPS Playwright API tests

The project targets .NET 10 and uses Playwright's .NET API request client to exercise the running HTTP API. It covers CRUD behavior and invalid input for all six resources, plus resource-specific API actions such as linking consumers to meters, automatic invoice creation from a measurement, and fault resolution.

Run the suite from the repository root with:

```sh
dotnet test backend2/EPS.Playwright.Tests/EPS.Playwright.Tests.csproj
```

Start the API at `http://localhost:3000` before running the suite. The tests do not start or stop the backend. The API reads the existing `backend2/.env` connection setting. Tests create records in the configured Supabase database and remove records they create during teardown; use the same database configuration as the development backend.
