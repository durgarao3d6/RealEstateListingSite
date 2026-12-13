# Local demonstration

Use an x64 Linux environment or WSL2, Docker Compose v2, OpenSSL, Bash, .NET 10 SDK and Node 24. Use fictional data only. The SQL Server Developer image is for development and testing. Review its licence before starting. The local compose file sets ACCEPT_EULA to Y.

From the repository root run these commands.

```sh
bash scripts/configure.sh
bash scripts/database.sh
```

Keep the generated .env private and keep it with the volume. Reapply the numbered SQL migrations with the database script. Each script must tolerate replay. Catalogue runs before CRM because of its property reference. The scripts are the migration source for this MVP. API startup never modifies schemas. The integration check verifies fixture counts and denial of cross-database access.

Use `docker compose down` to stop without deleting records. For an intentional destructive reset of this demo only, `docker compose down -v` deletes the SQL volume. Run the database script again for a clean seed.

## Start from a clean checkout

Use Node 24, Python 3.12 for optional browser checks and an x64 SQL Server compatible machine. Have at least 4 GB available to Docker. Check that ports 14339, 5100, 5101, 3000 and 5173 are free. From the repository root:

```bash
bash scripts/start.sh
```

This single command runs configuration and migration, builds the solution and both clients, then starts the local hosts. The first run downloads container images and development packages. It requires no paid keys. Wait for both web servers to start.

| Role | Local address |
| --- | --- |
| Buyer | [Find a home](http://127.0.0.1:3000) |
| Staff | [Sales desk](http://127.0.0.1:5173/staff/) |
| Core | [Liveness](http://127.0.0.1:5100/health) |
| Analytics | [Liveness](http://127.0.0.1:5101/health) |

Use the generated STAFF_PASSWORD value in the local .env for the single operator. No username is required. Keep the file out of screenshots and source control. The password is enabled only in Development. Use the addresses above consistently. Open the staff portal separately from the buyer tab.

## Five-minute script

1. Accept analytics in a fresh buyer browser. Filter Vijayawada to 3 BHK and ₹9000000. Open Krishna Terraces, return to results, view another home and return to Krishna Terraces. Stay active for 12 seconds, then switch tabs. Active seconds are estimated in one-second intervals, flushed approximately every ten active seconds and on hide.
2. Request a callback using a fictional name and buyer@example.invalid. Check both response permission and optional sharing. Save. A receipt indicates an unverified enquiry. No call or message goes out.
3. Sign in to the staff console. Refresh the inbox, open the request, check the repeat-view reason and timeline, choose Reviewing and save an internal note. Sessions shows pseudonymous visits independent of enquiries.
4. In a second fresh browser decline tracking and submit another request. Staff should see Unknown with no journey. Withdraw via Privacy choices in the first browser. Refresh the console. Both requests remain and the first timeline is hidden.
5. Stop with Ctrl+C and start again. Verify the note persists. When finished use docker compose down. Staff sessions are intentionally cleared on host restart.

## Verification and limits

Run the following against the running stack using fictional data. The test writes demonstration enquiries and captures screenshots. Keep the output private.

```bash
dotnet test backend/Logili.sln -c Release --no-build
python3 -m venv .venv
source .venv/bin/activate
python3 -m pip install playwright==1.56.0
python3 -m playwright install chromium
python3 scripts/demo.py
```

The database job in [Verify Logili](../.github/workflows/verify.yml) uses a disposable volume. It checks migrations, cross-database denial, filters, retries without Tracking, returning visits, staff workflow and note persistence after SQL restart. Download the logili-demo artifact for desktop and phone screenshots. The acceptance script is intended for disposable CI only, since it restarts SQL and advances a test session timestamp.

If setup fails, check docker compose ps and docker compose logs db. Keep the same .env when reusing a volume. A 401 on the staff API requires a fresh sign-in. If Analytics unavailable appears, check port 5101 and refresh. A failed withdrawal stops local collection immediately. Retry when online to invalidate the server grant.

This is a local demonstration with a single operator. Session reads are limited to the latest 100 sessions and the first 500 events per timeline. Active time is approximate. A shared browser does not prove identity. The console updates on refresh. The 30-day access window is not a physical purge job. Do not collect real personal details or expose this configuration to the internet.
