# Backend (.NET)

This backend provides leaderboard APIs for the Pacman game.

## Stack

- C# with ASP.NET Core minimal API
- CSV file persistence at data/scores.csv
- Docker container for Fly.io deploy

## What It Does

- Starts an HTTP server on PORT (default 8080)
- Exposes API endpoints:
  - GET /api/health
  - GET /api/scores
  - POST /api/scores
- Stores leaderboard entries in memory and persists to data/scores.csv
- Keeps top 10 scores sorted descending
- Handles CORS for frontend requests

## Request/Response

Health
GET /api/health
Response: {"status":"ok"}

List scores
GET /api/scores
Response: [{"name":"PLAYER","score":500,"timestamp":"2026-04-01T00:00:00.0000000Z"}]

Save score
POST /api/scores
Body: {"name":"PLAYER","score":500}
Response: {"saved":true}

## Local Run

From this backend folder:

sh run-local.sh

Test quickly:

curl http://localhost:8080/api/health
curl http://localhost:8080/api/scores

## Fly.io Hosting

This backend is configured for Fly.io via fly.toml and Dockerfile.
Default app name in fly.toml: pacman-dotnet-backend

Deploy from this folder:

fly deploy --remote-only

## Notes

- File storage in Fly containers is ephemeral unless you attach a volume.
- For durable scores, use a Fly volume or external database.
