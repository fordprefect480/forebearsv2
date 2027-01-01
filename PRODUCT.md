# Product

<!-- impeccable:product-schema 1 -->

`BRIEF.md` is the full specification. If this file and the brief disagree, the brief wins.

## Platform

web

## Stack

- Generator: C# console app on the current .NET LTS release, producing a static site.
- Browser code: a small amount of TypeScript. No server or database.
- Tree library: `family-chart` 0.9.0 (MIT) with D3 7.9.2 (ISC), chosen by the owner after the trial for how it moves between views. Both are kept in the repository. It draws every marriage's lines at one height, which joins children to the wrong parent, so `marriage-lines.ts` moves them apart. Check that again before changing the version.
- Hosting: Cloudflare Pages behind Cloudflare Access, with emailed one-time codes.

## Users

- **Primary: invited family members.** They mainly read, on phones and larger screens. The site should be easy for everyone to use. Some are older, which is worth remembering but should not steer design decisions. They come from four grandparent lines, and may care about only one.
- **Sole author: the site's owner.** Maintains the family tree in Gramps, runs the generator on their own machine and checks its reports.

Only people the owner invites may see the site.

## Product Purpose

Turn a Gramps XML export into a private website for the family. It has two equal main jobs:

1. **Get to know ancestors:** read about a person's life through photos, documents, places and events.
2. **See how we're related:** find people's places in the family and trace the connections between them.

Looking up isolated facts is supported, but comes second to both.

Success means that relatives can do both jobs without help, and that no private record or living person's hidden details are ever published.

## Positioning

A private archive generated from the owner's own Gramps research. It is organised around the family's four grandparent lines, and privacy rules are applied before anything is written.

## Operating Context

- Input is a `.gramps` XML export (gzipped or plain), a local media folder and a settings file.
- The owner edits in Gramps, then regenerates and publishes. Nothing is edited on the site.
- Relatives send corrections through a "Suggest a correction" email link on each page. Pages of people who have died and have no photo also have a "Send a photo" email link.
- Relatives may share links with each other, including links to a particular tree view.
- Work proceeds through the brief's five milestones, stopping after each for the owner to check. Publishing (milestone 3) comes last, after search and the tree, so that relatives first see a finished site.

## Capabilities and Constraints

### Capabilities

- Pages for people, families, places and sources, plus a surname list, search and an interactive tree.
- A first-visit question, "Which side of the family are you from?", with four branches and "Show everyone". The answer is remembered and can be changed from the header.
- The chosen branch filters the home page, tree and surname list. Search always looks at everyone, and lists the chosen branch first. Links to people outside it still open, with a small note.
- Person pages list parents, partners, siblings and children as plain links, so nobody has to use the tree.

- An event that several people share, such as a census, names and links to the others on each person's page. Witnesses and other minor roles are not named.
- Each event on a person or family page can show the sources that back it up, in place. The Evidence section remains the full list.
- A person's page has a map of the places in their life, if Gramps has coordinates for at least two. It uses only events already on the page, so living people have none.
- A place's page has a map with a pin for that place, by the same rules. If only the town around it has coordinates, the page says that the map shows the town.
- Search finds people and places. It knows nicknames and married names, if Gramps has them, of people who have died.
- **"This is me":** a relative can choose themselves in the tree, and each person's page then says how they are related and names the ancestor they share. The tree opens on them. It is optional, can be changed, is stored only in their browser, and unlocks nothing private. No relationship is given when it runs through a private person. Step and foster links are named, and a living person's adoption is never mentioned.

### Privacy constraints

