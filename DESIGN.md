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
    fontSize: "1.5rem"
    fontWeight: 400
    lineHeight: 1.3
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
  relative-link:
    textColor: "{colors.ink}"
    typography: "{typography.title}"
    padding: "0.5rem 0"
  portrait:
    rounded: "{rounded.control}"
    width: "12.5rem"
    height: "14rem"
  portrait-small-screen:
    rounded: "{rounded.control}"
    width: "7.5rem"
    height: "8.5rem"
---

# Design System: Forebears

## Overview

**Creative North Star: "The Address Book"**

Each person has a white page in the family's address book, lying on a cool grey desk. Their name is large at the top, ruled rows hold the facts, and index tabs mark the sections. The Stationery colours give the page its personality: one strong line colour for the name, tabs and button, with everything else in ink, white and grey.

The design serves relatives reading on phones and larger screens, many of them older. Text is large, contrast is strong, links look like links and nothing moves. The tabs are ordinary links to sections of one continuous page, so no content is hidden behind them.

The person page came first. Family, place, source, photo and scan pages use the same parts, with a smaller title.

**Key Characteristics:**

- White page on a cool grey desk, with no shadows
- One line colour for each page
- Index tabs with a square left side and a rounded right side
- Ruled rows with a heading column on larger screens
- One typeface, never smaller than 20px on screen
- Static HTML and CSS, with no JavaScript or animation so far

## Colors

Cool, plain neutrals carry the page, and one deep Stationery colour identifies the family line.

### Primary

The four line colours are data. They follow the order of the branches in the settings file. `PageLayout.LineClass` puts the matching class on `<body>`, which sets `--line` for the page.

