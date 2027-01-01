---
name: Forebears
description: A family address book, with ruled pages and index tabs in the colour of their line.
colors:
  desk: "#e4e7ec"
  paper: "#ffffff"
  ink: "#22252b"
  rule: "#cfd4dc"
  line-1: "#a82f1c"
  line-2: "#1d4f91"
  line-3: "#1f6846"
  line-4: "#6b3a86"
  line-none: "#565e6c"
  person-tint-1: "#fbd4cc"
  person-tint-2: "#cbe0fc"
  person-tint-3: "#c6e8d3"
  person-tint-4: "#e8d6f4"
  person-tint-none: "#e1e3e8"
  tab-tint-1: "#e3bcb6"
  tab-tint-2: "#b7c7dc"
  tab-tint-3: "#b7cfc4"
  tab-tint-4: "#d0c0d8"
  tab-tint-none: "#c9cbd0"
  desk-tint-1: "#e8dfe0"
  desk-tint-2: "#dbe2ea"
  desk-tint-3: "#dbe4e3"
  desk-tint-4: "#e2e0e9"
  soft-grey: "#666e7c"
  note: "#f1f2f4"
  field-border: "#7b8494"
typography:
  display:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "min(1.1rem + 5.5vw, 5.5rem)"
    fontWeight: 500
    lineHeight: 1
    letterSpacing: "-0.015em"
  display-small-screen:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "clamp(2rem, 9.6vw, 2.75rem)"
    fontWeight: 500
    lineHeight: 1
    letterSpacing: "-0.015em"
  headline:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "clamp(1.75rem, 1.6rem + 0.7vw, 2.125rem)"
    fontWeight: 500
    lineHeight: 1.15
  site-name:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "1.5rem"
    fontWeight: 500
    lineHeight: 1.5
  life-dates:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "1.875rem"
    fontWeight: 500
    lineHeight: 1.25
  title:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "1.4375rem"
    fontWeight: 600
    lineHeight: 1.25
  body:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "1.25rem"
    fontWeight: 400
    lineHeight: 1.5
  body-strong:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "1.25rem"
    fontWeight: 600
    lineHeight: 1.5
  source-details:
    fontFamily: "Gabarito, system-ui, sans-serif"
    fontSize: "1.125rem"
    fontWeight: 400
    lineHeight: 1.5
rounded:
  focus: "0.2rem"
  control: "0.6rem"
  page: "0.8rem"
spacing:
  page-padding: "clamp(1.25rem, 4vw, 3.5rem)"
  heading-column: "14rem"
  section-gap: "3.25rem"
  row-padding: "0.8rem"
  column-gap: "1.5rem"
  tab-gap: "0.6rem"
components:
  page:
    backgroundColor: "{colors.paper}"
    textColor: "{colors.ink}"
    rounded: "{rounded.page}"
    padding: "{spacing.page-padding}"
  index-tab:
    backgroundColor: "{colors.line-1}"
    textColor: "{colors.paper}"
    typography: "{typography.body-strong}"
    rounded: "0 0.8rem 0.8rem 0"
    padding: "0.5rem 1.1rem"
    height: "3.25rem"
  index-tab-other-section:
    backgroundColor: "{colors.paper}"
    textColor: "{colors.ink}"
    typography: "{typography.body-strong}"
    rounded: "0 0.8rem 0.8rem 0"
    padding: "0.5rem 1.25rem"
    height: "4.75rem"
    width: "9.5rem"
  index-tab-current:
    backgroundColor: "{colors.line-1}"
    textColor: "{colors.paper}"
    typography: "{typography.body-strong}"
    rounded: "0 0.8rem 0.8rem 0"
    padding: "0.5rem 1.25rem"
    height: "4.75rem"
    width: "10.5rem"
  button-correction:
    backgroundColor: "{colors.line-1}"
    textColor: "{colors.paper}"
    typography: "{typography.body-strong}"
    rounded: "{rounded.control}"
    padding: "0.85rem 1.4rem"
  person-link:
    backgroundColor: "{colors.person-tint-1}"
    textColor: "{colors.ink}"
    typography: "{typography.body-strong}"
    rounded: "0 0.5rem 0.5rem 0"
    padding: "0.2rem 0.6rem"
  person-link-hover:
    backgroundColor: "{colors.line-1}"
    textColor: "{colors.paper}"
  relative-link:
    backgroundColor: "{colors.person-tint-1}"
    textColor: "{colors.ink}"
    typography: "{typography.title}"
    rounded: "0 0.5rem 0.5rem 0"
    padding: "0.2rem 0.75rem 0.2rem 0.6rem"
  opening:
    backgroundColor: "{colors.line-1}"
    textColor: "{colors.paper}"
  closest-family:
    backgroundColor: "{colors.person-tint-1}"
    textColor: "{colors.ink}"
---

# Design System: Forebears

## Overview

**Creative North Star: "The Address Book"**

Each person has a white page in the family's address book, lying on a pale desk tinted with the colour of the reader's side. The page opens with them, on a block of their line's colour that holds their name, their photo and a sentence or two about their life. Below it, ruled rows hold the facts, and index tabs mark the sections. The Stationery colours give the page its personality: one strong line colour for the name, tabs and button, with everything else in ink, white and grey.

The design serves relatives reading on phones and larger screens. Text is large, contrast is strong, links look like links and nothing moves. The tabs are ordinary links to sections of one continuous page, so no content is hidden behind them.

The person page came first. Family pages open the same way, with the couple. Place, source, photo and scan pages use the same parts, with a smaller title. The home page, surname lists and search are the ways in.

**Key Characteristics:**

