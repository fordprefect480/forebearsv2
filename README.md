# forebearsv2

Turns a Gramps XML export into a private family tree website. See [BRIEF.md](BRIEF.md) for the full specification.

So far it writes a report, and pages for people, families, places, sources, photos and scans. Search, the family tree and the home page come later.

## Run the report

You need the .NET 10 SDK.

1. In Gramps, export your tree as **Gramps XML**, without media. Save it in the `private` folder.
2. Copy `settings.sample.json` to `private/settings.json`, then change the tags, Gramps IDs and email address.
3. Run this from the top of the repository:

```bash
dotnet run --project src/Forebears.Generator -- report --input private/family.gramps --settings private/settings.json
```

The report is saved as `private/report.md`. It names living people and private records, so do not share or publish it.

## Build the website

```bash
dotnet run --project src/Forebears.Generator -- build --input private/family.gramps --settings private/settings.json --media private/media
```

- `--media` is the folder that holds your photos and scans. Only JPEG and PNG files are published, without hidden details such as GPS positions. Ordinary pages use smaller copies of large images, and the page that opens when you click one uses the full size.
- The website is saved in the `site` folder, which is cleared on each build. Use `--site` to choose another folder.
- Check "Left out of the website" in the report. It lists the photos, notes and shared events that were held back, and why.
- Notes are held back if they contain a living person's full name. The program cannot spot a first name on its own, or names inside a scan, so mark those as private in Gramps.

There is no home page yet. Open a file in `site/people` to see a page.

Git ignores the `private` and `site` folders, `settings.json`, and all Gramps exports except the invented samples.

## Develop

```bash
dotnet test
```

- `samples/invented-family.gramps` is an invented family that covers the branch, living and tagging rules.
- `samples/website-family.gramps` adds photos, notes, sources and hidden details to that family. Build it with `samples/website-family.settings.json` and `samples/media`, whose pictures are drawings.
- `scripts/fetch-gramps-example.sh` downloads the Gramps project's larger example into `private`. Use it with `samples/gramps-example.settings.json`. It has no branch tags, so every branch is empty.

Never use real family data for tests, design work or screenshots.