- **Stationery Red** (#a82f1c): line 1, the first branch in settings.
- **Stationery Blue** (#1d4f91): line 2.
- **Stationery Green** (#1f6846): line 3.
- **Stationery Purple** (#6b3a86): line 4.

On a page, `--line` colours the name, tabs, correction button, link hover, focus outline and text selection. A line label sets its own `--line`, so its marker can differ from the page. White text on each line colour, and each line colour on white, has a contrast of at least 6.5:1.

The frontmatter components use line 1 as their example. In the build they use the page's `--line`.

### Neutral

- **No-line Grey** (#565e6c): takes the place of a line colour for people without a line.
- **Desk Grey** (#e4e7ec): the background around the page, and behind the site name.
- **Paper White** (#ffffff): the page, tabs for other sections, and text on a line colour.
- **Ink** (#22252b): body text, headings and links.
- **Rule Grey** (#cfd4dc): row rules and scan borders only. It is too pale for text.

### Named Rules

**The Named Line Rule.** A line colour identifies a person only when the line's name is beside it in text. Grey means the person has no line.

**The One Line Rule.** A page takes one line colour. Another line's colour appears only in the small marker beside that line's name.

## Typography

**Display Font:** Gabarito (with system-ui and sans-serif fallbacks)
**Body Font:** Gabarito (with the same fallbacks)

Gabarito is rounded and friendly but clear at large sizes. It is self-hosted in Latin and Latin Extended files, covering weights 400 to 700. The page uses 400 for body text, 500 for large text (names, headings and timeline years) and 600 for bold text near body size. Large text already stands out by its size, so heavier weights made the whole page feel dense. Font smoothing is set so that Macs do not thicken the text. 400 is the lightest weight Gabarito has.

### Hierarchy

- **Display** (500, `min(1.1rem + 5.5vw, 5.5rem)` from 48rem, `clamp(2rem, 9.6vw, 2.75rem)` below, line height 1): the person's name, in the line colour. Long names wrap evenly and may break anywhere if they must.
- **Page title** (500, `clamp(2.25rem, 1.5rem + 3.2vw, 3.75rem)`, line height 1.05): the heading of family, place and source pages. Photo and scan pages use the headline size, because captions can be long.
- **Headline** (500, `clamp(1.75rem, 1.6rem + 0.7vw, 2.125rem)`, line height 1.15): section headings.
- **Site name** (500, 1.5rem, line height 1.5): the name from settings, on the desk above the page.
- **Life dates** (400, 1.5rem, line height 1.3): the dates beneath the name.
- **Title** (600, 1.4375rem, line height 1.25): relatives' names. Document titles use the same size with a line height of 1.3.
- **Body** (400, 1.25rem, line height 1.5): everything else, including captions and family row headings. Notes, document details and text in rows are at most 65ch wide.
- **Body strong** (600, 1.25rem, line height 1.5): event titles, dates on place pages, tabs and the correction button.

### Named Rules

**The 20px Rule.** No text on screen is smaller than 1.25rem (20px at the browser's default size). Print sets body text at 12pt.

## Layout

The page is a single column that reads in one order: name, dates, line and photo; close family; life; photos; notes; evidence; then the correction button. Sections with nothing in them are left out, along with their tabs.

- **Below 48rem:** the white page fills the screen's width. Rows stack, with the heading above its content. The portrait sits to the right of the dates and line, below the name. The "Jump to" tabs come after close family.
- **From 48rem:** rows gain a 14rem heading column. Relatives flow into columns at least 16rem wide. The portrait grows and stands beside the name.
- **From 64rem:** the page and a 10.5rem tab column sit within a maximum width of 83rem, including 2rem side padding. The tabs stay in view as the page scrolls.

Page padding scales with the screen (`clamp(1.25rem, 4vw, 3.5rem)`). Sections start 3.25rem below the last, except close family, which follows the introduction after 1.75rem. Rows have 0.8rem above and below their content, and documents have 1.1rem. Photos and scans wrap with gaps of 1.75rem down and 1.5rem across.

When printed, the desk, tabs, skip link and correction button are removed, and rows and figures avoid splitting across sheets.

## Elevation & Depth

There are no shadows. Depth comes only from white paper against the grey desk. Tabs join the page's right edge, and the current tab is wider than the others (10.5rem instead of 9.5rem).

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

- **Below 64rem:** a wrapping row beneath a visible "Jump to" heading. Every tab has the line colour and white bold text, and is at least 3.25rem high. The Family tab is left out because that section has just been read.
- **From 64rem:** a sticky column on the page's right edge, starting with Family. Tabs are 9.5rem wide and at least 4.75rem high. The heading remains for screen readers.
- **Current tab:** with three or more tabs, browsers that support `:target-current` give the line colour only to the current tab, which is also wider. The others are white with ink text.
- **Fallback:** all tabs have the line colour in other browsers, and on pages with two tabs, which are too short to scroll each section to the top.
- **One or two tabs on phones:** the "Jump to" list is hidden when it would hold a single link to the section right below it.
- **No tabs:** a page with only one section has no tabs.
- **Way back:** below 64rem, pages with tabs end with a "Back to top" link.
- **Hover:** the label is underlined.

### Buttons

- **Correction button:** an email link at the end of every page, filled with the line colour. It has bold, underlined white text, 0.6rem corners and generous padding (0.85rem by 1.4rem). The email address is written below it, for readers whose device has no email app set up.
- **Hover:** the text stays white and its underline thickens.

### Links

- **Default:** underlined, in the colour of the surrounding text. The underline is 0.09em thick and offset by 0.17em.
- **Hover:** the text takes the line colour and the underline thickens to 0.16em.
- **Focus:** a solid outline in the line colour (0.2rem thick, 0.2rem away). This applies to every focusable element.
- **Skip link:** "Skip to the page" appears at the top left on focus, on a white background.

### Line label

A small tab-shaped marker in the line's colour, followed by the line's name in ink. It appears under the person's name, and beside a relative whose line differs from the page's.

### Rows

The ruled lines of the address book. Family rows have a regular-weight heading, such as "Parents", then relatives' names as bold links with their dates, relationship and line label below. Events on place pages have a bold date, then a bold title with the details below.

Each partner and the children of that couple form one group. Rules divide whole groups, never a partner from their children. The children are set in beside a 2px Rule Grey line, under "Their children". Children with no partner shown go in a group of their own. If one is a stepchild or foster child, the heading is "Children in this family".

Full brothers and sisters come first. Half-siblings follow in one row for each couple, with the parents named under the heading.

"More about this family" appears only when the family's page has events, photos, notes or documents, so that it never leads to a page that only repeats names.

### Timeline

Life on person and family pages is a vertical line in the page's line colour, with large years to its left and the events to its right. Spacing is even, not to scale.

- **Years:** 1.9rem, or 2.5rem from 48rem. Events in a row that share a year show it once, beside the first. Screen readers still hear it for each event. The rest of the date goes beneath the event's title. The wording keeps any doubt, such as "About 1870".
- **Event titles:** the event type from Gramps, such as "Residence" or "Education". A shared event also names the partner, as in "Marriage to Beatrice Birch".
- **Places:** a solid grey pin comes before each event's place, and long places wrap beside it. It is the only icon. Event types have none, because their titles already say the same thing.
- **Dot:** a single date. **Rounded bar:** a period, such as a job. It does not show how long the period was. All bars are 0.6rem wide, because a wider one would look more important.
- **Side-by-side bars:** when other events clearly happened during a period, its bar moves to the left of the line and runs past them, joined to its own entry by a short link. There is room for two. A third period keeps the short bar. Estimated periods are drawn as written, because the text says that they are estimated. When two periods begin together, the longer one comes first.
- **End of the line:** the line stops at death. Burials and later events follow with a No-line Grey year and a hollow dot.
- **Ages:** in regular-weight capitals under the year, in a softer grey (#666e7c, 5.1:1 on white) so that they stay secondary. They are sized to be exactly as wide as it. Equal-width figures make every year the same width, so ages under 100 are at least 20px. From 48rem, wider letter spacing (0.12em) makes them smaller; an age over 99 may be slightly wider than its year. A period shows the age when it began. An age is shown only when the page also shows a birth date, and again within a year only if it changes. "About" is left out because the longer label would be too small to read, so an age can be a year out when only years are known. Family pages have none.
- **Without a clear year:** undated events are listed below the line, after a rule.
- **Below 22em:** the year and age go side by side above the event, which also suits very large text.

### Portrait

One photo, cropped to 7.5rem by 8.5rem, or 12.5rem by 14rem from 48rem. With no photo, the space is simply left out. There is no placeholder.

### Photos and scans

Images keep their proportions, up to 24rem high for photos and 17rem for scans. Each is a link that opens the image on a page of its own, with its caption, if any, below. Hovering outlines it in the line colour. Large images use a smaller copy here and the full size on their own page. The page keeps space for each image before it loads, so nothing moves while reading. Screen readers hear each image as "See larger photo" or "See larger scan", followed by its caption or where it comes from.

### Photo and scan pages

The caption is the title, followed by links back to every page that shows the image. A photo fills the width of the page. A scan stays wide enough to read, and scrolls sideways inside its border on phones.

### Evidence

Each document has a bold title, then its author, publication details, citations, notes and scans. A rule separates it from the one before. A source page lists each part of the source once, followed by the people, families and places it mentions.

## Do's and Don'ts

### Do:

- **Do** take line colours from `--line`, and let the settings order decide which one a page uses.
- **Do** put the line's name beside its colour in ink.
- **Do** keep all screen text at 1.25rem or larger.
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
- **Don't** make reading or moving around the person page depend on JavaScript.
