# EPS.Core komponentni testovi

Testovi pozivaju postojeće EPS.Core servise, NHibernate mapiranja i PostgreSQL bazu. Oni koriste jedinstvene testne vrednosti u konfigurisanom Supabase projektu. NUnit `[TearDown]` nakon svakog testa uklanja samo zapise koje je taj test napravio, redosledom koji poštuje relacije između tabela. Uslovni `DELETE` upiti su bezopasni i ako je test već obrisao neki od tih zapisa. Testovi ne prazne tabele niti brišu postojeće podatke aplikacije.

Konekcija se čita iz `SUPABASE_POSTGRES_CONNECTION_STRING` ili `ConnectionStrings__SupabasePostgres`. Ako promenljiva nije postavljena, test projekat traži `SUPABASE_POSTGRES_CONNECTION_STRING` u `.env` fajlovima od trenutnog direktorijuma do korena projekta.

Pokretanje iz korena repozitorijuma:

```bash
dotnet test backend2/EPS.Core.Tests/EPS.Core.Tests.csproj
```

Svaki fixture je označen kategorijama `Komponentni` i nazivom entiteta, pa se kategorije mogu koristiti za filtriranje u NUnit test runner-u.
