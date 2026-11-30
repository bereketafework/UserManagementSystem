# User Management Service

Multi-tenant user management: companies register, get their own database, and
their administrators manage users who sign in with one-time passwords.

| Folder | What | Stack | Docs |
|--------|------|-------|------|
| [`Backend/`](Backend/) | REST API, central + per-tenant PostgreSQL databases, RabbitMQ outbox, email | .NET 10, EF Core, MediatR, MassTransit | [Backend/README.md](Backend/README.md), [Backend/STRUCTURE.md](Backend/STRUCTURE.md) |
| [`Frontend/`](Frontend/) | Web app: company registration, sign-in, users, settings | Vue 3, TypeScript, Vite, Tailwind CSS v4, Reka UI, TanStack Query/Table, Pinia | [Frontend/README.md](Frontend/README.md) |

## Run locally

Prerequisites: .NET 10 SDK, Node.js 20+, PostgreSQL (and RabbitMQ for messaging).

```bash
# 1. Backend API  ->  http://localhost:9500 / https://localhost:9501
cd Backend
dotnet watch --project src/WebAPI/WebAPI.csproj run --launch-profile WebAPI-Dev

# 2. Frontend     ->  http://localhost:5173 (proxies API calls to the backend)
cd Frontend
npm install
npm run dev
```

> **Path note:** Vite cannot run from a folder path that contains `#`
> (for example `D:\Projects\C#\...`). Clone or move the repository to a path
> without `#` before running the frontend.

## Repository layout

```
.
├── .github/workflows/ci.yml   # CI: backend build + tests, frontend lint + build
├── .githooks/                 # pre-commit / pre-push (run `make -C Backend hooks` once)
├── Backend/                   # .NET solution (src/, tests/, deployments/, docs/, Makefile)
└── Frontend/                  # Vue app
```

Backend commands (`make build`, `make test`, migrations, Docker deploy) run from
`Backend/`, for example `cd Backend && make test`.
