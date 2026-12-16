# Docker setup

This Compose stack runs the existing Next.js frontend, ASP.NET website, PostgreSQL database, Redis cache, database migrations, Go asset validator, Node game-server/WebSocket endpoint, and an Nginx reverse proxy. It uses the project services and their existing pages; it does not generate replacement pages.

## Start

From this directory, run the stack with the local `.env` already provided in this workspace. On a fresh checkout, copy `.env.example` to `.env` and change the local-only secrets first. Then run:

```sh
docker compose up --build -d
```

If your `.env` is set to the public domain but you only want to run locally, override the public URLs for that command:

```sh
FRONTEND_BASE_URL=http://roblox.localhost:8080 STUDIO_BASE_URL=http://api.roblox.localhost:8080 docker compose up --build -d
```

In PowerShell, set `$env:FRONTEND_BASE_URL` and `$env:STUDIO_BASE_URL` to those same local URLs before running `docker compose up --build -d`. Install and start Docker Desktop first. Open [http://roblox.localhost:8080](http://roblox.localhost:8080) (or `http://127.0.0.1:5000`); the root redirects to the existing Roblox landing page at `/index.html`. Signed-in users can redeem codes at `/promotions.html`. The API/site host is [http://api.roblox.localhost:8080](http://api.roblox.localhost:8080), with the application form at `/auth/application` and admin panel at `/admin`; staff with the `ManagePromocodes` permission manage codes at `/admin/promocodes`. All published ports bind to `127.0.0.1`; the backend stays private on the Compose network and is routed through the proxy. Persistent database, uploaded storage, and public files use named volumes.

### macOS

Docker Desktop is supported on Intel and Apple silicon Macs. The game-server is pinned to `linux/amd64` because it runs the Windows RCC executable using 32-bit Wine. On Apple silicon, enable Docker Desktop's Rosetta support for x86/amd64 emulation if available; the renderer build and runtime may be slower than on Intel. The other services use their native container architecture.

For public website access, set `FRONTEND_BASE_URL` and `STUDIO_BASE_URL` to the appropriate public HTTPS URLs for your deployment, configure `CLOUDFLARE_TUNNEL_TOKEN`, and add a Cloudflare public hostname route for your website hostname to `http://proxy:80`. Then start with `docker compose --profile cloudflare up --build -d`. No router port forwarding is needed for the website. This HTTP tunnel does not expose game-client connections or arbitrary TCP/UDP ports.

For local account setup, the Compose stack enables development-only application auto-approval. Applicants must still verify a supported social profile and pass hCaptcha; underage applications are rejected. The first accepted account receives ID `1`, matching `OWNER_USER_ID=1`. Set `LOCAL_AUTO_APPROVE_APPLICATIONS=false` to restore the normal account-age and reputation checks.

To inspect startup or migration errors, run `docker compose logs -f migrate website frontend proxy`. Stop the services with `docker compose down`; this keeps the named volumes. `docker compose down -v` also deletes database and uploaded data.

## Game services

The Node game-server and render WebSocket start in this stack. The checked-in `RCCService.exe` is Windows-only and runs inside the `linux/amd64` game-server container using Wine; the repository's `RCCService/` directory is mounted at `/opt/rcc/`. Rendering depends on that executable and its content files being present.

The standalone WebAssembly client bundle is not included in the frontend image, and browser gameplay is not available from this stack. The client README's `/api/game/placelauncher` endpoint is not implemented here, and its configured `ws://localhost:5173` game transport is not provided by this Compose stack. The existing game-server ports are not interchangeable with that transport. Actual browser gameplay needs a compatible join/API and WebSocket service; RCC and rendering have not been changed.

The included `.env.example` values are for local testing only. Configure real secrets, domain names, HTTPS termination, hCaptcha, and other external integrations before making the site public. This stack keeps the repository's .NET 6 and Node 18 targets; both runtime lines are out of support, so upgrade and retest them before public exposure.