- White page on a pale desk tinted with the colour of the reader's side, with no shadows
- One line colour for each page
- Index tabs with a square left side and a rounded right side
- Ruled rows with a heading column on larger screens
- One typeface, never smaller than 20px on screen, except for captions, the opened sources under an event, the years in "People to read about" and "Show more" on a long note (18px)
- Static HTML and CSS, with two movements: the tree glides from one person to the next, and a small photo grows into the portrait on that person's page. A little JavaScript remembers the reader's side of the family, runs the search, chooses whom to meet each day, helps readers step through photos, draws the maps and picks the photo that moves

## Colors

Cool, plain neutrals carry the page, and one deep Stationery colour identifies the family line.

### Primary

The four line colours are data. Each branch can ask for one with `colour` in the settings file, and the others take the rest in the order below. `LineStyles` writes the chosen colours to `assets/lines.css`. `PageLayout.LineClass` puts the matching class on `<body>`, which sets `--line` for the page.

- **Stationery Red** (#a82f1c): line 1, the first branch in settings, unless they ask for other colours.
- **Stationery Blue** (#1d4f91): line 2.
- **Stationery Green** (#1f6846): line 3.
- **Stationery Purple** (#6b3a86): line 4.

On a page, `--line` colours the name, tabs, correction button, link hover, focus outline and text selection. A line label sets its own `--line`, so its marker can differ from the page. White text on each line colour, and each line colour on white, has a contrast of at least 6.5:1.

The frontmatter components use line 1 as their example. In the build they use the page's `--line`.

### Neutral

- **No-line Grey** (#565e6c): takes the place of a line colour for people without a line, for "Everyone", and for pages that belong to no line, such as search and surnames.
- **Desk Grey** (#e4e7ec): the background around the page, and behind the site name, when no line applies: the first question, "Everyone", and before a side is chosen.
- **Paper White** (#ffffff): the page, tabs for other sections, and text on a line colour.
- **Ink** (#22252b): body text, headings and links.
- **Rule Grey** (#cfd4dc): row rules and scan borders only. It is too pale for text.

### Tints

Each line has three tints, set with `--line`. `--tab-tint` fills the side tabs that are not selected. `--person-tint` fills the tab behind a link to a person. It is lighter but keeps its colour, so that long lists stay light without looking grey. People with no line get #e1e3e8. `--desk-tint` colours the desk. It is much paler, so that the tabs and white page stand out from it.

| Line | Tab tint | Person tint | Desk tint |
|---|---|---|---|
| 1 | #e3bcb6 | #fbd4cc | #e8dfe0 |
| 2 | #b7c7dc | #cbe0fc | #dbe2ea |
| 3 | #b7cfc4 | #c6e8d3 | #dbe4e3 |
| 4 | #d0c0d8 | #e8d6f4 | #e2e0e9 |

The desk takes the reader's side on every page, matching the button in the header, so it does not change as they read about other sides. It is Desk Grey for "Everyone". Until a side is chosen, it takes the line of the page. Text on every tint is Ink, with a contrast of at least 8.8:1.

### Named Rules

**The Named Line Rule.** The line is named in text at the top of a person's page and in surname lists. The soft tab behind a link to a person is only a hint, and opening the link names the line. Grey means the person has no line.

**The One Line Rule.** A page takes one line colour, except where the reader is choosing between lines: the first question and the side tabs. The desk is tinted for the reader's side instead. Apart from that, another line's colour appears only in the small marker beside that line's name, and in the soft tab behind a link to a person.

## Typography

**Display Font:** Gabarito (with system-ui and sans-serif fallbacks)
**Body Font:** Gabarito (with the same fallbacks)

Gabarito is rounded and friendly but clear at large sizes. It is self-hosted in Latin and Latin Extended files, covering weights 400 to 700. The page uses 400 for body text, 500 for large text (names, headings and timeline years) and 600 for bold text near body size. Large text already stands out by its size, so heavier weights made the whole page feel dense. Font smoothing is set so that Macs do not thicken the text. 400 is the lightest weight Gabarito has.

### Hierarchy

- **Display** (500, `min(1rem + 5vw, 5.25rem)` from 48rem, `clamp(2rem, 10vw, 3.5rem)` below, line height 1): the person's name, in white on the line colour. Long names wrap evenly and may break anywhere if they must.
- **Page title** (500, `clamp(2.25rem, 1.5rem + 3.2vw, 3.75rem)`, line height 1.05): the heading of place and source pages. Photo and scan pages use the headline size, because captions can be long.
- **Headline** (500, `clamp(1.75rem, 1.6rem + 0.7vw, 2.125rem)`, line height 1.15): section headings.
- **Site name** (500, 1.5rem, line height 1.5): the name from settings, on the desk above the page.
- **Life dates** (500, 1.875rem from 48rem, 1.5625rem below, line height 1.25): the dates close beneath the name, which they belong with.
- **Summary** (400, 1.375rem from 48rem, 1.25rem below, line height 1.5): the sentence or two that introduces a person. It is a clear step below the dates in size and weight, with more space above it, and at most 34rem wide.
- **Title** (600, 1.4375rem, line height 1.25): relatives' names. Document titles use the same size with a line height of 1.3.
- **Body** (400, 1.25rem, line height 1.5): everything else, including family row headings. Notes, document details and text in rows are at most 65ch wide.
- **Source details** (400, 1.125rem, line height 1.5): the sources that open under an event, the captions below photos and scans, and the years in "People to read about", in grey (#565e6c). "Show more" on a long note is the same size. Apart from the cards in the tree, nothing else is this small.
- **Body strong** (600, 1.25rem, line height 1.5): names and dates on place pages, the people at a shared event, tabs and the correction button. Event titles on place pages are in regular Body text.

### Named Rules

**The 20px Rule.** No text on screen is smaller than 1.25rem (20px at the browser's default size). Three exceptions, chosen by the owner, are an event's sources, the captions below photos and scans, and the years in "People to read about". All three are 1.125rem (18px) and grey, as is "Show more" on a long note, so that they do not compete with the event, photo or name. The years also need to fit on one line. Print sets body text at 12pt. The cards in the tree are also smaller, so that more relatives fit: 17px and 15px on screen at the size the tree opens at. The owner has not yet confirmed this one.

## Layout

A person's page reads in one order: the opening, with their photo, line, name, dates and summary; their closest family in brief; timeline; notes; photos; close family in full; evidence; then the correction button. Who they were comes before the lists of relatives. Sections with nothing in them are left out, along with their tabs.

- **Below 48rem:** the white page fills the screen's width. Rows stack, with the heading above its content. On a person's page the photo comes first, at the full width of the screen, with the name below it. The "Jump to" tabs come after the closest family.
- **From 48rem:** rows gain a 14rem heading column. Relatives flow into columns at least 16rem wide. The photo fills the right of the opening, beside the name.
- **From 64rem:** the page and a 10.5rem tab column sit within a maximum width of 83rem, including 2rem side padding. The tabs stay in view as the page scrolls.

Page padding scales with the screen (`clamp(1.25rem, 4vw, 3.5rem)`). Sections start 3.25rem below the last, except the first on a place or source page, which follows the introduction after 1.75rem. Rows have 0.8rem above and below their content, and documents have 1.1rem. Photos and scans wrap with gaps of 1.75rem down and 1.5rem across.

When printed, the desk, tabs, site links, search, skip link and correction button are removed, and rows and figures avoid splitting across sheets.

In high contrast mode, buttons, tabs and line markers gain an outline, because their background colours are removed.

## Elevation & Depth

There are no shadows. Depth comes only from white paper against the tinted desk. Tabs join the page's right edge, and the current tab is wider than the others (10.5rem instead of 9.5rem).

### Named Rules

**The Flat Paper Rule.** Separate things with a rule, space or the change from desk to paper, not with a shadow.

## Shapes

- **Page:** gently rounded corners (0.8rem) from 64rem, and square edges below that. When there are tabs, the top-right corner is square so that they meet a straight edge. Pages without tabs round that corner too.
- **Tabs:** square on the left and rounded on the right (0.8rem). The small marker in a line label repeats this shape.
- **Photos and the correction button:** rounded corners (0.6rem).
- **Scans:** square corners with a 2px Rule Grey border, so that a document's edges are never cropped.
- **Rows and documents:** a 2px Rule Grey line above each one.

## Components

### Index tabs

Address-book tabs that jump to the sections of the page. They are plain links in a navigation landmark, not controls that show and hide panels.

- **Below 64rem:** a wrapping row beneath a visible "Jump to" heading. Every tab has the line colour and white bold text, and is at least 3.25rem high. On source pages the first tab is left out, because that section has just been read.
- **From 64rem:** a sticky column on the page's right edge, starting with the first section. Tabs are 9.5rem wide and at least 4.75rem high. The heading remains for screen readers.
- **Current tab:** with three or more tabs, browsers that support `:target-current` give the line colour only to the current tab, which is also wider. The others are white with ink text.
- **Fallback:** all tabs have the line colour in other browsers, and on pages with two tabs, which are too short to scroll each section to the top.
- **One or two tabs on phones:** the "Jump to" list is hidden when it would hold a single link to the section right below it.
- **No tabs:** a page with only one section has no tabs. Nor do place pages, because most have only an event or two.
- **Way back:** below 64rem, pages with more than one section end with a "Back to top" link.
- **Hover:** the label is underlined.

### Buttons

- **Send a photo:** a second button beside the correction button, only for someone who has died and has no photo. Pages of living people never ask.
- **Correction button:** an email link at the end of every page, filled with the line colour. It has bold, underlined white text, 0.6rem corners and generous padding (0.85rem by 1.4rem). The email address is written below it, for readers whose device has no email app set up.
- **Hover:** the text stays white and its underline thickens.

### Links

- **Default:** underlined, in the colour of the surrounding text. The underline is 0.09em thick and offset by 0.17em.
- **Hover:** the text takes the line colour and the underline thickens to 0.16em.
- **Focus:** a solid outline in the line colour (0.2rem thick, 0.2rem away). This applies to every focusable element.
- **Skip link:** "Skip to the page" appears at the top left on focus, on a white background.

### Links to people

Every link to a person has a soft tab behind it, square on the left and rounded on the right, so that people stand out from places, documents and other text. It is filled with their line's person tint, or grey if they have no line. The text is bold Ink and underlined. On hover, the tab takes the full line colour with white text.

In lists, the tab reaches 0.6rem to the left so that the name lines up with the dates below, and the area to tap is about 45px high. In sentences, such as "Marriage to Beatrice Birch", the tab sits in the text. Links on photos keep their own style.

### Line label

A small tab-shaped marker in the line's colour, followed by the line's name in ink. It appears above the name of a person or family at the top of their page, where it links to that line's home page, and in the header. Like the side tabs, the link makes that line the reader's side. Surname lists show only its text, because the tab behind the name already has the colour.

### Privacy strip

"Details of living people are kept private", in No-line Grey with a solid padlock, on a pale grey strip (#f1f2f4) along the top edge of the page, above everything else. It is about the page, not part of what the page says, so it never sits among the content. It appears for everyone treated as living, and on the page of a family with a living partner.

### Rows

The ruled lines of the address book. Family rows have a regular-weight heading, such as "Parents", then links to relatives, with their dates and relationship below. Events on place pages have a bold date, then the names of the people in bold, with the event and its description below.

Each partner and the children of that couple form one group. Rules divide whole groups, never a partner from their children. The children are set in beside a 2px Rule Grey line, under "Their children". Children with no partner shown go in a group of their own. If one is a stepchild or foster child, the heading is "Children in this family".

Full brothers and sisters come first. Half-siblings follow in one row for each couple, with the parents named under the heading.

Children, brothers and sisters are listed by birth year. People without a published birth date, including everyone living, come last in their Gramps order, so that a place in the list never hints at a hidden date.

Estimated and calculated dates end in "(est.)". Life dates that are estimates or ranges say which date is which, as in "Born 1881 to 1900 (est.), died 1950". Others have an en dash, as in "1901–1970", with spaces if either side is more than a year, as in "2 March 1901 – 1970". The owner chose the dash. Only lifespans have it, so that an estimated birth such as "1881 to 1900" does not look like one, and periods such as "1939 to 1941" keep "to".

"More about this family" appears only when the family's page has events, photos, notes or documents, so that it never leads to a page that only repeats names. It sits at the right in the softer grey (#666e7c) with a thin, pale underline, so that it is not read as one of the relatives. On hover it takes the line colour, like other links.

### Timeline

The Timeline section on person and family pages is a vertical line in the page's line colour, with large years to its left and the events to its right. Spacing is even, not to scale.

- **Order of events:** the owner's own, from Gramps, even where it goes back in time. Birth always comes first, and death and anything after it last, because the line stops there. A cause of death that the owner put after the death stays there. Marriages and children's births are on the family in Gramps and not in the person's own list, so they fit in by date (`EventOrder`). A living person's event on a family's page is placed only by its year. Place pages gather events from many people, and stay in order of date.
- **Years:** 1.9rem, or 2.5rem from 48rem. Events in a row that share a year show it once, beside the first. Screen readers still hear it for each event. The full date, with its year, goes beneath the event's title, so that nobody has to scroll back up to find the year. It is left out only when it would just repeat the year beside it. The wording keeps any doubt, such as "About 1870".
- **One look for every event:** all titles are bold, 1.375rem from 48rem and 1.25rem below, with the same dot and year colour. The facts beneath are clearly quieter, at 1.25rem. The link to the place has a thin underline (#7d8592) until it is pointed at. Larger or coloured titles for births, marriages and deaths were tried, and were confusing. They also meant deciding which parts of a life mattered. Only an event's own photo makes it stand out.
- **Event titles:** what happened, in plain words: "Born", "Married Beatrice Birch", "Died". On the couple's own page it is just "Married". Most other events are named by their description, with the type from Gramps and the date beneath, as in "Furniture maker" above "Occupation, from 1919 to 1964". A home with no description is named by its place, with "Residence" beneath. From 48rem, the larger places follow that title in regular grey text (1.25rem). A long description is a title like any other. Titles over 60 characters were once smaller than the rest, which made them look less important, so the owner chose one size that suits them all. Using the type for those gave a run of entries all called "Military Service". Records that make little sense without their type, such as a census, baptism, burial or will, always keep it as their title. A child's birth recorded on the parents' family names the child, as in "Birth of Clara Ashford", with the parent's own age beneath the year.
- **Military service:** four or more military events in a row are a chapter on a pale band. Its heading, "Military Service" with the years they cover, is above the events, on one line at 1.75rem from 48rem, and on two at 1.375rem below. It has no dot, so that it is not read as an event, and stays at the top of the screen while its events scroll beneath it, because a run can be dozens long. To the left of the line, it was small and got in the way of the years. Every event follows, and the first always shows its year. The band is 50% of the line's person tint, and ages on it are in the darker grey (#565e6c) so that they stay readable. Titles in it leave out their type because the heading gives it. Notes in it are white. Anything else that happened meanwhile, such as a marriage, stays in its place and splits the run. Folding the events behind a button was tried, and the owner preferred to see them.
- **Event photos:** the first photo attached to an event in Gramps, up to 17rem wide, beside its words from 48rem and below them on phones. It links to the photo's page. Any others are only in the Photos section, which has the first one too.
- **Order and rhythm:** title, description, date, place, people, notes, sources. Every line except the sources is one even step from the next (line height 1.35, 0.3rem between). The date is Ink, so that it comes second. The type, place, "With" and sources are grey (#565e6c).
- **Places:** a house number always comes with its street, as in "8 Nut Street", here and everywhere else on the site. A solid grey pin, as tall as the capitals, comes before each event's place, and long places wrap beside it. Phones shorten the name to the place and its town, such as "8 Nut Street, Manchester", and add the country if the event before was in another. Larger screens and print give it in full. The other icons are the arrow after anything that opens in place, the padlock on the privacy strip, and the box and arrow after a link to another site. Events have none, because their titles already say what happened.
- **People at a shared event:** below the place, "With" and up to five people as soft tabs (weight 500), oldest first, with anyone whose birth date is not published last. From 48rem, "With" has a column of its own; below that it stands above the names. For six or more, only four show, then a plain "+ 7 more" link. Five all show, because "+ 1 more" would take as much room as the name. It opens the rest at the end of the same list, using `<details>`, and then disappears, but stays while a keyboard is on it. The new names ignore clicks for half a second, so that a double-click does not open whoever lands under the pointer. The number counts only people who can be named. Print shows everyone. Family pages and events with a partner in their title have no such list. Place pages use the same list, without "With", for three or more people. One or two stay in a sentence, as in "Arthur Ashford and Beatrice Birch".
- **Notes:** every event note is body text in a pale grey box (#f1f2f4, 0.6rem corners), so that it is not mistaken for the description. Short and long notes look the same, because an event may have several of each. One longer than 280 characters is shortened. It shows its first 80 to 160 characters, ending with a sentence if it can, and its last line fades out. Below is "Show more" in grey (1.125rem, weight 500, #565e6c, 5.8:1 on the box) with a down arrow. The rest opens in place with `<details>` and carries on in the same paragraph, with "Show less" at the end. Print shows it all. The Notes section stays as plain text.
- **Links to other sites:** a web address in any note, or in a source's author, publication details or citation, is an underlined link that ends with a small box-and-arrow icon. It opens in a new tab, and screen readers hear "opens another site in a new tab". Links to the owner's own OneDrive files are never shown. Links within the site never have the icon or open a new tab. An address over 60 characters is shown shortened with "…", but the link is complete, and print adds the full address. The other site is never told which page the reader came from.
- **People in notes:** words in a note that the owner linked to a person in Gramps, such as "Aunty Amy", have the same soft tab as any other link to a person, and stay as written. A person’s own page does not link to itself. "Show more" never cuts a linked name.
- **Opening in place:** a control that opens something on the same page ends with a down arrow, which points up while it is open, and has no underline. Underlined words lead to another page. "+ 7 more" keeps its underline, because it sits among links and its plus sign says that it adds names.
- **Sources:** the last line of an event says how many sources back it up, such as "2 sources", in grey and smaller than the lines above it (1.125rem), with a little more space above, so that it reads as a footnote. It has no icon, because nearly every event has this line. A down arrow follows, as after "Show more". It is at least 2.75rem high to tap. It opens in place, using the browser's own `<details>`, so it needs no JavaScript. It counts sources, not citations, so two pages of one newspaper are one source. An event with none has no line, and place pages leave it out.
- **Opened sources:** a pale grey panel (#f1f2f4, 0.6rem corners), set in from the event from 48rem. Each source has its linked name in Ink, then its page and date, notes and a preview of its scans in grey (#565e6c, 5.8:1 on the panel), with a thin rule between sources. The author and publication details are left to Evidence, which still lists every source. A source whose title names someone living or private has a line in grey italics on its own page: "Names someone living or private, so some details may be left out." There, a citation whose title names someone has the same line, unless its source already does. It is not repeated under events or in Evidence, which are one tap away. Nothing else has it, because it would hint that someone hidden was there. In print, only lists that the reader opened appear, at 11pt.
- **Dot:** a single date. **Rounded bar:** a period, such as a job. It does not show how long the period was. All bars are 0.6rem wide, because a wider one would look more important.
- **Side-by-side bars:** when other events clearly happened during a period, its bar moves to the left of the line and runs past them, joined to its own entry by a short link. There is room for two. A third period keeps the short bar. Estimated periods are drawn as written, because the text says that they are estimated. When two periods begin together, the longer one comes first.
- **End of the line:** the line stops at death. Burials and later events follow with a No-line Grey year and a hollow dot.
- **Ages:** in regular-weight capitals under the year, in a softer grey (#666e7c, 5.1:1 on white) so that they stay secondary. They are sized to be exactly as wide as it. Equal-width figures make every year the same width, so ages under 100 are at least 20px. From 48rem, wider letter spacing (0.12em) makes them smaller; an age over 99 may be slightly wider than its year. A period shows the age when it began. An age is shown only when the page also shows a birth date, and again within a year only if it changes. "About" is left out because the longer label would be too small to read, so an age can be a year out when only years are known. Family pages have none.
- **Without a clear year:** undated events are listed below the line, after a rule.
- **Below 22em:** the year and age go side by side above the event, which also suits very large text.

### Map

A person's page has a map after the timeline, if their events have pins in at least two places.

- **Appearance:** OpenStreetMap's own, drawn by Leaflet, with the whole life in view at first. It is up to 28rem tall with 0.6rem corners. The zoom buttons are at the bottom left, where pop-ups seldom reach. The wheel zooms only after the map has been clicked, so that nobody scrolling down the page gets stuck in it.
- **Pins:** in the page's line colour with a white edge and a round hole. They have no numbers, which were easily confused with the counts on crowded pins. Selecting one opens a card with what happened there. Its text is smaller than the page's (17px, with the place at 19px and dates and larger places at 16px), at the owner's request, so that fewer lines wrap. The larger places and each date have a line of their own. Nothing but the pins has the line colour.
- **Crowded pins:** pins that would overlap share one large circle (64px), white with a line-colour edge, with how many there are in 26px. Selecting it zooms in until they separate.
- **List:** every place below the map, in the order the person first had an event there, with a small pin, a link to its page and its events. Events have the same titles as on the timeline. The map is drawn from this list, so it never says more. The list stands alone in print and if the map cannot load. A list of more than six places shows the first five, then a "Show all 28 places" button. More than six events in one place work the same way, with a quieter "Show 19 more". Both use `<details>`, and print has everything. Pop-ups scroll instead.
- **Which point:** a house or street without coordinates uses its town's pin, and is named beside the date. Countries, states, counties and other large areas have no pin, because it would point somewhere the person may never have been.
- **On a place's page:** the same map after "What happened here", with one plain pin and no list. It opens close enough to show a whole town, or a farm and the roads around it. The pin is a picture with a name for screen readers, not a button, because a card would only repeat the page. If the pin is the larger place's, a sentence above the map says so: "The map shows Wattle Creek, because the exact spot is not recorded." A place without a pin has no Map section or tab, and print leaves the section out.

### Tree

One person is at the centre, with ancestors above and descendants below. `family-chart` places and moves the cards, and `tree-view.ts` chooses who is in view.

- **Cards:** soft tabs, square on the left and round on the right (13rem by 5.5rem), in the person tint of their own line. Someone with a photo has it in the round end, the full height of the card and 3.4rem wide, which is the golden ratio. The owner chose both. Names then start in the same place on every card. It is cropped as on their page. Nobody else has a placeholder, and their words have the whole width. First names are on one line in regular weight, with the surname below in bold capitals (both 1.25rem), then years (1.125rem), all in Ink. Capitals make surnames easy to find, and keep the small letters of names such as "McKAY". The owner chose this layout. People without a line are grey. The owner chose not to name the line on each card, although BRIEF.md asks for it, because the colour shows it. Screen readers still hear it, and stubs still name the line they lead to. The person at the centre has the full line colour and white text. Each part has one line. If the first names do not fit, those after the first become initials, as in "William C. J.", "Stepchild of Frank Ashford" becomes "Stepchild", and "Born about 1850, died 1900" becomes "c. 1850 – 1900". Screen readers hear "to" in place of the dash. Anything still too long ends with "…". The panel has the name and dates in full. A card leaves out "Dates not known", because it would be on many of them.
- **Panel:** a card that floats over the tree, 18.5rem wide, in the middle of the left third of the page. The owner chose the place. On phones it is at the foot of the tree and fills the width. It is a larger tab in the same full colour, with a 3px Paper edge that separates it from the cards behind it. The name has the same shape as on a card, with first names above a surname in capitals (1.375rem), but is never shortened. Beside it is their photo, 3 wide by 4 tall (6rem wide, or 4.5rem on phones), which the owner chose over a faint photo behind the words. Below the name are the dates. Across the whole card come how they are related to the reader, in bold, as in "Your grandfather", and the summary from the top of their page (1.125rem), which phones cut to three lines. Living people have no summary, so their card is shorter. "Open", with an arrow, is a white button that leads to their page. Screen readers hear whose page it is. "This is me" looks like a link beside it, so that there is only one button, and is offered only for people without dates. The close button gives the whole tree to the reader until they choose someone, including the person already at the centre. The tree is centred in the space beside the panel, as a whole if it all fits there, or above it on phones. Whoever has the focus, or was just added, is kept out from under it.
- **Lines:** grey (#7b8494), 2px. Each marriage's line has its own height between the rows, so that children clearly belong to one couple.
- **Stubs:** white tabs with a dashed edge in the colour of the line they lead to, its name, and an up arrow. The same tab, saying "Parents", stands above each person in the top row whose parents are on the site. It adds only those parents, who may have a tab of their own. The owner chose these over one button for a whole older generation, because they show whose line goes further back. "Children", with a down arrow, works the same way below each couple in the bottom row, and stays with the couple whose children it adds. "13 more children" has the same look without the arrow. Families of more than six children on larger screens, or four on phones, are folded to five or three. Children with children of their own are kept first.
- **Partners:** the same arrow on a partner's card means that their parents are not in this view. Choosing the partner leads to them.
- **Repeated people:** a small Ink badge, such as "×2", on each of their cards, with a sentence below the tree.
- **Controls:** in a strip below the tree, never over a card. A house, in its own box beside the zoom buttons, goes back to the start, and is faint while the tree is already there. The page has no visible heading, because "Tree" is marked in the menu and the tree needs the room. Screen readers still have one.
- **Size:** opens no smaller than 0.85, so that names are at least 17px on screen, and the tree runs past the edges instead. Readers can zoom from 0.4 to 2.
- **Movement:** cards and lines glide to their new places in 0.6 seconds, which the owner chose the library for. Choosing someone centres them. Anything else, such as opening a stub, keeps the tree still and moves it only as far as it takes to show the nearest person added. The reader's own zoom is kept until "Back to start". Readers who ask for less motion see the new view at once.
- **Keyboard:** the tree is one stop for the Tab key. Arrow keys move between people and Enter chooses. The help for this appears in the lower strip only while a card has the focus.
- **Wheel and touch:** the wheel zooms only after the tree has been used, as on the map. On phones, a swipe on the tree moves the tree and not the page.

On a person's page, a bold line under their family strip says how they are related to a reader who has chosen "This is me". "See Nora Ashford in the tree" follows their family lists. Each family's home page has "Open tree" below the search box, in a button as strong as "Search" and as wide as the whole search row, so that the two read as one group. It opens the tree on the family's starting person, whose name only screen readers hear. The panel is closed and nobody younger is shown, so that the ancestors have the whole tree. The "Children" box below them adds the next generation, and choosing anyone else shows their relatives and the panel as usual.

### Opening

A person's page opens with the person. A block of their line's colour fills the top of the page, with their line, name, dates and summary in white, and their photo flush with its edge.

- **Photo:** up to 23rem wide from 48rem, and as tall as the words beside it need. On phones it fills the width, above the name, and is up to 1.1 times as tall as it is wide. It keeps the upper part, where faces usually are. The part of a photo chosen in Gramps is used if there is one. A photo under 240 pixels wide is shown at about its own size, with 0.6rem corners, so that it is not blurred.
- **Movement:** the only one on the site besides the tree. When a reader opens someone's page by their small photo, or by the name beside it, the photo grows into the portrait over 0.6 seconds, and shrinks again when they go back. It works from any photo that links to the person: the closest family strip, a family's page, the card of someone to meet, "People to read about" and "Next, meet". Meanwhile the last page fades out (0.2 seconds) and then the new one fades in, so that the change is soft and two pages of text are not read together. The site's name and menu stay still if they are at the top of the screen on both pages. The photo is cropped afresh at every size on the way, in the same way as on the pages, and its corners square off or round, so that nothing jumps when it lands. It is off for readers who ask for less motion, and browsers that cannot do it open the page as usual.
- **No photo:** the words have the whole block. Most people have no photo, so the opening must look complete without one. There is no placeholder or drawing. The summary and the faces of their family do the work, and the foot of the page asks for a photo.
- **Summary:** up to three short sentences with no subject: the occupation they had for longest, where they were born and in how large a family, then any move to another country, marriages, how many children they had, and age at death. A smaller family is described by the parents' names instead, as in "daughter of Henry Birch and Ivy Stone". Children have a sentence of their own if some were not with a spouse who is named. Anyone with recorded parents, partners or children therefore has a summary. Most occupations are recorded at one date, such as a census, so `OccupationChooser` works out the time from the records around them. This only chooses between them, and no length of time is shown. `LifeSummary` builds it only from facts the page already shows. It says "about" when a date is uncertain, and leaves out anything unclear, such as "Clerk (maybe)". Nothing is written if nothing is known.
- **Closest family:** a strip in the line's person tint, with parents, partners, children, and brothers and sisters. Up to three are named. More are counted, with a link to the full lists. Anyone named who has a photo has it beside their name (3.25rem square, 0.6rem corners, no alternative text, because the name follows). The links are bold Ink without tabs, because the strip is already tinted. Step and foster relatives are only in the full lists, which explain them.
- **Living people:** only the line and name, with the full family lists straight after. They have no summary or strip.
- **Next person:** the page ends by leading on to one close relative: "Next, meet", their name (1.75rem, underlined, in their line colour), and how they are related, such as "who married Arthur in 1927". It is a block in the person tint of the relative's own line, with 0.6rem corners and their photo if they have one, and all of it is one link. It comes after the last section, above the correction button. Only relatives who have died and have a summary or photo are offered. `NextPersonChooser` chooses for the whole site at once, so that following the links is a walk through the family and not a step back and forth between two people. A living person's page has it too, and says only how they are related. It shows the relative's photo there as well, because they have died and it is already on their own page. Step and foster relatives are left out. A family page ends in the same way, with the child who has the most to show ("William and Edith’s son") or, if there is none, one of the couple. Print leaves it out.
- **Print:** the block becomes white, with the name in the line colour.

A family's page opens with the couple, or the single parent, on the same block.

- **Above the block:** the line label sits on the desk, lined up with the page's left edge, because it leads away from the couple. On a person's page it is still inside the block.
- **Layout:** side by side from 48rem, with the marriage between them. On phones, one is above the other with the marriage between, because side by side would leave each a third of the width.
- **Names:** given names at 1.375rem in bold, with the surname beneath at 2.125rem, or up to 3rem from 48rem. Every name then has the same shape, so a long one does not unbalance the couple. The two share rows, so that their surnames and dates are level even if one person's given names wrap. A surname with a word over 11 letters is smaller, so that it does not break. Letters after a name, such as "PhD", are small beside the surname. Only the surname is underlined, but the photo, name and dates are one link.
- **Dates:** 1.25rem, regular, in the line's person tint (at least 4.9:1), so that they are clearly not part of the name. If either person's dates are long, both take two lines, breaking after the dash or before "died".
- **Marriage:** "Married", then the year in large figures and the town. It has the year only if the date is simple enough, and "about" if it is uncertain. With no marriage to show, it says "and".
- **Photos:** always the same size, up to 17rem wide, or 6.5rem on phones. If either is under 240 pixels wide, both are at most 11rem. Someone without a photo has their name level with the marriage.
- **Children:** a strip in the line's person tint, like the closest family on a person's page. It takes the place of a Family section, so that nobody is listed twice. Each child has a face, name and dates. If any child has a photo or is treated as living, everyone without a photo has a faint tile with their initial, so that the names line up and no brother or sister is singled out as living. Otherwise there are only names. The heading is "Their 8 children", or "Children in this family" if any has another relationship, which is written below their dates.
- **Heading:** screen readers hear "Arthur Ashford and Beatrice Birch" as the page's title, before the links to each person.
- **Living partner:** the names, the year they married, the children, and a timeline of births, adoptions and marriages with only the year, with the privacy strip above. There are no photos of the couple and no places.
- **Print:** the block and strip become white, with surnames in the line colour. Children are in two columns, without the initials.

### Photos and scans

Images keep their proportions, up to 24rem high for photos. Scans are up to 17rem high on their source's page. Everywhere else, under an event or in Evidence, a source shows only its first scan, up to 4.5rem high, beside "See the citation" or "See the citations". There is no number, because one citation can have many scans. A single scan opens on its own page, and more open the source's page. Each is a link that opens the image on a page of its own, with its caption, if any, below. Hovering outlines it in the line colour. Large images use smaller copies here. The page keeps space for each image before it loads, so nothing moves while reading. Screen readers hear each image as "See larger photo" or "See larger scan", followed by its caption or where it comes from.

**More than 12 photos** become rows of small ones, about 6.5rem high on phones and 9.5rem from 48rem. They grow to fill each row, so every photo in a row is equally high and none is cropped, because cropping could cut off a face. The last row keeps its size and may be short. The gaps are 0.75rem, or 1rem from 48rem, and the corners 0.4rem. Captions do not fit here, so they appear only on each photo's own page. The first 12 show, in the order of Gramps, then a "Show all 71 photos" button opens the rest in the same rows, using `<details>`. The button moves below them and becomes "Show fewer photos". Print shows only the photos that are open.

### Photo and scan pages

The caption is the title, followed by links back to every page that shows the image. The page takes the line colour of the people and families that share the image, or No-line Grey if they differ. A photo is as wide as the page on phones. From 48rem it is also kept low enough to fit on the screen below the buttons.

If a page has several photos, "Previous" and "Next" buttons sit above the photo, so that they stay in one place, with "Photo 5 of 71" beside them, or above them on phones. The left and right arrow keys do the same. At either end, the button that has nowhere to go is pale grey. A photo on several pages follows the page the reader came from, and says whose it is. Without JavaScript, it follows the first of them. Going back returns to the same photo, opening the full list if needed. A scan stays wide enough to read, and scrolls sideways inside its border on phones.

### Evidence

Each document has a bold title, then its author, publication details, citations, notes and scans. A rule separates it from the one before. A source page lists each part of the source once, followed by the people, families and places it mentions.

### Site header

On the desk above every page: the site name (a link home), "Home", "Tree", "Surnames", "Search", then a white button with the side that the site is showing and its line label. The current page's link is bold. On phones the header takes three short rows and is not sticky.

The button opens one menu for who the reader is and what the site shows, because readers took them for the same thing:

- **You are:** the reader's name in a soft tab of their line, with a cross in its round end that takes it back. Before they have said who they are, "Who are you?" leads to Search, which then explains what to do and looks on every side. Their name is then also in the button, in smaller grey text below the side and lined up with it.
- **Show:** every side and "Everyone", with "Showing" beside the current one. Choosing one opens its home page. Before a side is chosen, the button says "Choose your side of the family".
- **How they fit together:** saying "This is me", in the tree or on a living person's page, also shows the reader's own side, or everyone if they belong to several. After that the side is only a filter. Changing it never changes who the reader is, and taking back "This is me" leaves the side as it is. `me.ts` holds these rules, and everything stays in the reader's browser.

The menu closes when the reader presses Escape or goes elsewhere on the page.

### The question

"Which side of the family are you from?" appears on the home page until it is answered. After that, the header changes the side. Each answer is a large index tab filled with its line colour, with the line's name. "Show everyone" is a shorter grey tab below. A line under the answers offers "find yourself by name" instead.

### Home page

One for each side, in its line colour: the family's name, such as "Ashford Family", the search box, someone to meet, people to read about, the family in numbers, up to six photos, then the most common surnames, with the most people first. It belongs to no single person, so the family's name always comes first and the person to meet changes every day. The family's name comes from the line's name in the settings: a final "Line" or "family" becomes "Family", and any other name is used as it is. The one for everyone is headed "Explore the family", because "Everyone" means nothing to a newcomer, with "Choose a family, or search for anyone by name." below. It starts with a large index tab for each family, two to a row, so that it is the way back to all of them once the question has been answered. Then it has only the search box and surnames. Someone to meet and the photos are on each family's own page. From 64rem, side tabs on the page's right edge switch between sides. The current one has the full line colour and is wider. The others have their line's tint and Ink text.

**Someone to meet** is a portrait card in the line colour (0.8rem corners): the photo, "Meet", their name (2.125rem, underlined), dates and summary. The whole card leads to their page. From 48rem the family's name has the full width, and the card stands below it, to the right of the search box and 23 to 26rem wide. Its photo is then small (7.25 to 8.5rem wide) and to the left of the words, the name is 1.75rem, and a card with a photo leaves out the summary, so that the card and the search box are about equally high. On phones the card comes after the search box, at full width, with the photo above the words. It is cropped to no taller than 0.9 (width to height), keeping the upper part. On the day someone was born or married, they come first, with the reason in a white index tab above the name, such as "Born on this day in 1901". Only an exact recorded day counts. On other days, people take turns. Everyone with a photo has a turn, and people without one join in only if there are fewer than 14 faces. They have all died, carry the line and have a summary. The reader's browser chooses, using its own date, so the site does not need building each day. Without JavaScript, it is always the same person. With fewer than two people to choose from, it is left out.

**People to read about** lists up to six people of the line who have died and have the most events, photos, notes and sources, in order of birth. Births of their children do not count. Each has a ruled row with their name, years and a small photo, if there is one, and a bar from birth to death in the line colour. All the bars share one scale of round years, with Rule Grey lines, that stops at the current year, which has no line or label of its own, so that readers can see whose lives overlapped. From 48rem a bar has the shape of an index tab. A dot means that only one of the two dates is known. From 48rem, the names, scale and photos form three columns. Below that there is no grid: each life is a slim Rule Grey track (0.5rem) under the name and years, with the years lived in the line colour, and the track also separates one person from the next. Days and months are left out, so that the years fit on one line and the rows stay short. The bars only repeat the years, so screen readers skip them. With fewer than two people, the section is left out.

**The family in numbers** gives the number of people on the side, the earliest birth, the longest life, the largest family, the place with the most events and the most common first names. Each sits under a rule, with its value at 1.9rem in Ink and a link below. The number of people and the first names include living people, as the surname list does. Nobody treated as living is named in the others. A fact is left out if there is too little to compare. Everything comes from what the site already shows.

### Showing one side

The chosen side filters lists, counts and home page photos, and comes first in search. It never blocks a page. A person, family, place or photo page outside it has a note above the title, in a box or, on a person's page, a grey strip along the top: "This page is from the Birch Line. The site is showing the Ashford Line." A page with no line of its own says "another part of the family" instead. It names the page's side first, because that is what the reader is looking at. Source pages have no note.

Surname pages say how many people they leave out, and offer to show them on that page. Doing so never changes the reader's saved side. Surname lists leave out the label of the line that is showing, because it would be on nearly every row. Search results have no line labels, because the owner found them unnecessary beside the colour.

### Surnames

Letters stand in a column beside their surnames from 48rem, and above them on phones. Each surname has a rule above it and its number of people on the right. A long list starts with links to each letter, and each letter ends with "Back to top" below 64rem. People with no recorded surname come last.

### Search

Results appear while typing, people before places, in the same style as a list of relatives. Everyone who matches is in one list, with the side that is showing first. A line of text says what was found, such as "Found 5 people, with the Ashford Line first." if some are from other sides. Screen readers hear the count once typing pauses. Forty results show at first, with a button for the rest. The search stays in the address, so going back from a person shows the same results. When nothing matches, names that differ by a letter or two are offered as close. When there are none of those either, the page suggests checking the spelling and links to the surnames.

## Do's and Don'ts

### Do:

- **Do** take line colours from `--line`, and let the settings order decide which one a page uses.
- **Do** put the line's name beside its colour in ink.
- **Do** keep all screen text at 1.25rem or larger, except captions, an event's sources and the years in "People to read about".
- **Do** underline links in text, lists and the correction button. Tabs rely on their shape and gain an underline on hover.
- **Do** keep the visible focus outline (0.2rem, in the line colour).
- **Do** leave out empty sections and their tabs.
- **Do** test with long names, many relatives, no photo, and almost no information.
- **Do** use only invented people in examples and screenshots.

### Don't:

- **Don't** use a line colour as decoration, or on its own to show who belongs to a line.
- **Don't** give someone without a line one of the four line colours. Use No-line Grey (#565e6c).
- **Don't** hide sections behind the tabs. They only jump to content that is already on the page.
- **Don't** add shadows. The page is flat paper on a desk.
- **Don't** use Rule Grey (#cfd4dc) for text.
- **Don't** crop scans or round their corners.
