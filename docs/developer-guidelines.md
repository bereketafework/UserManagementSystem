<!--
  FILE    : docs/developer-guidelines.md
  PURPOSE : Team workflow and coding checklist for HST backend developers
            (environment setup, Copilot usage, coding standards, endpoint and
            validation checklists, migration ownership, commit messages).
  WHY     : Same guidelines across all HST services. Copied from
            hst-audit-service; service-specific sections removed.
-->

# Developer Workflow & Guidelines (Backend Team)

# 1. Environment Setup

Before starting backend work, ensure:

✔ GitHub Copilot extension installed  
✔ GitHub Copilot Chat installed  
✔ Logged in with company GitHub account  
✔ Inline suggestions enabled  
✔ C# completions enabled  
✔ Backend Template Project cloned (mandatory starting point)

---

# 2. Load Reference Material into Copilot

Before using Copilot to generate a module, paste into Copilot Chat:

✔ SDD Entity Definitions  
✔ Endpoint documentation (paths, params, response bodies)  
✔ Architecture rules & naming conventions  
✔ Template project folder structure  
✔ DTO → Entity mapping rules  
✔ Any field comparison table (UI vs SDD) if provided  

---

# 3. Copilot Prompts Examples

- Generate Full Module
- Generate EF Core Model + Config
- Generate Business Logic
- Generate Swagger Examples
- Generate AIP Tests

---

# 4. Coding Standards

✔ Follow Clean Architecture  
✔ Use DTO → Mapper → Entity flow  
✔ Use Repository Pattern  
✔ Use async/await  
✔ Use FluentValidation  
✔ Use Serilog  
✔ Use Global Exception Handling middleware  
✔ Maintain versioned entities if required  
✔ Follow SDD spelling exactly  

## Automatic Audit Metadata

The central context registration and tenant context factory attach
`AuditableEntitySaveChangesInterceptor` to synchronous and asynchronous EF Core
saves. It updates existing mapped audit properties, including those inherited
from `BaseEntity`; no schema migration is required.

- `CreatedAt` is filled with UTC time only when missing or default.
- `CreatedBy` is filled only when null or `Guid.Empty` and a user ID is available.
- Modified entities receive the current UTC `UpdatedAt` and, when available, `UpdatedBy`.
- `CreatedAt` and `CreatedBy` are excluded from updates.
- `MarkAsDeleted()` supplies `DeletedAt`; saving the modified entity fills a missing `DeletedBy` without replacing an explicit deleter.
- `CurrentUserAccessor.GetUserId()` reads `user_id`, falling back to `NameIdentifier`, and returns null for a missing or malformed ID. Required-user methods retain their validation behavior.

The interceptor does not populate `ScopeId` or convert physical deletes to soft
deletes. Without a current user, existing `UpdatedBy` values remain unchanged.
Raw SQL, `ExecuteUpdate`, and `ExecuteDelete` bypass save interception. Entities
without mapped audit columns, including central tenant records, are unaffected.
Manually constructed contexts must attach the interceptor through their options.

---

# 5. Inline Development Checklist

While writing code:

✔ Verify all Copilot suggestions match SDD spelling  
✔ Ensure DTO names are consistent  
✔ Ensure endpoint path correctness  
✔ Reject suggestions that:
- alter spelling  
- add/remove fields  
- break template architecture  

---

# 6. Endpoint Consistency Checklist

Each endpoint must:

✔ Match path from endpoint doc  
✔ Use parameters exactly as defined  
✔ Match response schema exactly  
✔ Include UI screen name comment in controller  
✔ Use correct HTTP status codes  
✔ Provide Swagger example responses  

---

# 7. Validation Checklist

Use FluentValidation to enforce:

✔ Required fields  
✔ Email/phone/ID formatting  
✔ Date ranges  
✔ Enum values  
✔ Logical business rules  
✔ UI validation rules  

---

# 8. Integration Checklist

For modules that trigger workflows/events:

✔ Generate event model  
✔ Add event publisher  
✔ Register in DI  
✔ Add Outbox handling (central or tenant DB)  

---

# 9. Before Committing Code

Every backend developer must ensure:

✔ Code follows template architecture  
✔ Field names match SDD EXACTLY  
✔ Endpoints match UI + endpoint doc  
✔ Swagger examples are correct  
✔ No missing/no extra fields  
✔ Tests run & pass  
✔ No commented code  
✔ Zero warnings  

---

# 10. Database Migration Ownership

When multiple teams are working on the same project, only one designated responsible person must create and apply all database migration changes.

Use git config to register the current migration owner in your local repository:

```bash
git config hooks.dbMigrationOwner "owner.name@hst-et.com"
```

Check the current migration owner:

```bash
git config --get hooks.dbMigrationOwner
```

Remove the migration owner (when ownership is no longer assigned):

```bash
git config --unset hooks.dbMigrationOwner
```

Exchange migration ownership to another developer:

```bash
git config hooks.dbMigrationOwner "new.owner@hst-et.com"
```

Team rule:

✔ Before creating migrations, verify `hooks.dbMigrationOwner` matches your company email  
✔ If ownership changes, update the value immediately and notify the team in the project channel  
✔ Never create migrations when the configured owner is someone else  

---

# 11. Sample Commit Message Categories

Use clear and consistent commit messages. Preferred format:

`<type>(<scope>): <short summary>`

Supported types by convention:

- `feat`: a new feature
- `fix`: a bug fix
- `docs`: documentation-only changes
- `style`: code style changes (formatting, whitespace, no logic changes)
- `refactor`: code changes that neither fix a bug nor add a feature
- `perf`: performance improvements
- `test`: adding or updating tests
- `chore`: maintenance tasks (tooling, configs, housekeeping)
- `ci`: CI/CD pipeline or workflow changes
- `build`: build system or dependency changes
- `revert`: revert a previous commit

Examples by category:

- `feat(order): add endpoint to create tenant order`
- `fix(tenant): resolve null reference in tenant context resolver`
- `docs(api): add Swagger response examples for order endpoints`
- `style(webapi): format controller imports and spacing`
- `refactor(application): split order handler into command and validator`
- `test(order): add API tests for order creation validation`
- `chore(envs): update test and development environment variables`
- `perf(infrastructure): optimize tenant DB connection lookup`
- `ci(pipeline): add build and test stages for WebAPI`
- `build(deps): upgrade MassTransit and Npgsql packages`
- `revert(order): revert order status transition rule change`
