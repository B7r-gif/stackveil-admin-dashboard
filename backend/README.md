# StackVeil backend

ASP.NET Core 8 Web API organized as Clean Architecture:

- `StackVeil.Domain`: domain entities, role/permission identifiers, and status enums.
- `StackVeil.Application`: use-case contracts, request/response DTOs, validation, and persistence abstractions.
- `StackVeil.Infrastructure`: PostgreSQL/EF Core, migrations, session management, and development seed data.
- `StackVeil.API`: HTTP controllers, JWT policies, SignalR hub, Swagger, CORS, health endpoints, and logging.

## Local Docker run

1. Copy `infra/docker/.env.example` to `infra/docker/.env` and replace all placeholder values. The signing key must be at least 32 UTF-8 bytes.
2. From the workspace root, run `docker compose --env-file infra/docker/.env -f infra/docker/docker-compose.yml up --build`.
3. Open `http://localhost:8080/swagger` for the development API docs. The seed administrator email is configured by `DEMO_ADMIN_EMAIL`; its password is the local value in `DEMO_ADMIN_PASSWORD`.

The compose stack is a local development configuration: it enables migrations and demo data, uses a local PostgreSQL volume, and exposes the API over HTTP. Do not deploy it as a production topology. Production must use HTTPS, a managed secret store, a database account with least privilege, restricted origins, durable data-protection/secret management, and a deployment-controlled migration step.

## Running without Docker

Configure these environment variables before starting the API:

- `ConnectionStrings__Default`: PostgreSQL connection string.
- `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__SigningKey` (minimum 32 UTF-8 bytes).
- `Cors__AllowedOrigins__0`: exact SPA origin; add further indexed values for additional approved origins.
- Optionally `Database__ApplyMigrationsOnStartup=true` to apply migrations at startup. The default is false.
- For development seed data only, set `DemoSeed__Enabled=true`, `ASPNETCORE_ENVIRONMENT=Development`, `DemoSeed__AdminEmail`, and `DemoSeed__AdminPassword`.

Then run `dotnet run --project backend/src/StackVeil.API/StackVeil.API.csproj`. Set values through environment variables, user secrets, or an external secret provider; never put real credentials in appsettings or checked-in environment files.

## API surface

- `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /api/auth/me`
- `GET /api/dashboard/summary`
- `GET/POST /api/clients`, `GET /api/clients/{id}`
- `GET/POST /api/projects`, `GET /api/projects/{id}`
- `GET /api/users`, `GET /api/users/{id}`, `GET /api/users/roles`, `POST /api/users`
- `PUT /api/users/{id}/roles`, `PATCH /api/users/{id}/status`
- `GET /api/team-members`, `GET /api/sprints`
- `GET/POST /api/tasks`, `GET /api/tasks/{id}`, `PATCH /api/tasks/{id}/status`
- `GET/POST /api/tickets`, `GET /api/tickets/{id}`, `PATCH /api/tickets/{id}/status`
- `GET/POST /api/invoices`, `GET /api/invoices/{id}`, `PATCH /api/invoices/{id}/status`
- `GET /api/notifications`, `PATCH /api/notifications/{id}/read`
- `GET /api/audit-logs`
- `GET /health/live`, `GET /health/ready`
- Authenticated SignalR endpoint: `/hubs/notifications`

List endpoints return a bounded page (`page`, `pageSize`; maximum page size 100). Enum values use their symbolic string names in JSON request and response bodies. Access tokens are short-lived JWTs. Refresh tokens are random, persisted only as SHA-256 hashes, rotated on refresh, and delivered solely in an HttpOnly, Secure cookie. Cookie refresh/logout requests require an allowed `Origin`; CORS is exact-origin and credentialed. RBAC policies are backed by seeded roles and explicit permissions. Development admin/demo records are created only when explicitly enabled and a seed password is provided.

User administration is restricted by the `users.manage` permission, validates assigned built-in roles, prevents deactivation of the final active administrator, and revokes refresh sessions on deactivation. Invoice creation enforces the client/project relationship and database amount bounds; status updates follow explicit one-way lifecycle transitions. Password recovery endpoints are not enabled because no email-delivery provider was specified; do not expose reset tokens through logs or API responses.

## Database and migrations

The initial EF Core migration is in `src/StackVeil.Infrastructure/Persistence/Migrations`. It follows the Phase 1 reference schema in `../database/schema.sql`. Migrations are created with the repository-local `dotnet-ef` tool declared in `dotnet-tools.json`, for example:

```powershell
Set-Location backend
dotnet tool restore
dotnet ef migrations add MigrationName --project src/StackVeil.Infrastructure/StackVeil.Infrastructure.csproj --startup-project src/StackVeil.API/StackVeil.API.csproj --output-dir Persistence/Migrations
```

Audit records are not exposed for mutation. Configure the production application database role without UPDATE/DELETE privileges on `audit_logs`; redact secrets before storing structured audit details. The current model is single-organization, as defined in the Phase 1 design.

## Deliberate compatibility decisions

The brief pins .NET 8; this backend targets `net8.0`. .NET 8 reached end of support on November 10, 2026, so move to a supported .NET release before production deployment.

The brief also named AutoMapper. AutoMapper 12.0.1 produced current high-severity NuGet advisories, while patched releases require a commercial license for commercial use. Rather than ship a vulnerable or unlicensed dependency, this backend uses explicit LINQ projections and mapping code. FluentValidation remains in use for request validation.
