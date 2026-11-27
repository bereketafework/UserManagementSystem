#!/usr/bin/env bash
# =============================================================================
# FILE    : rename-template.sh
# PURPOSE : Same as rename-template.ps1 for Linux / macOS / Git Bash.
#           Replaces  template-service -> <your-service>
#                     template_service -> <your_service>
#           in every text file and renames files containing the placeholder.
# USAGE   : ./rename-template.sh inventory-service
# RUN ONCE right after copying the template, then delete both rename scripts.
# =============================================================================
set -euo pipefail

NAME="${1:?Usage: ./rename-template.sh <service-name>   e.g. inventory-service}"
if ! printf '%s' "$NAME" | grep -Eq '^[a-z][a-z0-9-]+$'; then
  echo "Service name must be lowercase kebab-case, e.g. inventory-service" >&2
  exit 1
fi
SNAKE="${NAME//-/_}"
ROOT="$(cd "$(dirname "$0")" && pwd)"

find "$ROOT" -type f \
  -not -path '*/.git/*' -not -path '*/bin/*' -not -path '*/obj/*' \
  -not -name 'rename-template.*' \
  \( -name '*.cs' -o -name '*.csproj' -o -name '*.props' -o -name '*.sln' -o -name '*.json' \
     -o -name '*.yml' -o -name '*.md' -o -name '*.sh' -o -name '*.http' -o -name '*.config' \
     -o -name 'Makefile' -o -name 'Dockerfile' \) -print0 |
while IFS= read -r -d '' file; do
  if grep -q -e 'template-service' -e 'template_service' "$file"; then
    sed -i.bak -e "s/template-service/${NAME}/g" -e "s/template_service/${SNAKE}/g" "$file" && rm -f "$file.bak"
    echo "Updated  ${file#"$ROOT"/}"
  fi
done

find "$ROOT" -depth -name '*template-service*' -not -path '*/.git/*' | while IFS= read -r path; do
  mv -n "$path" "$(dirname "$path")/$(basename "$path" | sed "s/template-service/${NAME}/g")"
  echo "Renamed  ${path#"$ROOT"/}"
done

echo "Done. Service is now '${NAME}'. Next: dotnet restore && make build"
