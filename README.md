# LegalAI

Backend for an Egyptian Legal AI platform, built with ASP.NET Core on .NET 8 using Clean Architecture.

## Projects

- `LegalAI.Core`: domain concepts and rules.
- `LegalAI.Application`: use cases and abstractions.
- `LegalAI.Infrastructure`: persistence and external integrations.
- `LegalAI.API`: HTTP API and composition root.

Feature implementation will be added incrementally.

## Local database

Copy `.env.example` to `.env`, replace the development password, then run:

```powershell
docker compose up -d
```

PostgreSQL 16 runs with the pgvector extension available. The API connection string is stored with .NET User Secrets and is never committed.

Configure local API secrets before running the application:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=legalai;Username=legalai;Password=your-local-password" --project src/LegalAI.API
dotnet user-secrets set "Jwt:SigningKey" "use-a-random-signing-key-with-at-least-32-characters" --project src/LegalAI.API
```

## Create the initial admin

Admin registration is not exposed through a public API. Configure the initial admin with User Secrets:

```powershell
dotnet user-secrets set "AdminBootstrap:Enabled" "true" --project src/LegalAI.API
dotnet user-secrets set "AdminBootstrap:FullName" "System Administrator" --project src/LegalAI.API
dotnet user-secrets set "AdminBootstrap:Email" "admin@example.com" --project src/LegalAI.API
dotnet user-secrets set "AdminBootstrap:Password" "replace-with-a-strong-password" --project src/LegalAI.API
```

Run the API once to create the account, then disable bootstrap and remove its password:

```powershell
dotnet user-secrets set "AdminBootstrap:Enabled" "false" --project src/LegalAI.API
dotnet user-secrets remove "AdminBootstrap:Password" --project src/LegalAI.API
```

Never add real admin credentials to `appsettings.json`, `.env`, or Git.
