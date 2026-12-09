# Development of a football analytics BI system based on spatial match events and market indicators

Repository for my thesis project. An event-driven microservice system that scrapes
spatial football match events and market data, processes them asynchronously,
and serves player-evaluation analytics through a self-hosted BI platform.

- Study paper that inspired the project: https://www.nature.com/articles/s41597-019-0247-7#Tab1
- Thesis document: https://bmeedu-my.sharepoint.com/:w:/g/personal/dszabo_1_edu_bme_hu/cQqp5mBkHEnqSY4bVPod_sg6EgUCPnM9V4k_QaJndKrhZLFcfQ

Weekly plan & completed tasks:

![planner](Images/Utemterv.png)

## Architecture

The platform follows the Claim-Check pattern over a message queue:

1. **scraper-service** (Python) gathers data from Wyscout, Transfermarkt and
   Capology, stores the raw payloads in MongoDB (`raw-db`), and publishes a
   lightweight reference message per payload to RabbitMQ.
2. **data-processor-service** (.NET) consumes those messages, fetches the raw
   payload from MongoDB, cleans and transforms it, resolves player identities
   across the three sources (cached in Redis), computes the evaluation model,
   and writes a dimensional star schema into PostgreSQL (`dwh-db`).
3. **Metabase** reads the warehouse and serves the interactive BI dashboards.

![architecture](Images/Architecture.png)

| Component | Technology | Role |
|---|---|---|
| scraper-service | Python | data integration |
| data-processor-service | C# / .NET | cleaning, entity resolution, KPIs |
| message queue | RabbitMQ | Claim-Check notifications |
| raw-db | MongoDB | raw payload store |
| dwh-db | PostgreSQL | analytical star schema |
| cache | Redis | fuzzy-match cache |
| BI | Metabase | dashboards |

## Services

Each service has its own README with build and run instructions:

- [`src/scraper-service`](src/scraper-service/README.md) — Python data-integration pipeline
- [`src/data-processor-service`](src/data-processor-service/README.md) — .NET processing worker + DWH model
- [`src/data-processor-service.Tests`](src/data-processor-service.Tests/README.md) — xUnit tests for the processor

## Data sources

| Source | Access | Notes |
|---|---|---|
| Wyscout | [public dataset](https://github.com/koenvo/wyscout-soccer-match-event-dataset) | spatial match events (2017/18, top-5 EU leagues) |
| Transfermarkt | [transfermarkt-api](https://github.com/felipeall/transfermarkt-api) | market values, transfers, injuries |
| Capology | own scraper | player salaries |

## Shared configuration

All services read secrets and connection settings from a single `.env` file at
the repository root (git-ignored). Copy the keys below and fill in your own
values:

```dotenv
# MongoDB (raw-db)
MONGO_DB_NAME=football_raw_db
MONGO_COLLECTION_NAME=raw_payloads
MONGO_USER=<user>
MONGO_PASSWORD=<password>

# RabbitMQ
RABBITMQ_PORT=5672
RABBITMQ_QUEUE=data_processing_queue
RABBITMQ_USER=<user>
RABBITMQ_PASSWORD=<password>

# PostgreSQL (dwh-db)
POSTGRES_NAME=football_dwh
POSTGRES_USER=<user>
POSTGRES_PASSWORD=<password>

# Transfermarkt API (local execution)
TM_API_URL=http://localhost:8000
```

Host variables (`MONGO_HOST`, `RABBITMQ_HOST`, `POSTGRES_HOST`) are left
commented out on purpose: each service defaults to the Docker Compose service
name when running in a container and to `localhost` otherwise, so the same code
runs locally and in Compose without edits.

## Running the backing services

```bash
docker compose up -d postgres mongodb rabbitmq transfermarkt-api
```

- RabbitMQ management UI: http://localhost:15672
- Metabase (once started): http://localhost:3000

Then follow each service's README to run the pipeline and the processor.
