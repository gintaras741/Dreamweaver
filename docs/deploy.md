# Deployment

Live at <https://dreamweaver.gintaras.me>, on a DigitalOcean droplet (Ubuntu 24.04) that also hosts other sites.

| Part | Where |
|---|---|
| nginx (host) | `/etc/nginx/sites-available/dreamweaver.gintaras.me`: serves the frontend, proxies `/api/` to the API; certbot added the HTTPS part |
| Frontend | static files in `/var/www/dreamweaver` |
| API + PostgreSQL | Docker Compose project in `/opt/dreamweaver` (`docker-compose.yml` + `.env`) |
| API port | `127.0.0.1:5080`, reachable only through nginx |
| Database | named volume `dreamweaver_pgdata` |
| HTTPS | Let's Encrypt via `certbot --nginx`, renewed by the certbot timer |

The images are built on the dev machine and copied over, so the droplet (1 GB RAM) never builds anything.

## Update the API

```sh
docker build -f backend/Dockerfile -t dreamweaver-api:latest .
docker save dreamweaver-api:latest | gzip | ssh root@165.22.66.55 'gunzip | docker load'
ssh root@165.22.66.55 'cd /opt/dreamweaver && docker compose up -d --no-build && docker image prune -f'
```

Migrations run on startup (`Database__MigrateOnStartup=true`).

## Update the frontend

```sh
cd frontend && npm run build
tar -C dist -czf - . | ssh root@165.22.66.55 'rm -rf /var/www/dreamweaver/assets && tar -C /var/www/dreamweaver -xzf -'
```

## Configuration

`/opt/dreamweaver/.env` (mode 600) holds the database password, the JWT secret and the passwords of the seeded
demo accounts (`admin@`, `mira@`, `tomas@dreamweaver.dev`). They were generated on the server and exist only there:

```sh
ssh root@165.22.66.55 'grep ^Seed__ /opt/dreamweaver/.env'
```

Seeding only runs while the database has no users, so changing the seed passwords later has no effect.
After editing `.env`: `docker compose up -d` in `/opt/dreamweaver`.

## Useful commands (on the droplet, in `/opt/dreamweaver`)

```sh
docker compose ps
docker compose logs -f api
curl http://127.0.0.1:5080/api/health
docker compose exec db psql -U dreamweaver dreamweaver
docker compose exec db pg_dump -U dreamweaver dreamweaver > backup.sql
```
