#!/usr/bin/env python3
"""Compares private/family.gramps with the real Gramps tree, without changing either.

Usage: check_export.py [export file] [tree folder]
"""
import gzip
import json
import sqlite3
import sys
import time
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
RECENT = Path.home() / "Library/Application Support/gramps/recent-files-gramps.xml"
# Table in the database: element in the export
KINDS = {"person": "person", "family": "family", "event": "event", "place": "placeobj", "source": "source",
         "citation": "citation", "repository": "repository", "note": "note", "media": "object"}


def stop(message):
    sys.exit(f"Stopped: {message}")


def latest_tree():
    if not RECENT.exists():
        stop("Gramps has no list of recent trees. Pass the tree's folder as the second argument.")
    items = ET.parse(RECENT).getroot().findall("RecentItem")
    if not items:
        stop("Gramps has no recent trees. Pass the tree's folder as the second argument.")
    newest = max(items, key=lambda item: int(item.findtext("Timestamp") or 0))
    return Path(newest.findtext("Path").strip())


export = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "private/family.gramps"
tree = Path(sys.argv[2]) if len(sys.argv) > 2 else latest_tree()
if not export.exists():
    stop(f"{export} is missing.")
if not (tree / "sqlite.db").exists():
    stop(f"there is no sqlite.db in {tree}.")

data = export.read_bytes()
if data[:2] == b"\x1f\x8b":
    data = gzip.decompress(data)
exported = {kind: {} for kind in KINDS.values()}
for element in ET.fromstring(data).iter():
    kind = element.tag.split("}")[-1]
    if kind in exported and element.get("handle"):
        exported[kind][element.get("handle").lstrip("_")] = (element.get("id"), int(element.get("change") or 0))

print(f"Tree: {(tree / 'name.txt').read_text().strip()} ({tree})")
print(f"Export: {export}, saved {time.strftime('%d %b %Y %H:%M', time.localtime(export.stat().st_mtime))}")
if (tree / "lock").exists():
    print("The tree looks open in Gramps.")

database = sqlite3.connect(f"{(tree / 'sqlite.db').resolve().as_uri()}?mode=ro", uri=True)
differences = 0
for table, kind in KINDS.items():
    live = {}
    for (text,) in database.execute(f"select json_data from {table}"):
        record = json.loads(text)
        live[record["handle"]] = (record["gramps_id"], record["change"])
    old = exported[kind]
    groups = {
        "only in the tree": [live[h][0] for h in live.keys() - old.keys()],
        "only in the export": [old[h][0] for h in old.keys() - live.keys()],
        "changed": [live[h][0] for h in live.keys() & old.keys() if live[h] != old[h]],
    }
    for label, ids in groups.items():
        if ids:
            differences += len(ids)
            print(f"{table}: {len(ids)} {label}: {', '.join(sorted(ids)[:20])}{' ...' if len(ids) > 20 else ''}")

print("The export matches the tree." if not differences else f"{differences} differences. The export may be out of date.")
