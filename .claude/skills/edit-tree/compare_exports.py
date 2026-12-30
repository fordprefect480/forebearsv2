#!/usr/bin/env python3
"""Lists the records that differ between two Gramps exports, ignoring their "last changed" times.

Usage: compare_exports.py before after [--quiet]. Exits with 1 if anything differs.
"""
import difflib
import gzip
import sys
import xml.etree.ElementTree as ET

LIMIT = 60


def read(path):
    with open(path, "rb") as file:
        data = file.read()
    if data[:2] == b"\x1f\x8b":
        data = gzip.decompress(data)
    records = {}
    for section in ET.fromstring(data):
        for record in section:
            handle = record.get("handle")
            if not handle:
                continue
            changed = record.attrib.pop("change", None)
            for element in record.iter():
                element.tag = element.tag.split("}")[-1]
                element.tail = None
            ET.indent(record)
            name = f"{record.tag} {record.get('id') or record.get('name') or handle}"
            records[handle] = (name, ET.tostring(record, encoding="unicode").splitlines(), changed)
    return records


before, after = read(sys.argv[1]), read(sys.argv[2])
quiet = "--quiet" in sys.argv
added = [h for h in after if h not in before]
removed = [h for h in before if h not in after]
changed = [h for h in after if h in before and after[h][1] != before[h][1]]
touched = [h for h in after if h in before and after[h][1] == before[h][1] and after[h][2] != before[h][2]]

if not quiet:
    print(f"Records added: {len(added)}. Removed: {len(removed)}. Changed: {len(changed)}. Saved with no change: {len(touched)}.")
    shown = 0
    for label, handles in (("Added", added), ("Removed", removed), ("Changed", changed), ("Saved with no change", touched)):
        for handle in handles:
            if shown == LIMIT:
                print(f"... and more. Only the first {LIMIT} are shown.")
                break
            shown += 1
            print(f"{label}: {(after.get(handle) or before[handle])[0]}")
            if label == "Changed":
                for line in list(difflib.unified_diff(before[handle][1], after[handle][1], lineterm="", n=0))[2:]:
                    if not line.startswith("@@"):
                        print(f"    {line[:200]}")
        else:
            continue
        break
sys.exit(1 if added or removed or changed or touched else 0)
