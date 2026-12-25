# GitCandy EF Core Database Providers

GitCandy uses SonnetDB as its only production data engine, including the [hosted instance](gitcandy-com.md). The production Web host always registers `GitCandy.Data.SonnetDB`. A normal deployment connects to an independent SonnetDB Server through the remote ADO.NET connection string. The SonnetDB source submodule supplies the EF Core provider during the current migration stage. It is not a second database and it is not an embedded database process in the GitCandy host.

The base `DbContext` remains provider-neutral. The active host registration, migrations, cache and durable job state all use SonnetDB. SonnetDB KV is the application cache boundary. Durable jobs remain in the SonnetDB relational schema so restart recovery and lease updates share one database.

Current implementation status:

| Provider | Status | Notes |
| --- | --- | --- |
| SonnetDB Server | Active production provider | Required for the Web host, Identity, domain schema, KV cache and durable application state |
| SQLite, SQL Server, PostgreSQL | Retired migration fixtures | Kept only where existing migration tests need historical provider behavior. They are not registered by the production host and are excluded from the production project references. |

### SonnetDB installations predating v0.3.0

The bundled SonnetDB provider expects the database to generate integer identity keys. The v0.3.0 create-table migrations mark generated keys with `SonnetDB:AutoIncrement`. Existing tables retain their original definitions because EF records applied migrations by ID. Before upgrading an older SonnetDB instance, back up its database, repositories and keys together. Check generated IDs on a restored copy, including a repository insert. If the old schema lacks auto-increment columns, keep the previous application and provider together until you have validated a separate data migration. Do not clear the migration history or recreate production tables in place.

## Configuration

Preferred configuration shape:

```json
{
  "GitCandy": {
    "Database": {
      "Provider": "SonnetDB",
      "ConnectionStringName": "GitCandy",
      "DbContextPoolSize": 128
    }
  },
  "ConnectionStrings": {
    "GitCandy": "Data Source=sonnetdb+http://sonnetdb:5080/gitcandy;Token=${SONNETDB_TOKEN};Timeout=100"
  }
}
```

For migration compatibility, `DataBase` is still read as a top-level provider key. The production host then overrides the provider registration to SonnetDB:

```json
{
  "DataBase": "SonnetDB",
  "ConnectionStrings": {
    "GitCandy": "Host=localhost;Database=GitCandy;Username=gitcandy;Password=change-me;Include Error Detail=true"
  }
}
```

SonnetDB Server profile example:

```json
{
  "GitCandy": {
    "Database": {
      "Provider": "SonnetDB"
    }
  },
  "ConnectionStrings": {
    "GitCandy": "Data Source=sonnetdb+http://sonnetdb:5080/gitcandy;Token=change-me;Timeout=100"
  }
}
```

Provider aliases retained for migration fixtures:

| Provider | Accepted values |
| --- | --- |
| SonnetDB | `sonnet`, `sonnetdb` |

## Project Layout

| Project | Responsibility |
| --- | --- |
| `GitCandy.Data` | Provider-neutral `GitCandyDbContext`, `GitCandyUser`, configuration reader, and DI builder |
| `GitCandy.Data.SonnetDB` | SonnetDB `UseSonnetDB` registration and independent migrations |
| `external/SonnetDB` | Source submodule for the patched ADO.NET/EF provider and database engine |

EF Core migrations for the active release target are generated in `GitCandy.Data.SonnetDB`. Historical SQLite and SQL Server migration projects remain available for migration evidence, but new schema work must not add another production provider.

## Migration Commands

Restore the repository-pinned EF Core tool before running migration commands:

```powershell
dotnet tool restore
```

SonnetDB:

```powershell
dotnet ef migrations has-pending-model-changes --project src/GitCandy.Data.SonnetDB --startup-project src/GitCandy.Data.SonnetDB --context GitCandyDbContext
dotnet ef database update --project src/GitCandy.Data.SonnetDB --startup-project src/GitCandy.Data.SonnetDB --context GitCandyDbContext --connection "Data Source=path/to/test-database"
```

For the production topology, replace the sample local connection with `Data Source=sonnetdb+http://127.0.0.1:5080/gitcandy;Token=$env:SONNETDB_TOKEN`. The target database must already exist on SonnetDB Server. Keep the token in an environment variable or deployment secret.

The GitCandy host checks pending migrations and applies them before Web, SSH, and background services start. A failed migration prevents the process from listening. Do not use `EnsureCreated` for production. Initialize submodules before restore/build because the SonnetDB project uses the pinned source submodule rather than the published package.
