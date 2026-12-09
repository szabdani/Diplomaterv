# data-processor-service (.NET worker)

Consumes Claim-Check messages from RabbitMQ, fetches the raw payload from
MongoDB (`football_raw_db.raw_payloads`), and writes a dimensional star schema
into the `dwh-db` PostgreSQL warehouse. Entity resolution, the evaluation-model
KPIs and the bulk event load are built on top of this pipeline.

See the [root README](../../README.md) for the overall architecture and the
shared `.env` configuration.

## Pipeline

The worker consumes one message at a time (manual acknowledgement, prefetch 1),
so a failed message is re-queued rather than lost.
Each message names a raw document in MongoDB:
The worker fetches it and dispatches on the `(source, entity_type)` pair to the matching loader.
Loads are idempotent (upsert on the natural key, or delete-then-insert per entity), so re-processing a message replaces rather than duplicates.

Handled messages:
| source | entity_type | Warehouse target |
|---|---|---|
| wyscout | competitions | `dim_competition` (club leagues only) |
| wyscout | teams | `dim_team` (clubs only) |
| wyscout | players_batch | `dim_player` (+ `dim_position`) |
| wyscout | matches | `dim_match` |
| wyscout | match_events | `fact_match_event` |
| transfermarkt | player_details | enriches `dim_player` (sets `tm_player_id`) + `fact_market_value`, `fact_transfer`, `fact_injury` |
| capology | club_salaries | `fact_player_salary` + enriches `dim_team` (sets `cap_matched`, `dim_team.cap_club_slug`) |

Cross-source identity resolution:

- **Transfermarkt → Wyscout player** by name + date of birth (`WyscoutPlayerMatcher`). 
  Unmatched Transfermarkt players are skipped.
- **Capology club → Wyscout team** by slug (`CapologyClubMatcher`).
  Unmatched clubs/players are skipped and logged.

On start the worker applies any pending EF Core migrations, so the `dwh-db` schema is created/updated automatically.

## Warehouse schema

Dimensions: `dim_competition`, `dim_team`, `dim_player`, `dim_position`,
`dim_match`, `dim_role`, `dim_event_type`, `dim_sub_event_type`.

Facts: `fact_match_event`, `fact_player_salary`, `fact_market_value`,
`fact_transfer`, `fact_injury`, `fact_player_season`.

## Running

The processor runs on the host with the .NET SDK.
It auto-detects its environment: outside a container it connects to `localhost`, inside one to the Compose service names.

### 1. Prerequisites

- .NET 10 SDK.
- The repository-root `.env` with the PostgreSQL, MongoDB and RabbitMQ keys listed in the root README.
- The backing infrastructure running, and the scraper having published its Claim-Check messages:

  ```bash
  docker compose up -d postgres mongodb rabbitmq
  # then run the scraper pipeline (see src/scraper-service/README.md)
  ```

### 2. Run the worker

```bash
cd src/data-processor-service
dotnet run
```

The worker connects to RabbitMQ, drains the `data_processing_queue`, and loads the warehouse.
It logs a per-source summary of messages and rows when stopped.

Because the queue is drained with manual acknowledgement, the messages are consumed once: 
**re-run the scraper before each full worker run** to re-queue them.
Stop the worker with `Ctrl+C` once the queue is empty.

### 3. Capology-only replay (fast local iteration)

A full run processes the ~1,900 heavy match-event messages and takes aroun 15 minutes.
To iterate on the Capology club/player matching alone, replay just the Capology documents straight from MongoDB (no RabbitMQ, no match events):

```bash
dotnet run -- capology-only
```

This reprocesses idempotently and prints a focused summary (clubs matched, salary rows, `dim_team` links), then exits.

### 4. Verify

Count the loaded rows (substitute your own credentials / DB name as needed):

```bash
docker exec dwh-db-postgres psql -U postgres -d football_dwh -c \
  "SELECT 'dim_player' t, count(*) FROM dwh.dim_player
   UNION ALL SELECT 'fact_match_event', count(*) FROM dwh.fact_match_event
   UNION ALL SELECT 'fact_player_salary', count(*) FROM dwh.fact_player_salary
   UNION ALL SELECT 'fact_market_value', count(*) FROM dwh.fact_market_value;"
```

## Files

| Path | Purpose |
|---|---|
| `Program.cs` | host setup, DI registration, migrations, run-mode selection |
| `Worker.cs` | RabbitMQ consumer; one-at-a-time, manual-ack; shutdown summary |
| `RawDocumentStore.cs` | fetches raw payloads from MongoDB |
| `CapologyReplay.cs` | focused Capology-only replay for local iteration |
| `Processing/ClaimCheckProcessor.cs` | dispatches a raw document to the right loader |
| `Processing/*Dtos.cs` | DTOs mirroring the Wyscout / Transfermarkt / Capology payloads |
| `Processing/Mappers/` | pure mappers from DTOs to warehouse rows |
| `Processing/Matching/` | the Wyscout player matcher and Capology club matcher |
| `models/` | EF Core entities and `FootballDwhContext` |
| `Migrations/` | EF Core migrations for the `dwh-db` schema |
