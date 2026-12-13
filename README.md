# Logili · లోగిలి

A South Indian property marketplace and first-party enquiry CRM. Concept B pairs editorial architecture with practical search. All demonstration inventory and contact records are fictional.

Read [the delivery plan](PLAN.md) and [engineering and brand instructions](AGENTS.md) before contributing. Implementation follows in incremental commits.

## Scaffold checkpoint
Use .NET 10 SDK, Node 24 and npm. From the repository root run each command independently.

```sh
dotnet build backend/Logili.sln
dotnet test backend/Logili.sln
npm --prefix apps/web ci
npm --prefix apps/web run build
npm --prefix apps/admin ci
npm --prefix apps/admin run build
```

Open the solution in Visual Studio or Rider. Logili.Api and Logili.Tracking.Api are separate ASP.NET Core hosts. Logili.Worker is a Worker Service. Domain, Contracts, Application, Infrastructure and Presentation are class libraries. Tests live under backend/tests. The Next.js public app and Vite staff app have independent entry points, configs and lockfiles. Start each with npm run dev in its directory. Staff routes use /staff/.
