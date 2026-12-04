# EPS Playwright tests

The project targets .NET 10. API tests use Playwright's .NET API request client to exercise the HTTP API. They cover CRUD behavior and invalid input for all six resources, plus resource-specific API actions such as linking consumers to meters, automatic invoice creation from a measurement, and fault resolution.

The E2E tests use Playwright's .NET `PageTest` and page objects to exercise the React interface in a browser. They cover navigation, valid and invalid form submissions, CRUD workflows, automatic invoice creation, invoice-dependent measurement deletion, and fault resolution. API requests in the E2E base class are limited to preparing prerequisite records and cleaning up test data.

## Start the application

Start the backend in one terminal from the repository root:

```sh
dotnet run --project backend2/webapi/webapi.csproj --no-launch-profile
```

Start the React app in a second terminal:

```sh
cd frontend/testiranje-front
npm run dev -- --host 127.0.0.1
```

The backend must be available at `http://localhost:3000` and Vite at `http://localhost:5173`. The API reads the existing `backend2/.env` connection setting.

## Run tests

Run all API and E2E tests from the repository root:

```sh
dotnet test backend2/EPS.Playwright.Tests/EPS.Playwright.Tests.csproj
```

To run only browser E2E tests:

```sh
dotnet test backend2/EPS.Playwright.Tests/EPS.Playwright.Tests.csproj --filter "TestCategory=E2E"
```

If Playwright's Chromium browser has not been installed on the machine, build the test project and run its generated installer:

```sh
dotnet build backend2/EPS.Playwright.Tests/EPS.Playwright.Tests.csproj
pwsh backend2/EPS.Playwright.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
```

The tests do not start or stop the backend or frontend. They create records in the configured Supabase database and remove records they create during teardown; use the same database configuration as the development backend. Failed E2E tests save Playwright traces under the test work directory's `traces` subfolder.
