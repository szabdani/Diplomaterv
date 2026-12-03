# data-processor-service (.NET worker)

Consumes Claim-Check messages from RabbitMQ, fetches the raw payload from
MongoDB (`football_raw_db.raw_payloads`), and writes a dimensional star schema
into the `dwh-db` PostgreSQL warehouse. Entity resolution, the evaluation-model
KPIs and the bulk event load are built on top of this pipeline.

See the [root README](../../README.md) for the overall architecture and the
shared `.env` configuration.

## Pipeline

-

## Running with Docker Compose

-
