# forebearsv2

Turns a Gramps XML export into a private family tree website. See [BRIEF.md](BRIEF.md) for the full specification.

So far it only reads the export and writes a report. It does not produce a website yet.

## Run the report

You need the .NET 10 SDK.

1. In Gramps, export your tree as **Gramps XML**, without media. Save it in the `private` folder.
2. Copy `settings.sample.json` to `private/settings.json`, then change the tags, Gramps IDs and email address.
3. Run this from the top of the repository:

```bash
dotnet run --project src/Forebears.Generator -- report --input private/family.gramps --settings private/settings.json
```

The report is saved as `private/report.md`. It names living people and private records, so do not share or publish it.

Git ignores the `private` folder, `settings.json`, and all Gramps exports except the invented sample.

## Develop

```bash
dotnet test
```

- `samples/invented-family.gramps` is an invented family that covers the branch, living and tagging rules.
- `scripts/fetch-gramps-example.sh` downloads the Gramps project's larger example into `private`. Use it with `samples/gramps-example.settings.json`. It has no branch tags, so every branch is empty.

Never use real family data for tests, design work or screenshots.
