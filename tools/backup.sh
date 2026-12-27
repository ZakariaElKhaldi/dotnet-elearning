#!/usr/bin/env bash
set -euo pipefail
umask 077
directory="${1:?Provide a private backup directory outside the checkout}"
mkdir -p "$directory"
file="$(mktemp "$directory/elearning-$(date -u +%Y%m%dT%H%M%SZ)-XXXXXX")"
docker compose exec -T db pg_dump -U postgres -Fc elearning > "$file"
docker compose exec -T db pg_restore --list < "$file" > /dev/null
mv "$file" "$file.dump"
printf 'Verified archive directory for %s\n' "$file.dump"
