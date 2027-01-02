# forebearsv2

Turns a Gramps XML export into a private family tree website. See [BRIEF.md](BRIEF.md) for the full specification, and [DECISIONS.md](DECISIONS.md) for why things are the way they are.

So far it writes a report, and a website with a home page, a choice of family side, an interactive tree, a surname list, search, and pages for people, families, places, sources, photos and scans. Publishing comes later.

## Run the report

You need the .NET 10 SDK.

1. In Gramps, export your tree as **Gramps XML**, without media. Save it in the `private` folder.
2. Copy `settings.sample.json` to `private/settings.json`, then change the tags, Gramps IDs, names and email address. `displayName` is what relatives see for each side of the family, such as "Ashford Line". To choose a side's colour, give it a `"colour"` of `"red"`, `"blue"`, `"green"` or `"purple"`. Sides without one share out the rest in that order.
3. Run this from the top of the repository:

```bash
dotnet run --project src/Forebears.Generator -- report --input private/family.gramps --settings private/settings.json
```

The report is saved as `private/report.md`. It names living people and private records, so do not share or publish it.

## Build the website

```bash
dotnet run --project src/Forebears.Generator -- build --input private/family.gramps --settings private/settings.json --media private/media
```

- `--media` is the folder that holds your photos and scans. JPEG, PNG, TIFF, BMP and GIF files are published, without hidden details such as GPS positions. TIFF, BMP and GIF files become JPEGs, and only their first page or frame is shown. Your own files are not changed. If you select part of a person's first photo in Gramps, their portrait shows only that part. Ordinary pages use smaller copies of large images, and the page that opens when you click one uses the full size where the screen can show it. If a page has more than 12 photos, only the first 12 show at first, in their order in Gramps.
- The website is saved in the `site` folder, which is cleared on each build. Use `--site` to choose another folder.
- Check "Left out of the website" in the report. It lists the photos, notes and shared events that were held back, and why. It also lists events shown without someone living or private, and quotes their text so that you can check it does not hint at them.
- Check "Links to events not shown because of their role" in the report. Someone whose role in an event is, for example, "Witness" or "Unknown" does not have it on their page.
- Family pages show living people's births, adoptions and marriages with only the year. If someone objects, mark the event as private in Gramps.
- A living person's gender in Gramps is used in words such as "your aunt" for relatives who have said who they are, so anyone with the site can find it. Set it to unknown in Gramps to leave it out.
- Every source is listed, even if its title names someone living or private, with a short warning on its own page and without its scans. The report lists these. Citation titles, such as "Interview with …", work the same way. To leave one out, mark the source or citation as private in Gramps.
- Notes are held back if they contain a living person's full name, unless it is only part of the longer name of someone who has died, such as "Owen Moss" in "Owen James Moss". The program cannot spot a first name on its own, or names inside a scan, so mark those as private in Gramps.
- Give a place a latitude and longitude in Gramps, and it can appear on the maps on people's pages and its own page. A town's coordinates are also used for houses and streets inside it that have none.
- Link a name to a person in the Gramps note editor, and it becomes a link on the website too. Links to anyone living or private are left as ordinary text. Links to sources, places and other records are not used yet.

Open `site/index.html` in a browser to see the website. It works straight from the folder, including search.

The choice of family side is kept in each reader's own browser. It only filters what they see, and is not a security barrier.

Git ignores the `private` and `site` folders, `settings.json`, and all Gramps exports except the invented samples.

## Develop

```bash
dotnet test
```

The browser code is TypeScript, in `src/Forebears.Generator/Site/scripts`. The build compiles it, and any mistake in it stops the build. The search and tree tests run it in [Node](https://nodejs.org), which must be installed for `dotnet test` but not for building the website.

- `samples/invented-family.gramps` is an invented family that covers the branch, living and tagging rules.
- `samples/website-family.gramps` adds photos, notes, sources and hidden details to that family. Build it with `samples/website-family.settings.json` and `samples/media`, whose pictures are drawings.
- `scripts/fetch-gramps-example.sh` downloads the Gramps project's larger example into `private`. Use it with `samples/gramps-example.settings.json`. It has no branch tags, so every branch is empty.

Never use real family data for tests, design work or screenshots.
