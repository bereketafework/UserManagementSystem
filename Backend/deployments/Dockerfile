# syntax=docker/dockerfile:1
# =============================================================================
# FILE    : deployments/Dockerfile
# PURPOSE : Builds the production container image of the service.
# HOW     : Multi-stage build
#             1. build stage  (.NET SDK)   restore -> publish Release
#             2. runtime stage (ASP.NET)   only the published output
# WHY     : - Copying *.csproj / *.props first and restoring BEFORE copying
#             the source lets Docker cache the restore layer -> fast rebuilds.
#           - The runtime image has no SDK/source code -> smaller & safer.
#           - Every package comes from nuget.org, so no credentials are needed:
#               docker build -f deployments/Dockerfile -t <image> .
#             If you add a private feed later, pass its token as a BuildKit
#             SECRET (--secret) - never as a build-arg or ENV.
#           - HEALTHCHECK calls GET /health (mapped in Program.cs).
# =============================================================================

# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
ENV NUGET_PACKAGES=/src/.nuget/packages

COPY NuGet.config Directory.Build.props Directory.Packages.props .editorconfig user-management-service.sln ./
COPY src/Domain/*.csproj src/Domain/
COPY src/Application/*.csproj src/Application/
COPY src/Infrastructure/*.csproj src/Infrastructure/
COPY src/WebAPI/*.csproj src/WebAPI/
COPY tests/ArchitecturalTests/*.csproj tests/ArchitecturalTests/
COPY tests/WebApiTests/*.csproj tests/WebApiTests/

RUN dotnet restore user-management-service.sln

COPY . .
RUN dotnet publish src/WebAPI/WebAPI.csproj -c Release -o /app/publish --no-restore

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:80 \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 80

HEALTHCHECK --interval=30s --timeout=3s --retries=3 \
  CMD curl -f http://localhost:80/health || exit 1

ENTRYPOINT ["dotnet", "WebAPI.dll"]