- Records marked private in Gramps, and all references to them, are left out.
- Living people show only a name and family links: no dates, places, events, notes, photos or summary. Their gender is published too, in the data behind "This is me", so that it can say "your brother" and not "your brother or sister". The owner chose this on 1 January 2027. It is left out if their name is private, and it is never shown by itself. Family pages are the one exception, described below. They come after dated brothers and sisters in family lists, so that their place does not hint at their age. They appear in the surname list and search by their published name only, never a nickname or other name. Anyone whose status is unsure is treated as living. Their page says that details of living people are kept private, without stating that this person is living.
- An event shared with someone living or private stays on the pages of those who have died, without naming, counting or hinting at that person. Its notes and scans are left out. The report lists each one and quotes the text still shown, because the generator cannot tell that words such as "Household of seven" hint at someone. The same goes for anyone whose link to the event is private.
- Births, baptisms, marriages and similar events shared with someone living or private are left out of people's own pages and place pages, because their dates belong to that person too. So are events recorded on a family with a living or private partner.
- A family's page shows the births, adoptions and marriages of living people with only the year, which was the owner's choice. The day, month, place, description, notes, photos and sources are left out. Each is listed after the year's fully dated events, so that its place does not hint at the month. Engagements, separations and divorces are never shown. Nothing is shown if the event, a link to it, or anyone in it is private, or if either partner is private. The report says how to hide one.
- Links to the owner's files in OneDrive are left out of all text, with any label that was only there for them. A note with nothing else in it is left out completely. The scans themselves are shown if they are attached in Gramps.
- Group photos that include a living person are left out and listed in the report.
- Document scans linked to a living person or a private record are left out and listed in the report. The generator cannot read scans, so the owner marks any other scan that names a living person as private in Gramps.
- Every source is listed, even if its title names someone living or private. Its scans are left out, because the generator cannot read them. A short message on its own page says that some details may be left out, and the report lists it. Sources and citations marked private in Gramps are still left out.
- Citation titles are shown in the same way, with the same message and a place in the report. This was the owner's choice, so that a date such as "9 April 1927" never stands without saying what it was.
- Notes and other text, apart from source and citation titles, that contain a living or private person's full name are left out and listed in the report. First names alone cannot be recognised. A name that is only part of the longer name of someone who has died, such as "Owen Moss" in "Owen James Moss", is taken to be theirs. The same rule applies to photos, scans and source titles. If it could be either person, it is left out.
- Words in a note that are linked to someone in Gramps become a link to their page, unless the person is living or private, or all their names are private. The words then stay as ordinary text, and nothing shows that they were linked.
- The rules apply to every output file, including search and tree data. Hiding data in the browser is not enough.
- The map pictures come from OpenStreetMap, which the owner accepted. It learns a reader's internet address, the area they look at and the site's address, but never whose page is open. Everything else comes from the site itself.
- The branch choice is a convenience, not a security barrier. Cloudflare Access is the barrier.

### Working constraints

- Development, design work, critiques and screenshots use only sample data.
- The real export, photos, settings file and generated site are never committed.
- Design changes go in the generator's templates and styles, never in the generated output.

### Terminology

- **Branch:** one of the four grandparent lines. A person can belong to several.
- **Side of the family:** what relatives see a branch called in questions and notes. Each is named by surname, such as "Ashford Line".
- **Main line:** the single line given by a person's own Gramps tag, used for their colour and label.
- **Everyone:** the unfiltered view, and the only place people without a branch appear.
- **Stub:** a labelled point where the tree leaves the chosen branch, such as "Jones line".

### Undecided

- **Site name.** Keep it configurable, and do not treat "forebearsv2" as the public name.

## Brand Commitments

- The brief asks for a warm, quiet family archive: large readable text, strong contrast and little motion.
- There is no existing logo or other brand asset.

## Evidence on Hand

- The owner's data has useful amounts of **photos of people** and **document scans**. It is not in this repository.
- The owner did not list written stories as a strength, so pages must work without biographies.
- Development data is `example.gramps` from the Gramps project's GitHub repository. It has not been added yet.
- Never invent biographies, dates, relationships, quotations or photos of family members.

## Product Principles

1. **Privacy comes before completeness.** When unsure, leave it out and tell the owner.
2. **People and connections matter equally.** Neither the life story nor the family links should bury the other.
3. **Let real material lead.** Use the photos and documents that exist, and leave no empty sections where they don't.
4. **The least confident reader sets the bar.** Every essential task has a plain route that needs no special gestures or knowledge.
5. **A branch is a starting point, not a wall.** Focus relatives on their side while keeping the wider family reachable.

## Accessibility & Inclusion

- Large readable text, strong contrast and little motion.
- Must work well on phones.
- Colour is never the only cue. Main lines are also named in text: at the top of each person's page and in surname lists. Search results and links to people elsewhere show only the colour, which the owner chose to keep pages calm, and screen readers still hear the line's name in search results and lists of relatives.
- The tree supports keyboard use as well as drag and pinch, and person pages offer the same family links without it.
- No formal standard, such as a WCAG level, has been set.
