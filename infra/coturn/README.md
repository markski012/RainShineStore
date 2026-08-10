# Coturn — Docker TURN/STUN server for RainShineStore chat

Coturn provides STUN + TURN relay so the peer-to-peer WebRTC chat feature
(client-to-client and client-to-support live chat, see `Chat.Api`) can
establish connections through NATs/firewalls.

This is deployed as its own Docker container, independent of the Aspire
AppHost (which only manages the .NET services for local dev) and independent
of the natively-installed RabbitMQ/MinIO services documented in
`../rabbitmq/README.md` and `../minio/README.md`.

## Prerequisites

- Docker Desktop (Windows, WSL2 backend) or Docker Engine on the target server.
- A public IP or DNS name for the server (e.g. `turn.rainshine.it`).
- Open the following inbound ports on the Windows Firewall / cloud NSG:
  - `3478/tcp` and `3478/udp` — STUN/TURN
  - `5349/tcp` and `5349/udp` — TURN over TLS (TURNS)
  - `49152-49252/udp` — media/data relay range (matches `docker-compose.yml`;
    widen if you expect many concurrent chat sessions, each session can use a
    relay port)

## Setup

```powershell
cd infra\coturn
copy .env.example .env
notepad .env   # fill in COTURN_EXTERNAL_IP, COTURN_REALM, COTURN_STATIC_AUTH_SECRET
.\generate-config.ps1
```

This generates `turnserver.generated.conf` from the template and starts the
container via `docker compose up -d`.

`COTURN_STATIC_AUTH_SECRET` must match the `Coturn:StaticAuthSecret` value
configured in `Chat.Api`'s settings — `Chat.Api` mints short-lived
username/credential pairs from this shared secret (the standard TURN REST API
convention) rather than storing long-lived per-user TURN credentials.

## Verify

```powershell
docker compose ps
docker compose logs -f coturn
```

Test STUN/TURN reachability from a browser using Trickle ICE:
https://webrtc.github.io/samples/src/content/peerconnection/trickle-ice/
(enter `turn:<your-domain>:3478` with the generated credentials).

## Updating

Re-run `.\generate-config.ps1` after changing `.env`; it regenerates the
config and restarts the container.
