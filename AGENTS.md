# AGENTS.md

## Cursor Cloud specific instructions

This repo is a monorepo with two independent parts (see `README.md` and `client/README.md` for standard commands):

- `client/` — Angular 22 app (the shipped product, deployed to Vercel). Uses static TypeScript data and does **not** call the backend.
- `backend/Bjj.Api/` — standalone, in-progress .NET 10 Web API (PostgreSQL + optional Kafka). Not consumed by the client.

The update script already runs `npm install --prefix client` and `dotnet restore` on startup. Below are non-obvious caveats.

### Client (Angular)

- **Node version gotcha:** Angular 22 CLI hard-requires Node `>=22.22.3`, but the base `node` on `PATH` (`/exec-daemon/node`) is `v22.14.0` and gets rejected. A shim at `/usr/local/cargo/bin/{node,npm,npx}` points to an nvm-installed Node 22 (`nvm` default is set to 22). If `ng`/`npm start`/`npm test`/`npm run build` fails with a Node-version error, restore the shim or run `nvm use 22`.
- **Analytics prompt:** Angular analytics is disabled globally. If a fresh setup re-prompts, `ng serve` will block on an interactive "share usage data? (y/N)" prompt — run `npx ng analytics disable --global` in `client/`.
- **Dev server host check:** run `npm start` (from `client/`) which binds `localhost:4200`. Do **not** pass `--host 0.0.0.0` — Angular 22's SSRF host-check then rejects the `localhost` Host header with `HTTP 400 ("host ... is not allowed")`. If you must bind a wider interface, add `--allowed-hosts`.
- Standard commands (`npm test`, `npm run build`, `npm run serve:ssr:client`) work as documented once Node is correct.

### Backend (.NET 10 API)

- The .NET 10 SDK is installed at `~/.dotnet` and symlinked to `/usr/local/cargo/bin/dotnet`.
- **PostgreSQL** (v16) is installed via apt. The DB `bjj_dev`, role `bjj_app`, and password from `appsettings.Development.json` already exist. The Postgres daemon is **not** auto-started on boot — start it each session with `sudo pg_ctlcluster 16 main start` (data persists across restarts).
- **Run the API with Kafka disabled** unless you are specifically testing Kafka: from `backend/Bjj.Api/`, `Kafka__Enabled=false dotnet run --launch-profile http` → serves `http://localhost:5162`. EF migrations auto-apply in Development. Health at `/health`, resource at `/api/techniques`.
- **Kafka is not installed locally.** To exercise the `bjj.techniques` event publish/consume flow, bring up infra via Docker: `docker compose -f infrastructure/compose.yml up -d` (Docker is not installed by default in this environment).
- Several backend files contain injected `// #region agent log` blocks that append JSON to a hardcoded Windows path (`F:\moveSet_Project\...`) wrapped in `try/catch`. These are harmless no-ops on Linux and are not part of the product — ignore them.
