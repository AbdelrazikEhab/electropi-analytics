# ElectroPi — Web Analytics Data Aggregator (Sample .NET 8 solution)

This repository contains a minimal .NET 8 solution implementing the hiring quest:
- API: ASP.NET Core Web API (JWT protected, Swagger)
- Producer: CLI that reads mock JSON files and publishes combined records to RabbitMQ
- Consumer: Background worker that consumes from RabbitMQ and persists aggregated stats to PostgreSQL via EF Core
- docker-compose.yml to run API + Postgres + RabbitMQ + Producer

## Quick start (using Docker Compose)

1. Build & start (from project root):
   ```bash
   docker compose up --build -d
   ```

2. Producer will run once (service `producer`) to publish sample messages to RabbitMQ.
   Check logs:
   ```bash
   docker compose logs -f producer
   ```

3. API will be available on http://localhost:5000 (Swagger at /swagger)
   - Register a user: POST /auth/register
   - Login: POST /auth/login → get Bearer token
   - Use token to call /reports/* endpoints

## Files of interest
- src/Api/ : ASP.NET Core Web API
- src/Producer/ : CLI that publishes messages
- src/Consumer/ : Worker service that consumes & writes to DB
- docker-compose.yml
- mock_data/ga.json, mock_data/psi.json

## Notes
- This is a minimal, ready-to-run scaffold. Expand and harden for production.
- Environment variables are set in docker-compose for secrets and DB connection.

