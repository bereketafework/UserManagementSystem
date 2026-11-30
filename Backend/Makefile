# =============================================================================
# FILE    : Makefile
# PURPOSE : Short, documented commands for build, test, formatting, migrations,
#           local execution, git hooks and package auditing.
# WHY     : Keeps day-to-day dotnet and EF Core commands consistent across
#           developers and with the repository git hooks.
# USE     : Run `make help` to list available targets.
# =============================================================================

SOLUTION := user-management-service.sln
WEBAPI_PROJECT := src/WebAPI/WebAPI.csproj
INFRASTRUCTURE_PROJECT := src/Infrastructure/Infrastructure.csproj

.DEFAULT_GOAL := help
.PHONY: help restore clean build build-strict test format format-check hooks
.PHONY: add-central-migration add-tenant-migration
.PHONY: migrate-central-dev migrate-central-staging migrate-central-prod
.PHONY: migrate-tenant-dev migrate-tenant-staging migrate-tenant-prod
.PHONY: run-dev watch-dev run-test run-staging run-prod audit audit-strict

help:
	@echo Available targets:
	@echo   make restore                     Restore solution dependencies
	@echo   make clean                       Clean build outputs
	@echo   make build                       Build the solution
	@echo   make build-strict                Build with warnings as errors
	@echo   make test                        Run tests and collect XPlat coverage
	@echo   make format                      Format code
	@echo   make format-check                Verify formatting
	@echo   make hooks                       Enable the repository git hooks
	@echo   make add-central-migration NAME=X  Add a CentralDbContext migration
	@echo   make add-tenant-migration NAME=X   Add a TenantDbContext migration
	@echo   make migrate-central-dev         Apply central migrations in Development
	@echo   make migrate-tenant-dev          Apply tenant migrations in Development
	@echo   make audit                       List vulnerable packages
	@echo   make audit-strict                Run the vulnerable-package audit

restore:
	dotnet restore $(SOLUTION)

clean:
	dotnet clean $(SOLUTION)

build:
	dotnet build $(SOLUTION)

build-strict:
	dotnet build $(SOLUTION) --configuration Release -warnAsError

test:
	dotnet test $(SOLUTION) --configuration Release --collect:"XPlat Code Coverage" --results-directory TestResults

format:
	dotnet format $(SOLUTION)

format-check:
	dotnet format $(SOLUTION) --verify-no-changes --no-restore

hooks:
	git config core.hooksPath .githooks
	@echo "Git hooks enabled via core.hooksPath=.githooks"

add-central-migration:
	$(if $(strip $(NAME)),,$(error NAME is required: make add-central-migration NAME=InitialCreate))
	dotnet ef migrations add "$(NAME)" \
		--context CentralDbContext \
		--project $(INFRASTRUCTURE_PROJECT) \
		--startup-project $(WEBAPI_PROJECT) \
		--output-dir Central/Database/Migrations \
		-- --environment Development

add-tenant-migration:
	$(if $(strip $(NAME)),,$(error NAME is required: make add-tenant-migration NAME=InitialCreate))
	dotnet ef migrations add "$(NAME)" \
		--context TenantDbContext \
		--project $(INFRASTRUCTURE_PROJECT) \
		--startup-project $(WEBAPI_PROJECT) \
		--output-dir MultiTenants/Database/Migrations \
		-- --environment Development

migrate-central-dev:
	dotnet ef database update \
		--context CentralDbContext \
		--project $(INFRASTRUCTURE_PROJECT) \
		--startup-project $(WEBAPI_PROJECT) \
		-- --environment Development

migrate-central-staging:
	dotnet ef database update \
		--context CentralDbContext \
		--project $(INFRASTRUCTURE_PROJECT) \
		--startup-project $(WEBAPI_PROJECT) \
		-- --environment Staging

migrate-central-prod:
	dotnet ef database update \
		--context CentralDbContext \
		--project $(INFRASTRUCTURE_PROJECT) \
		--startup-project $(WEBAPI_PROJECT) \
		-- --environment Production

migrate-tenant-dev:
	dotnet run --project $(WEBAPI_PROJECT) --launch-profile WebAPI-Dev -- migrate-all-tenants

migrate-tenant-staging:
	dotnet run --project $(WEBAPI_PROJECT) --launch-profile WebAPI-Staging -- migrate-all-tenants

migrate-tenant-prod:
	dotnet run --project $(WEBAPI_PROJECT) --launch-profile WebAPI-Prod -- migrate-all-tenants

run-dev:
	dotnet run --project $(WEBAPI_PROJECT) --launch-profile WebAPI-Dev

watch-dev:
	dotnet watch --project $(WEBAPI_PROJECT) run --launch-profile WebAPI-Dev

run-test:
	dotnet run --project $(WEBAPI_PROJECT) --launch-profile WebAPI-Test

run-staging:
	dotnet run --project $(WEBAPI_PROJECT) --launch-profile WebAPI-Staging

run-prod:
	dotnet run --project $(WEBAPI_PROJECT) --launch-profile WebAPI-Prod

audit:
	dotnet list $(SOLUTION) package --vulnerable --include-transitive

audit-strict:
	dotnet list $(SOLUTION) package --vulnerable --include-transitive
