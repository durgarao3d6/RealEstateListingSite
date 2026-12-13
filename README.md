# Logili · లోగిలి

A local South Indian property marketplace and staff enquiry desk. Browse twelve fictional listings, inspect consenting sessions and save unverified callback requests. There is no OTP, messaging or paid API integration.

## Run the demo

Read [prerequisites, setup and the five-minute walkthrough](docs/local-demo.md) first. Use Bash, OpenSSL, Docker Compose v2 with SQL Server Developer on x64, .NET 10 SDK and Node.js 24. Start from the repository root.

```bash
bash scripts/start.sh
```

Open the [buyer site](http://127.0.0.1:3000) and [staff portal](http://127.0.0.1:5173/staff/). Sign in with STAFF_PASSWORD from the generated local .env. Use fictional data only. The demo is bound to loopback and requires no visitor login.

## For the team

- [MVP scope and linked issues](docs/mvp-scope.md)
- [Delivery plan and implementation notes](PLAN.md)
- [Backend architecture and decision records](docs/backend-architecture.md)
- [Current MVP requirements and acceptance evidence](prd.md)
- [Original stakeholder brief](docs/archive/original-prd.md) and [production design](docs/production-design.md)
- [Contributor instructions](AGENTS.md)
- [Build and acceptance workflow](.github/workflows/verify.yml)

The solution contains two MVC APIs, a reserved worker, five infrastructure projects, shared layers and tests. The public site uses Next.js. The staff client uses React and Vite. The demo uses two SQL Server databases, versioned SQL scripts, direct event writes and manual dashboard refresh. Production identity, background delivery and verified leads are future work.

## Verify a change

```bash
dotnet build backend/Logili.sln -c Release
dotnet test backend/Logili.sln -c Release --no-build
for app in web admin; do
  npm --prefix apps/$app ci
  npm --prefix apps/$app run typecheck
  npm --prefix apps/$app run build
done
```

The workflow also runs SQL Server and browser checks. See the [demo runbook](docs/local-demo.md) for evidence and known limits.
