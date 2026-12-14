# InventorySystem - v1.41.3

Standalone source snapshot of Batch13.41 Rev3 (inventory production line). The source tree is based on the complete cumulative Rev3 archive, not on a checkout of main or the financial-analysis feature branch. Six obsolete backup copies are omitted. The root solution, ignore rules, safe configuration example and this README are added for repository use.

## Structure

- `frontend/` - React/Vite application and regression checks.
- `src/` - ASP.NET Core API, Application, Domain, Infrastructure and Shared projects, including EF Core migrations.
- `tools/ExecutivePdfSmoke/` - PDF smoke-test project.
- `InventorySystem.sln` - solution for the six included .NET projects.

## Local build

Install the .NET 10 SDK and a Node.js version supported by the pinned Vite dependencies. From the root, run `dotnet build InventorySystem.sln`. From `frontend/`, run `npm ci` and `npm run build`.

For local API runtime only, copy `src/InventorySystem.API/appsettings.example.json` to `appsettings.Development.json` in the same directory, or supply configuration through environment variables. Fill in a local/test SQL Server connection and a strong private JWT secret. Keep database seeding disabled unless deliberately configuring an isolated database. Do not commit real configurations, credentials or database files. The example contains no credentials.

No production deployment is configured in this snapshot. The financial-analysis branch is intentionally not merged here. Review diffs and run full tests before any later integration. The source snapshot does not include Git history of each intermediate batch, server configuration, database contents, or unprovided files from the local machine.
