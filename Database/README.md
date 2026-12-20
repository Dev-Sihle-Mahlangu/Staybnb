# Database setup (SQL Server + SSMS)

The schema can be created in **one of two ways. Pick one, never both.**

| | Method A: EF Core migrations (primary) | Method B: SQL scripts in SSMS |
|---|---|---|
| Use when | Normal development, following Programming 742 (Code-First) | You want to see/create the tables yourself in SSMS |
| Steps | `Add-Migration InitialCreate` then `Update-Database` | Run `CreateDatabase.sql`, `CreateSchema.sql`, optionally `SeedData.sql` |
| Future model changes | `Add-Migration <Name>` + `Update-Database` | Re-create the database via Method A instead |

## Method A - EF migrations (recommended)

This ZIP does **not** contain a pre-generated `Migrations` folder: it was produced
in an environment without the .NET SDK or SQL Server, and a hand-written migration
snapshot could silently disagree with the model. Visual Studio generates it exactly
from the models in one command:

1. Open `Staybnb.sln`. Right-click `Staybnb.Web` > **Set as Startup Project**.
2. **Tools > NuGet Package Manager > Package Manager Console**. Set *Default project* to `Staybnb.Web`.
3. Run `Add-Migration InitialCreate`
4. Run `Update-Database`

(Or simply run the app once after step 3: `Database:ApplyMigrationsOnStartup` applies it.)

## Method B - SQL scripts

1. SSMS > connect to `(localdb)\MSSQLLocalDB` (or your instance) > open and run `CreateDatabase.sql`.
2. Open and run `CreateSchema.sql` (aborts safely if tables already exist).
3. Optional: `SeedData.sql` (roles + amenities; the app also seeds these).
4. In `appsettings.Development.json`, set `"Database": { "ApplyMigrationsOnStartup": false }`
   so the app does not look for migrations.

The scripts mirror the EF model (same tables, columns, types, FKs and indexes). They were
written by hand and **not executed against a real SQL Server**; if SSMS reports an error,
use Method A, which always matches the code.

> Mixing the methods: the SQL script does not create `__EFMigrationsHistory`, so running
> `Update-Database` afterwards would try to create tables that exist. Start from a new
> empty database if you want to switch.

## Safety
No script drops a database or deletes data.
