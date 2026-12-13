# Logili · లోగిలి

**First release** — Follow the [MVP scope](docs/mvp-scope.md) for the local demonstration. Capture unverified enquiries without OTP or paid integrations. Verified leads, external messaging and production identity are later milestones.

A South Indian property marketplace and first-party enquiry CRM. Concept B pairs editorial architecture with practical search. All demonstration inventory and contact records are fictional.

**New to the backend?** Start with the [team architecture guide](docs/backend-architecture.md) for the running scaffold, dependency diagram, request walkthroughs and failure scenarios.

Read [the delivery plan](PLAN.md) and [engineering and brand instructions](AGENTS.md) before contributing. Implementation follows in incremental commits.

## Controller scaffold checkpoint
Use .NET 10 SDK, Node 24 and npm. From the repository root run each command independently.

```sh
dotnet build backend/Logili.sln
dotnet test backend/Logili.sln
npm --prefix apps/web ci
npm --prefix apps/web run build
npm --prefix apps/admin ci
npm --prefix apps/admin run build
```

Open the solution in Visual Studio or Rider. Logili.Api and Logili.Tracking.Api are separate ASP.NET Core hosts. Logili.Worker is a Worker Service. Domain, Contracts, Application and Presentation sit alongside five module-specific Infrastructure libraries. [ADR 002](docs/decisions/002-module-boundaries.md) defines the allowed edges. Tests live under backend/tests. The Next.js public app and Vite staff app have independent entry points, configs and lockfiles. Start each with npm run dev in its directory. Staff routes use /staff/.

See [the architecture guide](docs/backend-architecture.md) for the current dependency graph and first feature walkthrough. This is a scaffold. Only process liveness is implemented. There is no live database, user authentication, telemetry or product UI at this checkpoint. The previous prototype is retained in Git history only.

Run these commands in separate terminals.

```sh
dotnet run --project backend/src/Logili.Api
dotnet run --project backend/src/Logili.Tracking.Api
dotnet run --project backend/src/Logili.Worker
npm --prefix apps/web run dev
npm --prefix apps/admin run dev
```

Check [marketplace health](http://localhost:5100/health), [tracking health](http://localhost:5101/health), [public shell](http://localhost:3000) and [staff shell](http://localhost:5173/staff/). The worker waits for shutdown. Architecture tests check layer boundaries. Integration tests boot both hosts. Unit tests exercise whole-paise INR amounts. The five EF contexts have no entities or database registrations yet.
