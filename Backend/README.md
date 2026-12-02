<!--
  FILE    : README.md
  PURPOSE : Entry point for the Multi-Tenant User Management Service:
            overview, configuration via User Secrets, and API workflow.
-->

# Multi-Tenant User Management Service (Clean Architecture · .NET 10)

A multi-tenant user management microservice built on Clean Architecture, database-per-tenant (`<CompanyName>Db`), One-Time Password (OTP) onboarding over SMTP, and HS256 JWT authentication.

> **Architecture reference:** see [STRUCTURE.md](STRUCTURE.md) and [docs/developer-guidelines.md](docs/developer-guidelines.md).

## Key Features

| Area | Included |
|---|---|
| Public Company Registration | `POST /user-management-service/central/public/api/v1/tenants/register` creates an isolated `<CompanyName>Db` PostgreSQL database (e.g. `"Acme Trading"` → `AcmeTradingDb`), seeds the initial company admin user, and emails a 24h One-Time Password (OTP) |
| OTP Password Setup & Login | Public `POST .../auth/change-password` sets a permanent password from the OTP; `POST .../auth/login` handles both OTP logins (`requiresPasswordChange: true` with restricted token) and full JWT issuance. Both identify the company by **name** (`companyName`, case-insensitive) |
| Tenant User Management | Protected CRUD + resend-OTP endpoints under `.../users`; every newly registered user receives an email naming their company (the name they sign in with) and their OTP |
| Company Branding | `GET/PUT/DELETE .../company/branding` and `PUT/DELETE .../company/branding/logo` (protected; any user can read, company admins change). One row per company in its own database (`CompanyBranding` table): display name, tagline, welcome message, brand colour, sidebar style, corner radius, font, density, default light/dark mode, support email/URL and a logo (PNG/JPEG/WEBP/SVG ≤ 512 KB, real bytes checked, unsafe SVG rejected). The SPA applies it for every user of the company on sign-in. **Existing company databases need the `AddCompanyBranding` migration: run `make migrate-tenant-dev`** (or `dotnet run --project src/WebAPI -- migrate-all-tenants`); new companies get it automatically |
| Tenant Resolution | Clients never send or receive a tenant id. Sign-in resolves the company from its name (an unknown or inactive company fails exactly like a wrong password); protected endpoints use **only** the JWT `tenant_id` claim, so a user can never reach another company's data (`?tenantId=` / `X-Tenant-Id` are ignored) |
| Email Delivery | MailKit SMTP configured via `Email:*` settings from a single configured sender address (`Email:FromAddress`), with a Development log fallback when SMTP secrets are placeholders |

## First Run

1. Ensure PostgreSQL is running.
2. Configure your **local** secrets in `.NET User Secrets` (never commit real passwords in `appsettings.*.json`):
   ```powershell
   dotnet user-secrets set "ConnectionStrings:CentralDatabase" "Host=localhost;Port=5432;Database=user_management_service_central_dev_db;Username=postgres;Password=<your-postgres-password>" --project src/WebAPI
   dotnet user-secrets set "TenantDatabase:Password" "<your-postgres-password>" --project src/WebAPI
   dotnet user-secrets set "RabbitMQ:Enabled" "false" --project src/WebAPI
   dotnet user-secrets set "Jwt:SecretKey" "<your-at-least-32-char-secret>" --project src/WebAPI
   dotnet user-secrets set "Email:FromAddress" "<your-email@gmail.com>" --project src/WebAPI
   dotnet user-secrets set "Email:SmtpHost" "smtp.gmail.com" --project src/WebAPI
   dotnet user-secrets set "Email:SmtpPort" "587" --project src/WebAPI
   dotnet user-secrets set "Email:Username" "<your-email@gmail.com>" --project src/WebAPI
   dotnet user-secrets set "Email:Password" "<your-smtp-app-password>" --project src/WebAPI
   ```
3. Apply central migrations:
   ```powershell
   dotnet ef database update --context CentralDbContext --project src/Infrastructure --startup-project src/WebAPI -- --environment Development
   ```
4. Run the API:
   ```powershell
   dotnet run --project src/WebAPI --launch-profile WebAPI-Dev
   ```
   Open Swagger at **https://localhost:9501/user-management-service/swagger**.
5. Onboarding flow (also in `src/WebAPI/WebAPI.http`). One email = one global account that can belong to
   several companies, with different roles in each; a company only gets the permissions of the products
   (ERP / LMS / EMR) it subscribes to. Design and full contract: [docs/multi-tenant-access.md](docs/multi-tenant-access.md).
   * **Register a company:** `POST /user-management-service/central/public/api/v1/tenants/register` with `{ "companyName": "Acme Trading", "companyEmail": "admin@acmetrading.com", "products": ["erp", "lms"] }` → `201 { companyName, adminEmail, products, message }`. A new email receives a one-time password; an email that already has an account is told to sign in with its existing password (the same person registering another company).
   * **Choose a password:** `POST /user-management-service/tenant/public/api/v1/auth/change-password` with `{ "email": "...", "currentPassword": "<otp>", "newPassword": "<strong-password>" }`.
   * **Login:** `POST /user-management-service/tenant/public/api/v1/auth/login` with `{ "email": "...", "password": "...", "companyName": "Acme Trading" }` (`companyName` optional). With one company (or a company name) you get an access token; with several you get `requiresWorkspaceSelection: true` and pick one with `POST /tenant/protected/api/v1/account/workspaces/select { "companyName": "..." }` - the same call switches companies later without the password.
   * **Company endpoints** (`Authorization: Bearer <token>`): `/users`, `/roles`, `/access/me`, `/access/permissions`, `/company/branding` under `/user-management-service/tenant/protected/api/v1`. They are authorized by permission (`platform.users.manage`, `platform.roles.manage`, ...) evaluated live from the caller's roles in that company and the company's subscriptions.
   * **Subscriptions (platform operator):** `GET|PUT|DELETE /user-management-service/central/internal/api/v1/tenants/{tenantId}/subscriptions/{product}` with header `X-Api-Key: <PlatformOperator:ApiKey>` (disabled while the key is empty or `CHANGE_ME`).

## Daily Commands

| Command | What it does |
|---|---|
| `dotnet build user-management-service.sln --configuration Release -warnAsError` | Strict zero-warning build |
| `dotnet format user-management-service.sln --verify-no-changes --no-restore` | Verify `.editorconfig` formatting |
| `dotnet test tests/ArchitecturalTests/ArchitecturalTests.csproj --configuration Release` | Architectural layer & convention tests |
| `dotnet test user-management-service.sln --configuration Release` | All tests (set `ConnectionStrings__CentralDatabase` and `TenantDatabase__Password` for PostgreSQL API tests) |
| `dotnet list user-management-service.sln package --vulnerable --include-transitive` | Check NuGet packages for vulnerabilities |
