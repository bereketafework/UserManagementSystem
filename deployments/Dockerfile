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
#           - The HST NuGet PAT is passed as a BuildKit SECRET (never stored in
#             an image layer):
#               docker build --secret id=hst_nuget_pat,env=HST_NUGET_PAT \
#                 -f deployments/Dockerfile -t <image> .
#           - HEALTHCHECK calls GET /health (mapped in Program.cs).
# =============================================================================

# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
ENV NUGET_PACKAGES=/src/.nuget/packages

COPY NuGet.config Directory.Build.props Directory.Packages.props .editorconfig template-service.sln ./
COPY src/Domain/*.csproj src/Domain/
COPY src/Application/*.csproj src/Application/
COPY src/Infrastructure/*.csproj src/Infrastructure/
COPY src/WebAPI/*.csproj src/WebAPI/
COPY tests/ArchitecturalTests/*.csproj tests/ArchitecturalTests/
COPY tests/WebApiTests/*.csproj tests/WebApiTests/

RUN --mount=type=secret,id=hst_nuget_pat \
    HST_NUGET_PAT="$(cat /run/secrets/hst_nuget_pat)" dotnet restore template-service.sln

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
