---
name: rebuild-site
description: Rebuild the owner's real family website in the site folder from private/family.gramps and private/settings.json. Use when the user says "rebuild", "rebuild the site", "regenerate the website", or has exported again from Gramps and wants to see it. Not for design work or screenshots, which use sample data in another folder.
---

# Rebuild the site

Run this from anywhere in the repository. It takes a minute or two, so allow up to 10 minutes.

```bash
.claude/skills/rebuild-site/rebuild.sh
```

It uses `private/family.gramps` and `private/settings.json`, and replaces `site` and `private/report.md`. The photos come from the media folder named in the Gramps export. To use another folder, pass it as the only argument.

Do not use `private/media` just because the README's example does. If that folder is empty, the site is built without any photos.

## If it stops

It stops before changing anything if a file is missing, or if the photos folder is missing or empty. Tell the user what it said. If the photos are in OneDrive, it may not be running or may not have downloaded them. Do not build without photos unless the user asks.

If the settings or the export have a problem, the generator says what it is. Pass that on, and do not edit anything in `private` unless asked.

## Afterwards

Tell the user, briefly:

- the numbers of people, families, places, sources, and photos and scans
- any warning about fewer image files than before
- "Records to fix" and "Likely tagging gaps", if they are not 0, with a link to `private/report.md`

Then link to `site/index.html`.

## Privacy

`site` and `private` hold real family data, including living people. Never commit, publish or upload them, and do not take screenshots of the real site. Rebuilding does not publish anything.
