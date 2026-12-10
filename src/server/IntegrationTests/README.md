# Database integration tests

These tests run Leaf's database code against real databases in Docker. They record what each database driver does today, so a driver upgrade that changes behavior shows up as a diff to review.

| Test class | Database | What it runs |
| --- | --- | --- |
| `SqlServerClinical`, `PostgreSqlClinical`, `MySqlClinical`, `MariaDbClinical`, `OracleClinical` | Clinical database for each supported engine | The query executor and data reader for each column type, parameter binding, and the full demographics path (cohort preparer, `DemographicSqlCompiler`, `DemographicsExecutor`) |
| `LeafDb` | LeafDB (SQL Server), built from `src/db/build` | Dapper services: server state, network identity and endpoints (create, update, delete), and the concept tree with table-valued parameters |

BigQuery is not covered: its executor connects to Google Cloud, and there is no emulator it can be pointed at.

## Running locally

You need Docker and the .NET SDK. From the repository root:

```bash
src/server/IntegrationTests/setup.sh
```

```bash
cd src/server && set -a && . IntegrationTests/.env && set +a && dotnet test IntegrationTests
```

`setup.sh` starts the five databases (`docker-compose.yml`), loads `Seed/*.sql`, builds LeafDB, and writes the connection strings to `IntegrationTests/.env`. It is safe to re-run. The first run downloads several GB of images (about 10 GB unpacked, most of it Oracle). SQL Server runs under emulation on Apple Silicon.

Each test reads its connection string from a `LEAF_IT_*` variable and is skipped when it is missing. So `dotnet test Leaf.sln` without the databases just skips these tests. CI sets `LEAF_IT_REQUIRE_ALL=1`, which turns a missing database into a failure.

To stop the databases and delete their data:

```bash
docker compose -f src/server/IntegrationTests/docker-compose.yml down -v
```

## Snapshots

Each test writes its results as text and compares them with `Snapshots/<Engine>.<Test>.txt`. When they differ, the test fails and writes the new output to `<Engine>.<Test>.received.txt` next to it. In CI those files are uploaded as the `snapshot-differences` artifact.

If a difference is expected (for example, after a driver upgrade), review it and accept the new output:

```bash
cd src/server && set -a && . IntegrationTests/.env && set +a && LEAF_IT_UPDATE_SNAPSHOTS=1 dotnet test IntegrationTests
```

Then commit the changed snapshots with the change that caused them, so the diff explains what moved.

## Behavior recorded in the current snapshots

These snapshots record the drivers Leaf uses today. They include some existing problems; each one is kept as-is so later fixes show up as deliberate snapshot changes:

- **PostgreSQL:** `DateTime` parameters are sent as `date`, so their time of day is dropped (`rows where p_datetime = :v: 0`).
- **MySQL and MariaDB:** MySql.Data reports no `DataTypeName`, so Leaf's schema checks use the .NET type of each column. A driver that reports type names would go through a different mapping.
- **Oracle:** Oracle.ManagedDataAccess reports no `DataTypeName` either, and it returns `NUMBER` columns as `Int16`, `Int32`, `Int64` or `Decimal` depending on their precision. Two problems in Leaf's Oracle SQL show up in the snapshots:
  - The cohort cache is created with `CREATE TEMPORARY TABLE`, which Oracle rejects (`ORA-14459: missing GLOBAL keyword`), so the demographics and dynamic dataset tests record that error.
  - `PlSqlDialect` names parameters `@v`, and Oracle expects `:v` (`ORA-00936: missing expression`).
