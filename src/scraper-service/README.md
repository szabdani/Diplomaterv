# scraper-service (Python)

The data-integration pipeline. It downloads the Wyscout dataset, scrapes
Capology salaries and Transfermarkt profiles, stores every raw payload in
MongoDB, and publishes a Claim-Check notification per payload to RabbitMQ.

See the [root README](../../README.md) for the overall architecture and the
shared `.env` configuration.

## Pipeline

`main.py` runs four steps in order:

1. Ensure the Wyscout 2017/18 dataset (download from Figshare if missing).
2. Scrape Capology club salaries.
3. Scrape Transfermarkt squads and player histories.
4. Store raw payloads in MongoDB and publish Claim-Check messages to RabbitMQ.

Each scraper caches its results locally, so an interrupted run resumes from the
last cached record instead of starting over.

## Running with Docker Compose

### 1. Prerequisites

Ensure the repository-root `.env` exists with the keys listed in the root README (MongoDB and RabbitMQ credentials at minimum).

### 2. Start the backing infrastructure

```bash
docker compose up -d transfermarkt-api mongodb rabbitmq
```

Wait a few seconds, then confirm they are healthy:

```bash
docker compose ps
```

### 3. Run the ingestion pipeline

```bash
docker compose up --build scraper-pipeline
```

This downloads Wyscout events, scrapes Capology and Transfermarkt, stores the
raw documents, and queues the Claim-Check messages.

### 4. Verify

When you see `[PIPELINE COMPLETE]` and the container exits with code `0`:

- **RabbitMQ:** open http://localhost:15672 and check `data_processing_queue`.
- **MongoDB:** count the stored documents (substitute your own credentials):

  ```bash
  docker exec raw-db-mongodb mongosh --quiet \
    --username 'MONGO_USER' \
    --password 'MONGO_PASSWORD' \
    --authenticationDatabase admin \
    --eval "db.getSiblingDB('football_raw_db').raw_payloads.countDocuments()"
  ```

  In PowerShell, use the backtick (`` ` ``) for line continuation:

  ```powershell
  docker exec raw-db-mongodb mongosh --quiet `
    --username 'MONGO_USER' `
    --password 'MONGO_PASSWORD' `
    --authenticationDatabase admin `
    --eval "db.getSiblingDB('football_raw_db').raw_payloads.countDocuments()"
  ```

Both systems should report exactly **5,386** payloads/messages, ready for the
downstream `.NET` worker.

## Files

| File | Purpose |
|---|---|
| `main.py` | pipeline orchestration + Claim-Check dispatch |
| `connections.py` | MongoDB and RabbitMQ connection helpers |
| `wyscout_downloader.py` | downloads/extracts the Wyscout dataset |
| `capology_scraper.py` | scrapes Capology salaries (Selenium + undetected Chrome) |
| `transfermarkt_scraper.py` | scrapes Transfermarkt squads and player histories |
| `transfermarkt_client.py` | Transfermarkt API client with retry/backoff |
| `utils.py` | text normalization and club-matching helpers |
