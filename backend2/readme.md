# EPS Tracker backend

Web API koristi FluentNHibernate sa PostgreSQL bazom u Supabase-u preko Npgsql drajvera.

## Konekcija

Postavi promenljivu okruženja `SUPABASE_POSTGRES_CONNECTION_STRING` ili dodaj `.env` fajl u `backend2`:

```dotenv
SUPABASE_POSTGRES_CONNECTION_STRING=postgresql://postgres:<DATABASE_PASSWORD>@db.<PROJECT_REF>.supabase.co:5432/postgres
```

Aplikacija prihvata PostgreSQL URI iz Supabase dashboard-a i zahteva SSL. Stvarni connection string nemoj čuvati u Git-u.

Ako pokretanje API-ja radiš iz `backend2/webapi`, aplikacija učitava `.env` iz `backend2`.

## Pokretanje

Iz foldera `backend2/webapi` pokreni:

```sh
dotnet run
```

API je dostupan na `http://localhost:3000`.
