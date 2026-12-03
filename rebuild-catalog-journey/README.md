# Rebuilt Catalog journey (SpecSmith partial rebuild)

This folder contains code that **SpecSmith generated from a spec**. It is a partial rebuild of one user journey, **Catalog browse + CRUD**, from the legacy eShop MVC app in this repo. It is not a full rebuild of the application.

| | |
|---|---|
| Source spec | [`spec-catalog-journey/`](../spec-catalog-journey/), a journey slice of the SpecForge spec |
| Build | `eshop-catalog-journey-build-202612022208` (SpecSuite on Azure Container Apps; see SpecTinker → Build) |
| Target stack | C# / ASP.NET Core MVC / EF Core / SQLite |
| Result | `working-unverified`: 26 requirements implemented in 9 attempts. Behavioural parity with the legacy app has **not** been verified. |

## Run

```bash
dotnet test EshopCatalog.sln
dotnet run --project src/EshopCatalog
```

## Notes
- The output was copied without `bin/`, `obj/`, local SQLite databases, or SpecSmith's internal `.specsmith/` state.
- This is a first draft for a human to review. It is not production code.
