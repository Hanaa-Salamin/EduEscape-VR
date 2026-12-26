# Deployment, CI/CD and API documentation (Phase 4)

```mermaid
flowchart LR
  PR[Pull request] --> CI[CI: lint, unit, integration, production image, Postman, browser tests]
  CI -->|merge to main, CI green| CD[CD]
  CD --> GHCR[Image in GitHub Container Registry]
  CD --> APP[Railway: app]
  APP --> DB[(Railway: MySQL)]
  Panel[Admin panel in the browser] -->|HTTPS| APP
  Quest[Meta Quest APK from GitHub Releases] -->|HTTPS| APP
```

Live: [admin panel](https://app-production-27529d7c.up.railway.app), [Swagger](https://app-production-27529d7c.up.railway.app/swagger).

## Production image
`Dockerfile` in the main folder has three stages: build the API (.NET SDK), build the admin panel (Node: minify), and a small
runtime that contains only the results. It runs as the user `app`, not root. The API serves the panel, so both have one address,
and the free plan needs only two services: `app` and MySQL. `docker-compose.yml` with nginx stays the development system.

Try it on this computer (own port and database, the development data is not touched):

```powershell
copy .env.production.example .env.production
```
```powershell
docker compose -p eduescape-prod -f docker-compose.prod.yml --env-file .env.production up -d --build --wait
```
Replace every `<...>` in `.env.production` before the second command. Then: panel http://localhost:8090, documentation http://localhost:8090/swagger.

## Secrets
No password, key or connection string is in the code or in the image. They come from `.env` (development), `.env.production`
(local test) and the hosting settings (live). Git ignores both files.

**The live server needs new passwords.** Older commits of this public repository contain the development ones.

## Pipelines
| File | Starts | Does |
|---|---|---|
| `.github/workflows/ci.yml` | Pull request to `main`, push to `main` | C# format check, ESLint, build with warnings as errors, unit tests, integration tests with MySQL, production image, Postman collection, browser tests |
| `.github/workflows/cd.yml` | CI finished green after a push to `main` | Publishes the image to GitHub Container Registry, deploys to Railway, waits until the new commit answers |

Unity is not built by GitHub Actions, because it needs a personal Unity licence there. The Unity tests run with `scripts/run-unity-tests.ps1`.

## Set up Railway (once)
A new account starts with a trial: $5 for 30 days, no card. When it ends, the services stop until the Free plan is chosen on
https://railway.com/workspace/plans and both services are deployed again. Free plan: $5 of use each month, 0.5 GB memory for each service.

1. Sign in at https://railway.com with GitHub and create an empty project.
2. **+ New > Database > MySQL**. Keep the name `MySQL`.
3. **+ New > Empty Service**, name it `app`. In **Variables > Raw Editor** paste this and replace every `<...>`:
   ```
   PORT=8080
   ConnectionStrings__Default=Server=${{MySQL.MYSQLHOST}};Port=${{MySQL.MYSQLPORT}};Database=${{MySQL.MYSQLDATABASE}};User=${{MySQL.MYSQLUSER}};Password=${{MySQL.MYSQLPASSWORD}};ConnectionIdleTimeout=60
   Jwt__Key=<random text of at least 32 characters>
   Seed__AdminUsername=admin
   Seed__AdminPassword=<new administrator password>
   Swagger__Enabled=true
   ```
   The administrator is created only at the first start. Changing the variable later does not change the password.
4. `app` > **Settings**: **Networking > Generate Domain**, port 8080. **Deploy > Healthcheck Path**: `/health`.
   Switch on **Serverless** for `app` and for `MySQL`: they sleep when idle, otherwise the credit does not last a month.
5. **Project Settings > Tokens**: create a token for `production`.
6. GitHub repository > **Settings > Secrets and variables > Actions**: secret `RAILWAY_TOKEN` (the token) and variable
   `PRODUCTION_URL` (the address with `https://`, without `/` at the end).

From then on every merge to `main` is deployed. Until step 6 is done, the job "Deploy to Railway" fails with a message that says so.
The old version stays online until `/health` of the new one answers.

## Release the Meta Quest APK
After the server is live, with Unity closed:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\release-apk.ps1 -PublicUrl https://app-production-27529d7c.up.railway.app -Version v1.0.0
```
Try the APK, then run it again with `-Publish` to put it in GitHub Releases.

## API documentation
- **Swagger:** `/swagger` on the server. All seven endpoints for both actors, headers, bodies and reply codes.
- **Postman:** `docs/postman/EduEscape-VR.postman_collection.json`, 23 requests. It changes content, so run it locally, not on the live server.

## Tests
| Check | Command |
|---|---|
| Unit and integration | `dotnet test backend/EduEscape.sln` |
| Browser (needs a running server and Chrome) | `dotnet test backend/EduEscape.E2E.Tests` with `E2E_BASE_URL` and `E2E_ADMIN_PASSWORD` set |

The browser test logs in, changes the Router text, checks that the player's API returns it and that a reloaded page shows it, and restores it.
