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

## Password recovery email

Password recovery uses SMTP through MailKit. Keep SMTP credentials in User Secrets:

```powershell
dotnet user-secrets set "Smtp:Enabled" "true" --project src/LegalAI.API
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project src/LegalAI.API
dotnet user-secrets set "Smtp:Port" "587" --project src/LegalAI.API
dotnet user-secrets set "Smtp:UseSsl" "false" --project src/LegalAI.API
dotnet user-secrets set "Smtp:Username" "your-email@gmail.com" --project src/LegalAI.API
dotnet user-secrets set "Smtp:Password" "your-provider-app-password" --project src/LegalAI.API
dotnet user-secrets set "Smtp:FromEmail" "your-email@gmail.com" --project src/LegalAI.API
dotnet user-secrets set "Smtp:FromName" "LegalAI" --project src/LegalAI.API
dotnet user-secrets set "PasswordReset:FrontendUrl" "https://your-client/reset-password" --project src/LegalAI.API
```

For Gmail, use an App Password rather than the Google account password. The reset token expires after 30 minutes by default. Password recovery endpoints are rate limited, do not reveal whether an email is registered, and revoke existing sessions after a successful reset.
