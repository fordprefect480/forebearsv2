#!/bin/bash
# Tests a SuperTool script on a temporary copy of the tree. The real tree is never opened.
# Usage: test-script.sh script [export file]
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
gramps="${GRAMPS:-/Applications/Gramps.app/Contents/MacOS/Gramps}"
supertool="$HOME/Library/Application Support/gramps/gramps60/plugins/SuperTool"
script="${1:-}"
export_file="${2:-$here/../../../private/family.gramps}"

stop() { echo "Stopped: $1" >&2; exit 1; }

[ -n "$script" ] || stop "pass the script to test."
[ -f "$script" ] || stop "$script is missing."
[ -f "$export_file" ] || stop "$export_file is missing."
[ -x "$gramps" ] || stop "Gramps is not at $gramps."
[ -d "$supertool" ] || stop "SuperTool is not installed in $supertool."
[ "$(awk '/^\[commit_changes\]/{getline; print; exit}' "$script")" = "False" ] || stop "commit_changes must be False in the script, so that it opens as a preview."

work="$(mktemp -d)"
work="$(cd "$work" && pwd -P)"
trap 'rm -rf "$work"' EXIT
# A separate settings folder, which also holds its own trees.
export GRAMPSHOME="$work/home"
mkdir -p "$GRAMPSHOME/gramps/gramps60/plugins"
cp -R "$supertool" "$GRAMPSHOME/gramps/gramps60/plugins/"
cp "$export_file" "$work/copy.gramps"
cp "$script" "$work/preview.script"
# The real run: tick "Commit changes", and turn on SAVE if the script has it.
awk '/^\[commit_changes\]/{print; getline; print "True"; next} /^SAVE = False[[:space:]]*$/{print "SAVE = True"; next} 1' "$script" > "$work/commit.script"

run_gramps() { "$gramps" -q -y "$@" > "$work/log.txt" 2>&1 || { cat "$work/log.txt" >&2; stop "Gramps failed."; }; }
save_copy() { run_gramps -O TestCopy -e "$work/$1.gramps" -f gramps; [ -s "$work/$1.gramps" ] || { cat "$work/log.txt" >&2; stop "Gramps did not export the copy."; }; }
run_script() {
  run_gramps -O TestCopy -a tool -p "name=SuperTool,script=$work/$1.script"
  if [ "$1" = preview ]; then grep '^\[' "$work/log.txt" | cut -c1-240 | sed -n '1,60p' || true; fi
  # SuperTool prints this line only when it reaches the end.
  grep '^Objects: ' "$work/log.txt" || { cat "$work/log.txt" >&2; stop "the script did not finish."; }
}

run_gramps -C TestCopy -i "$work/copy.gramps"
[ -n "$(find "$GRAMPSHOME" -name sqlite.db -print -quit)" ] || stop "the copy was not created in the temporary folder."
save_copy before

echo "== Preview (first 60 rows)"
run_script preview
save_copy previewed
python3 "$here/compare_exports.py" "$work/before.gramps" "$work/previewed.gramps" || stop "the preview saved changes. Put db.commit_ and db.add_ calls inside 'if SAVE:'."
echo "The preview saved nothing."

echo "== Real edit, on the copy"
run_script commit
save_copy after
if python3 "$here/compare_exports.py" "$work/before.gramps" "$work/after.gramps"; then
  echo "Warning: the script changed nothing."
fi
echo "Test finished. The copy has been deleted, and the real tree was not opened."
