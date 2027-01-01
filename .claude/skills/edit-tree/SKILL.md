---
name: edit-tree
description: Check the evidence for, prepare and test edits to the owner's real Gramps family tree, as a SuperTool script that they preview and run in Gramps. Use when the user asks to change, add, tag, mark private, tidy or bulk-edit people, families, events, places, sources, citations, media or notes in their tree, or to find records to edit. Not for changes to the website's code, or for rebuilding the site (use rebuild-site).
---

# Edit the family tree

You write a SuperTool script and test it on a copy. The user runs it in Gramps and makes the final change.

Never change the real tree yourself: do not write to its database, open it with the Gramps command line, or edit `private/family.gramps`, which is only an export. Reading them is fine.

## 1. Check the export is current

```bash
python3 .claude/skills/edit-tree/check_export.py
```

It compares `private/family.gramps` with the real tree, read-only. If they differ in a way that affects the request, ask the user to export again as Gramps XML, without media.

## 2. Find the records

- Search the export with a short Python script. It may be gzipped or plain XML.
- Identify every record by Gramps ID and handle. If a name fits more than one person, ask.
- When the request needs judgement, such as "notes to myself", read the records instead of relying on keywords. Sort them into clear matches and ones for the user to decide, and say what you left out.
- If there are more than a few, save the list in `private/edits/` for the user to check before they run anything.

## 3. Check the claims

Do this before writing any script. It applies to every fact the edit adds, changes or removes: names, dates, places, relationships, events, and factual text in notes or descriptions. Skip it for edits that claim nothing about the past, such as tags, privacy, spelling or merging identical places, and say that you skipped it.

The user is happy for you to read all of these for the check, without asking each time. Only read them: changing a source file or a research note needs its own request.

- **The tree:** search the export, as in step 2.
- **Source folders:** `~/Library/CloudStorage/OneDrive-Personal/Genealogy/Sources/`, with a folder for each person, named `Surname, Given Names`. Media paths in the tree start from here. Look for files that the tree does not cite yet.
- **Research notes:** `~/Documents/*Vault/2. Areas/Hobbies/Genealogy/`, in Obsidian. `Research Log/<family line>/` has a page for each person, named `SURNAME, Given Names`. See also `Leads.md`, `Interviews` and `Notes`. They hold the user's earlier reasoning, doubts and failed searches, so they explain a claim but are not a source for it. Ignore `Reference/Latest Gramps`, which is only a copy of the tree.

Look in the folders and pages of close relatives too. A woman may be filed under her birth or married name.

List each claim separately, since one document can be strong for one fact and weak for another. Open the source itself and read it, not just the tree's summary of it. Then test each claim against the five parts of the Genealogical Proof Standard:

1. **Reasonably exhaustive research.** Check what the tree, source folders and research notes already say, including about close relatives. Name the records that would most likely confirm or contradict the claim and have not been checked, such as a birth or death certificate.
2. **Complete and accurate citations.** Each claim needs a citation that leads back to the exact page or image, and that page must actually say it. Reuse an existing citation if it fits.
3. **Analysis and correlation.** For each source, ask:
   - Is it an original, a copy or transcription, or an authored work such as a family tree?
   - Who gave the information, and did they witness it?
   - Does it state the claim (direct), only imply it (indirect), or matter because something expected is missing (negative)?
   - Is it about this person, and not someone with the same name?
   - Are sources that agree independent, or do they repeat one another?
   - Do the details fit together, such as ages, weekdays, places and the dates of other events?
4. **Conflicts resolved.** Look for evidence against the claim, and say which side is stronger and why. Do not settle a conflict by counting sources. If it cannot be resolved, say so.
5. **Written conclusion.** Give the reasoning in a sentence or two. If there was a conflict, or the evidence is indirect, propose a note on the record that explains it.

Give each claim one result:

- **Proved:** meets all five parts.
- **Supported:** the evidence is good and nothing contradicts it, but a likely record is unchecked. Most claims from a single source belong here.
- **Weak or in conflict:** rests on a guess, a source that cannot be traced, or a conflict that is not resolved.

Never call a claim proved because the user asked for it or because a source looks official.

Show the user a short table before writing the script: the claim, its source, the result, and what is missing. Keep it in proportion, so a single well-sourced date needs only a line or two. Then:

- Go ahead with proved and supported claims. Supported is enough to record, but do not word it as certain.
- Ask before scripting a weak or conflicting claim. Offer a more cautious version, a note or a lead instead.
- Record only what the evidence says. Use "about", "before", "after", "estimated" or "calculated" for dates that are worked out, and leave unknown places empty.
- If the user wants a claim recorded anyway, do it, and keep the doubt visible in the date or a note.

## 4. Write the script

Save it as `private/edits/<date>-<what-it-does>.script`:

```
[Gramps SuperTool script file]
version=1

[title]
Correct a birth date

[category]
Events

[initial_statements]
from gramps.gen.datehandler import parser
targets = {
    "E0001": "handle without its leading underscore",
}

[statements]
wanted = targets.get(gramps_id) == obj.handle
before = str(obj.get_date_object())
if wanted: obj.set_date_object(parser.parse("4 Mar 1871"))

[filter]
wanted

[expressions]
before, str(obj.get_date_object())

[scope]
all

[unwind_lists]
False

[commit_changes]
False

[summary_only]
False
```

- `category` is the kind of record being changed: People, Families, Events, Places, Citations, Sources, Repositories, Media or Notes. A birth date belongs to an event, not a person.
- Match on both ID and handle, so that a reused ID cannot hit the wrong record.
- Change only the wanted records, and use the same condition as the filter. SuperTool commits every record that passes the filter.
- Show the old and new values in `expressions`.
- Leave `commit_changes` as False. The user ticks it in Gramps.
- `db.commit_...` and `db.add_...` save even in a preview. Avoid them if you can. If a change needs them, such as adding a person, put `SAVE = False` on its own line in `initial_statements` and only call them inside `if SAVE:`. The user then changes it to `SAVE = True` for the real run.
- Prefer one kind of change per script.

SuperTool's own guide is in its folder, `~/Library/Application Support/gramps/gramps60/plugins/SuperTool/README.md`.

## 5. Test it on a copy

```bash
.claude/skills/edit-tree/test-script.sh private/edits/<name>.script
```

It imports the export into a temporary tree, runs the preview, then the real edit, and lists every record that changed. It deletes the copy afterwards. It fails if the preview saves anything.

Check that the number of rows is right, and that the changed records are exactly the ones intended, with nothing else touched. Fix the script and test again if not. Never give the user a script that has not passed.

Do not run Gramps' `check` tool on the real tree as a routine check. It resets the "last changed" time on every note.

## 6. Hand it over

Tell the user what will change, how many rows to expect, anything you left out, and the result for each claim with the records still worth checking. Link to the script, then give these steps:

1. Back up the tree in Gramps.
2. Open the matching view, then **Tools > Isotammi tools > SuperTool**, and load the script.
3. Run it with **Commit changes** unticked, and check the rows.
4. Tick **Commit changes** and run it again. For a script with `SAVE = False`, change that to `SAVE = True` first.
5. If it is wrong, use **Edit > Undo** before closing Gramps.
6. Export to `private/family.gramps` as Gramps XML, without media.

## 7. After they export

Check in the new export that the intended records changed. If the edit affects the website, offer to rebuild it with the rebuild-site skill. For anything made private, search the rebuilt pages to confirm it is gone.

## Privacy

`private` holds real family data, including living people. Keep scripts, lists and copies there or in the scratchpad, never in a tracked folder. Never commit, publish or upload them, and do not put real names or details in this skill.
