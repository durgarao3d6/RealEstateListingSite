# Local demonstration

Use an x64 Linux environment or WSL2, Docker Compose v2, OpenSSL, Bash, .NET 10 SDK and Node 24. Use fictional data only. The SQL Server Developer image is for development and testing. Review its licence before starting. The local compose file sets ACCEPT_EULA to Y.

From the repository root run these commands.

```sh
bash scripts/configure.sh
bash scripts/database.sh
```

Keep the generated .env private and keep it with the volume. Reapply the numbered SQL migrations with the database script. Each script must tolerate replay. Catalogue runs before CRM because of its property reference. The scripts are the migration source for this MVP. API startup never modifies schemas. The integration check verifies fixture counts and denial of cross-database access.

Use `docker compose down` to stop without deleting records. For an intentional destructive reset of this demo only, `docker compose down -v` deletes the SQL volume. Run the database script again for a clean seed.
