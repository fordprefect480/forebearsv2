#!/bin/sh
# Downloads the Gramps project's example tree (2.8 MB) for development.
# It goes in the ignored private folder because Gramps is GPL-licensed and this project is not.
set -eu

cd "$(dirname "$0")/.."
mkdir -p private
curl --fail --location --silent --show-error \
  --output private/example.gramps \
  https://raw.githubusercontent.com/gramps-project/gramps/v6.0.8/example/gramps/example.gramps
echo "Saved private/example.gramps"
