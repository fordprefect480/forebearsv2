#!/bin/bash
# Rebuilds the owner's website. Usage: rebuild.sh [photos folder]
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../../.."
export_file=private/family.gramps
settings=private/settings.json

stop() { echo "Stopped, and nothing was changed: $1" >&2; exit 1; }

# Exports may be compressed or plain.
read_export() { gzip -dc "$export_file" 2>/dev/null || cat "$export_file"; }

count_images() { if [ -d site/media ]; then find site/media -type f | wc -l | tr -d ' '; else echo 0; fi; }

[ -f "$export_file" ] || stop "$export_file is missing."
[ -f "$settings" ] || stop "$settings is missing."

media="${1:-$(read_export | sed -n 's:.*<mediapath>\(.*\)</mediapath>.*:\1:p')}"
[ -n "$media" ] || stop "the Gramps export does not name a media folder. Pass the photos folder as an argument."
media="${media/#\~/$HOME}"
[ -d "$media" ] || stop "the photos folder is missing: $media"
[ -n "$(find "$media" -type f \( -iname '*.jpg' -o -iname '*.jpeg' -o -iname '*.png' \) -print -quit)" ] || stop "the photos folder has no JPEG or PNG files: $media"

before=$(count_images)
echo "Photos folder: $media"
dotnet run --project src/Forebears.Generator -- build --input "$export_file" --settings "$settings" --media "$media"
after=$(count_images)

echo "Image files: $after (before: $before)"
if [ "$after" -lt "$before" ]; then
  echo "Warning: there are fewer image files than before. Check that the photos folder is complete."
fi
