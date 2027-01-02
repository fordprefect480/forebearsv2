# Decision log

Why the site is the way it is. `BRIEF.md`, `PRODUCT.md` and `DESIGN.md` say what the rules are now. This file says how we got there, including ideas that were tried and dropped.

It was written on 1 January 2027 from the conversations held while building the site, from 23 December 2026 onwards, and checked against the commits up to `0f2993e`. Choices that came with the original brief are not repeated, because their reasons were not discussed.

**How to read it**

- "Why" is the reason given at the time. Many were put forward by Claude and accepted by the owner. Where the owner gave their own reason, or went against the recommendation, the entry says so.
- "Reason not recorded" means that nobody said why. Nothing has been guessed.
- All names are invented. This repository is public, so never add real family details here.

**Adding to it:** add an entry when a choice would be hard to work out from the code, or when something is tried and rejected. Give the date, the decision, why, and what was turned down. If a decision changes, keep the old entry and say what replaced it.

**Contents:** [Project](#project) · [Family lines and who is living](#family-lines-and-who-is-living) · [Privacy](#privacy) · [Look and feel](#look-and-feel) · [People and family pages](#people-and-family-pages) · [Timeline](#timeline) · [Photos, sources and maps](#photos-sources-and-maps) · [Home page and search](#home-page-and-search) · [Interactive tree](#interactive-tree) · [Editing the tree in Gramps](#editing-the-tree-in-gramps) · [Still open](#still-open)

## Project

### Keep the repository public
**23 Dec 2026.** The code is public. The family's data never is: the Gramps export, photos, settings, reports and built site are all ignored by Git.

- **Considered:** a private repository, which Claude suggested as an extra safeguard.
- **What follows:** commits are checked for family details before they are pushed, and tests and examples use invented people.

### Commit straight to `main`
**23 Dec 2026.** The owner asked for this after milestone 1 was committed on a branch. Reason not recorded. Worktrees with their own branches were still used when several sessions worked at once.

### Publish last
**26 Dec 2026.** The order became milestones 1, 2, 4, 5, then 3 (login and publishing).

- **Why:** relatives' first visit should be to a finished site, and there is more time to check the photos. Nothing in milestones 4 or 5 depends on publishing.
- **Given up:** finding any Cloudflare problems sooner.

### Use a few small libraries where they earn their place
Milestone 1 used only the .NET standard library. Since then:

| Library | Date | Why |
|---|---|---|
| SkiaSharp | 23 Dec 2026 | Makes smaller copies of photos, so that pages load faster on phones |
| LibTiff.NET | 30 Dec 2026 | SkiaSharp cannot read TIFF files, and many scans and some portraits are TIFFs |
| Leaflet | 1 Jan 2027 | Draws the maps |
| `family-chart` and D3 | 1 Jan 2027 | Draw the tree ([why this one](#use-family-chart-and-fix-its-marriage-lines-ourselves)) |

The TypeScript compiler is used only when building. The browser libraries are kept in the repository, so nothing but the map pictures loads from another site.

### Let pages depend on JavaScript
**1 Jan 2027.** The owner removed the rule against it: "I don't mind having JavaScript on the page." This made a real, zoomable map possible. Many parts still work without it, because they use links and `<details>`.

### Do not design mainly for older readers
**1 Jan 2027.** The owner said that too much was being read into readers' age: "It's just a minor thing to keep in the back of your mind."

- **What changed:** `PRODUCT.md`, `DESIGN.md` and `BRIEF.md` were softened the same day. The rules on text size, contrast and motion stayed, but no longer rest on age.
- **Reading this log:** some earlier choices were argued for partly on that basis. They can be looked at again.

### Keep facts apart from their wording
**2 Jan 2027.** The code used to work some things out from words meant for readers, such as the title "Marriage" or the date "about 1927". The owner asked for a plan to change that, then for Gramps' own rules to be checked first, and approved all four steps.

- **Why:** a change of wording could quietly change what the site decides, and a word with two meanings could mislead it.
- **How:** each fact is recorded once, when the export is read, and the wording is made from it. This was checked against the definition of Gramps XML 1.7.2 and the code in Gramps 6.0 that writes it.
- **Event types:** each event has a kind. Gramps always exports its own types under fixed English names. A type that a user added is only ever a name.
- **Relationships:** each has a kind as well as its words. "Unknown" is now kept apart from birth when the export is read, and so are "None", "Sponsored" and relationships that a user added. Pages still show no label for them. The build also stops if a page would show that a living person was adopted.
- **Dates:** each keeps its form, day, month, year, and whether it was estimated or calculated, and one class (`DateWords`) writes it in words. All the wording was compared for 130 forms of date, and for every pair of them as a birth and a death, and none changed. The events of living people carry only a year, and the build stops if they carry more.
- **Dates with no year:** Gramps writes these as "????-03-02", and pages showed that as it was. They now say "2 March (year not known)".
- **Places:** the map had split names at commas, which cut a place whose own name has one. The parts of a name now stay apart.
- **Left alone:** hidden names in notes, links to OneDrive, and descriptions of occupations, because the text is the only source. Event types that a user added are still searched for words such as "Wedding" when deciding what to hide.

### List links to events that are not shown
**2 Jan 2027.** An event is on someone's page only if their role in it is "Primary", or "Family" for a family. Any other role was skipped without a word. The report now lists these, so that the owner can correct a role in Gramps.

## Family lines and who is living

### Report untagged children of a tagged mother separately
**23 Dec 2026.** An untagged child of a tagged father is a "likely gap". If only the mother is tagged, the child is listed as "worth checking".

- **Why:** children take their father's line, so the second case may be correct.

### Stop branches at unusual parent relationships
**23 Dec 2026.** "None", "Sponsored", "Other" and custom relationships do not pass a branch on. The report lists them so that they can be corrected in Gramps.

### Count cremation and probate as proof of death
**23 Dec 2026.** The brief named only death and burial. Probate normally follows a death, so it is good evidence of one.

- **Safeguard:** the report lists anyone who counts as having died only because of a probate record, so that the owner can check them.
- **Considered:** adding cremation only, which Claude suggested.

### Count a private death record as proof of death
**23 Dec 2026.** The record itself stays hidden, but the person is treated as having died.

- **Safeguard:** the report lists everyone this applies to, so that the owner can check them.
- **Considered:** ignoring the record, which Claude suggested. The person might then be treated as living, and their page would show only a name and family links.
- **Accepted cost:** publishing the person's other details reveals that they have died.

### Name each side by surname
**26 Dec 2026.** The owner asked for names such as "Ashford Line" in place of "Paternal grandfather's line". The wording comes from the settings file, so it can also be "Ashford family".

### Let the settings choose each side's colour
**1 Jan 2027.** The owner already uses a colour for each side in their own records, and asked for the site to match. The four colours themselves did not change.

- **Turned down:** putting the branches in a different order, which would also change the order of every list and the side that readers' browsers have remembered.

## Privacy

### Leave out scans linked to someone living or private
**23 Dec 2026.** They are listed in the report.

- **Why:** the generator cannot read a scan, and a certificate or census page can name a living person.
- **Turned down:** leaving out every scan, which is safest but would hide all the certificates and census pages.

### Show all notes except private ones, and hold back any that name someone living
**23 Dec 2026.** The owner chose to show notes unless they are marked private. Notes that contain a living or private person's full name are also held back and listed.

- **Known limit:** first names and nicknames alone are not caught.

### Say that details are private, without saying that the person is alive
**28 Dec 2026, moved 30 Dec.** Living people's pages say "Details of living people are kept private".

- **Why the message:** the owner wanted readers to see that details are hidden on purpose.
- **Why this wording:** the generator also treats people as living when it cannot tell, so "this person is alive" could be wrong. The owner also turned down wording with "we" and "this person may be living".
- **Why a strip along the top:** below the name, and then as a label above it, the message looked too much like part of the person's details.

### List living people in search and surnames by name only
**26 Dec 2026.** Their pages already show their name, line and family links, so this reveals nothing new.

### Keep a shared event when someone at it is living or private
**26 Dec 2026.** People who have died keep the event, and the hidden person is never named or counted. Before this, the event was left off everyone's page.

- **Still left out:** births, baptisms, marriages and similar events, because their dates belong to the hidden person too. Notes and scans are also left out.
- **Descriptions stay, and the report quotes them:** wording such as "Household of seven" could hint at someone. Claude leaned towards dropping descriptions. They were kept, and the owner read through the first list and found nothing to change.
- **What follows:** read that list again whenever shared events are added.

### List every source, even if its title names someone hidden
**30 Dec 2026.** The owner asked for every source to be listed, with a subtle warning. Before this, the whole source was dropped.

- **Scans of these sources are left out.** This was settled while checking the change on the owner's own computer, before the site was online. A scan probably concerns the person named and cannot be checked, so the owner chose to leave them out.
- **The warning appears once,** on the source's own page. The owner found it unnecessary in Evidence as well.

### Show citation titles that name someone hidden
**30 Dec 2026.** They follow the same rule as source titles.

- **Why:** with the title hidden, only a date was left, which looked like a mistake. Source titles already had this exception.
- **Accepted cost:** it reveals a little more, such as who was interviewed.
- **To hide one:** mark the citation as private in Gramps.

### Do not mistake part of a longer name for a living person
**30 Dec 2026.** "Owen Moss" inside "Owen James Moss" no longer counts as the living Owen Moss, if Owen James Moss has died and is not private. Anything that could be either person stays hidden.

- **Why:** people are often named after their relatives, and someone who had died had lost their portrait and records because of it.
- **How it was agreed:** the owner looked through everything the rule would reveal before approving it.

### Show living people's births, adoptions and marriages by year, on family pages only
**1 Jan 2027.** The owner wanted family pages to show all the family's events, but was unsure how much was too much.

- **Why only the year:** a full birth date and birthplace are often used to check someone's identity. A year mostly tells relatives what they already know, although it does give away an age.
- **Adoptions** were left out at first as too sensitive. The owner then chose to include them. Engagements, separations and divorces stay hidden.
- **Turned down:** no dates at all, and full dates without places.

### Never let the order of a list hint at a hidden date
**26 Dec 2026.** The owner asked for children to be listed by birth year. Living people come last, in their Gramps order, because a place between two dated siblings would give away roughly when they were born.

### Publish living people's gender
**1 Jan 2027.** An exception to "only a name and family links". The owner asked why a relative was "your brother or sister" when Gramps knows which.

- **Why:** the words are worked out in the reader's browser, so the gender has to be in the site's files. First names usually give it away already.
- **Limits:** it is never shown by itself, and is left out if the person's name is private.
- **Turned down:** "sibling", which publishes nothing new but has no everyday match for "aunt or uncle".

### Stop the build if a living person's details would show
**1 Jan 2027.** Claude added this while tidying the code. After the privacy rules have run, a separate check (`LivingDetailsCheck`) looks at every living person's page and at the family pages they are on. If any says more than it may, no website is written.

- **Why:** the rules run in many places, and a new kind of detail could be added without one. The check lists what is allowed, so anything new stops the build until someone allows it on purpose.
- **Not covered:** words inside notes and titles, place and source pages, and people who are private but not living.

### Leave out links to OneDrive
**30 Dec 2026.** The owner asked for this. The links are for the owner's own research, and could let any reader open those files.

### Use OpenStreetMap's own map pictures
**1 Jan 2027.** OpenStreetMap learns a reader's internet address, the area they view and the site's address, but never whose page is open.

- **Turned down:** a simple map drawn by the generator. Claude first suggested it because it tells no outside company anything, but it has no streets and cannot be zoomed.

### Turn names linked in Gramps notes into links
**1 Jan 2027.** The owner's wording stays, so "Aunty Amy" links to her page. Names of people who are living or private stay as plain text, with no sign that they were linked.

## Look and feel

### Use the address book look
**23 Dec 2026.** Chosen from eight sketches. The owner asked for a "clean, professional look" with "some personality".

- **Turned down:** garden label, signature quilt, community cookbook, souvenir tea towel, museum label, branch line and a plain version.
- **Colours:** "Stationery" was chosen over Eucalyptus, Navy cover and Sea glass. Reason not recorded.

### Try the "branch line" look, then stay with the address book
**25 Dec 2026.** The owner asked to switch to a railway map style, with a bold line running from parents to children. The person page was built on the `branch-line-look` branch. It was never approved or merged, and work carried on with the address book. Reason not recorded.

### Use lighter text
**26 Dec 2026.** The owner found the text too heavy throughout. Everything except body text had been fully bold. Large text already stands out by its size, so it went down the most.

### Put a soft coloured tab behind every link to a person
**26 Dec 2026.** The owner's reason: it makes people stand out from the rest of the text, of which there is a lot.

- **Turned down:** colour only on hover (phones have no hover), a coloured underline (Claude's choice) and a small marker before the name.
- **The line's name was dropped from these links** to keep pages calm. It is still at the top of each person's page, in search and in surname lists.
- **Shade:** a greyer version was tried and undone. The tabs are light, but keep their colour.

### Tint the background for the reader's side
**30 Dec 2026.** The owner suggested keeping the background in step with the chosen side, so it does not change when reading about another side. From 26 December it had followed the person's own line.

### Underlines lead to another page, and down arrows open in place
**30 Dec 2026.** "Show more" was first an underlined link, and the owner said that it looked too much like content.

- **Why:** underlining already meant "this goes to another page". The arrow says that it opens here.
- **The sources line** had a document icon for a short time. The owner said that nothing showed it would open in place, so it got the same arrow.

### Do not make section headings collapsible
**26 Dec 2026.** The owner asked about it, Claude advised against it, and it was left alone. A closed section can look empty, and the tabs already jump to each section. Long parts, such as photos and notes, are shortened instead.

### Do not capitalise surnames across the site
**30 Dec 2026.** Mocked up at the owner's request, and not taken further.

- **Against:** it is louder, interrupts sentences ("Married Beatrice BIRCH in 1927"), wraps more, and loses spellings such as "McDonald".
- **Exception:** the tree's cards do use capitals ([see below](#put-surnames-in-capitals-on-a-line-of-their-own)).

### Write lifespans with an en dash
**1 Jan 2027.** "1901–1970", not "1901 to 1970". The owner found a dash easier to read and chose it for the whole site.

- **Exception:** estimates such as "1892 to 1896 (est.)" keep "to". With a dash, a guess at one birth year would look like a child who died at four.

## People and family pages

### Open each page with the person, not with lists
**30 Dec 2026.** The owner's reason: "The goal of the site is to help people learn about these individuals, it should showcase the person!"

- **What changed:** pages used to put close family straight after the name, which the owner chose on 23 December. They now open with the portrait, name and a short life summary, then a slim family strip and the timeline. Full family lists come later.
- **Summaries use only facts from Gramps.** Nothing is invented.
- **The rest of the plan** was built the same day: a clearer timeline, fuller pages for people without photos, someone to meet on the home page, "Next, meet", and one movement.

### Make pages without photos feel complete
**30 Dec 2026.** Most people who have died have no photo. Their pages have a fuller summary, photos of close relatives, and a "Send a photo" button. Pages of living people never ask for one.

### Name the occupation held for longest
**1 Jan 2027.** The owner asked for this. The summary had used the job recorded most often, so an apprenticeship could win. Most jobs are recorded on a single date, so their length is estimated from the records around them. The estimate is never shown.

### Open family pages with the couple, then their children's faces
**30 Dec 2026.** Designed over several rounds of mock-ups.

- **Side by side, with the marriage between them,** was the owner's idea. On phones one is above the other, because side by side would leave each only a third of the width.
- **The children's faces** were kept because the owner liked them in one of the mock-ups.
- **Small given names above a large surname** stop one long name from unbalancing the pair.

### Lead on to another relative
**30 Dec 2026.** Pages end with "Next, meet" and a close relative who has died. The choices are made for the whole site at once, so that following them is a walk through the family and not a step back and forth between two people.

### Have one gentle movement between pages
**30 Dec 2026.** A tapped photo grows into the portrait. It is off for readers who ask for less motion.

- **How it got there:** the owner found an early version jarring. Claude put that down to the old page vanishing at once. The owner compared a fade with a travelling photo against a calmer one without travel, and chose the first.

## Timeline

### Use big years, round dots and bars for periods
**25 Dec 2026.** Big years are the easiest to scan, and still read as one life.

- **Turned down:** dates beside tabs, a to-scale chart of the life (it suggests more precision than "about 1870" has), decade tabs, and notches on the line.
- **Each year shows once,** beside the first event in it. Full dates were later added to every event, because in a busy year the owner had to scroll back up to find the year.

### Show overlapping periods as side-by-side bars
**25 Dec 2026.** A job or home runs past the events that happened during it.

- **Why:** it is the only option that showed several overlaps at once.
- **Turned down:** a shaded block, separate start and end entries, and wording such as "While living at Mill Street".
- **Indenting was turned down too:** a long job would indent most of a life, and periods often overlap without one fitting inside the other.
- **Estimated periods have bars as well,** since 26 December. The text beside them already says that they are estimated.
- **All bars are the same width.** A wider one looked more important, but meant nothing.

### Put ages under the years, without "about"
**26 Dec 2026.** The owner wanted ages in capitals, exactly as wide as the year above.

- **Why no "about":** the longer label would shrink to 8 or 9 pixels on phones.
- **Accepted cost:** an age can be a year out when only years are known.

### Name events by what happened
**30 Dec 2026, extended 1 Jan 2027.** "Furniture maker", with "Occupation" beneath.

- **Replaces** a choice of 26 December to use the Gramps category as the title. That left some people with a long run of entries all called "Military Service", and the owner could not tell them apart.
- **Exception:** records that make little sense alone, such as a census or burial, keep their type as the title.

### Do not rank events by importance
**30 Dec 2026.** For a short time, births, marriages, migrations, deaths and events with photos had larger titles.

- **Why it was dropped:** the owner found the mixed sizes confusing. The rule also could not know what mattered to someone: a wedding was always "big", and being wounded in a war never was.
- **The same reasoning came up again on 1 January 2027,** when titles over 60 characters were smaller than the rest. All titles are now one size.

### Put pins before places, but no icons on events
**26 Dec 2026.** A place has no label of its own, so the pin helps. Category icons would repeat the title, and some categories, such as death, have no good icon.

### Group military service into a chapter
**1 Jan 2027.** Four or more military events in a row sit on a shaded band, under a heading that stays in view.

- **Turned down:** folding them behind a button. This was built, and the owner preferred to see every event.
- **Why the heading is on the right:** on the left it was small, and got in the way of the years.

### Follow the order of events in Gramps
**1 Jan 2027.** The owner asked for their own order, even where the dates go backwards. The site had sorted by date.

- **Exceptions:** birth comes first, and death and later events last, because the line stops at death. Marriages and children's births are fitted in by date, because Gramps keeps them on the family.
- **Place pages stay in date order,** because they mix events from many people.

### Make sources a footnote
**26 Dec 2026, refined 1 Jan 2027.** Each event ends with a quiet line, such as "2 sources", that opens in place. It is smaller and set slightly apart, because the date and place are part of the story and the source is the evidence for it. The Evidence section still lists everything.

### Name everyone at a shared event, up to a point
**26 Dec 2026.** Up to five names show. Six or more show four, then "+ 7 more".

- **Why a link:** the owner preferred it to a "Show all" button.
- **Why five:** "+ 1 more" would take as much room as the fifth name.

### Always give a house number with its street
**1 Jan 2027.** The timeline already did this, but the map, place pages and search showed only "8". The owner spotted it on the map. One rule now names places everywhere.

### Shorten place names on phones only
**1 Jan 2027.** A full place name could fill four lines on a phone. Larger screens have room for it, so shortening it there would only lose detail.

## Photos, sources and maps

### Show many photos in small rows
**27 Dec 2026.** Pages with more than 12 photos show the first 12 in small, uncropped rows.

- **Why:** the owner was concerned about page length, download size and ease of use. One page had 71 photos, which filled about 25 screens.
- **Why uncropped:** cropping can cut off faces.

### Use the crop chosen in Gramps for portraits
**29 Dec 2026.** Gramps records the crop for each person, so one group photo can give several people a portrait. The portrait is the first photo in the person's Gramps gallery that can be shown, so the owner changes it by reordering the gallery.

### Put a map on people's and places' pages
**1 Jan 2027.** The owner's idea.

- **People need pins in at least two places.** A map with one pin says little about a life. Place pages do show a single pin.
- **No pins for countries or counties:** a pin would suggest something that is not known.
- **A town's pin stands in for a house without its own.** The page says so.
- **Crowded pins are grouped,** with a count, and long lists fold. The owner asked for both after seeing a busy map.
- **Pins have no numbers,** because they were confused with the counts on grouped pins.

### Name places as they were at the time
**2 Jan 2027.** Gramps can record when a place had a name, or was in a larger place. An event now uses the ones that fit its date, where the first in the list was always used before. The place's own page uses the most recent.

- **Different from Gramps:** it takes a year such as "1941" to mean only 1 January, and shows no larger place for an event on any other day. Here the year covers every day in it. If nothing fits, the first in the list is still used.

### No "Jump to" list on place pages
**1 Jan 2027.** The owner's reason: there is not much on them to jump to.

## Home page and search

### Build each side's home page around the family, not one person
**29 Dec 2026.** The owner asked for this. It replaces the choice of 26 December to lead with the grandparent. The grandparents also went from the cards for choosing a side.

- **`startingPersonGrampsId` stays in the settings,** because the report uses it and the tree opens on that person.

### Link each family's home page to its grandparent in the tree
**1 Jan 2027.** The owner asked for a way to open the tree there. "Tree" in the header may open on the reader or on someone else.

- **"Open tree", as strong as "Search".** It was first a quiet button that named the grandparent, and the owner wanted it to matter as much as the search. It is as wide as the search row, because a small button alone below it looked lost.
- **It opens with the details closed and no descendants.** The owner asked for this. It lasts only until someone else is chosen, because hiding the children of everyone chosen later would hide the way back.

### Put every family on the "Everyone" home page
**1 Jan 2027.** The page that asks for a side never comes back once it is answered, and the owner expected "Home" to lead to all the families.

- **Turned down:** "Home" always showing every family, which costs relatives who chose a side an extra click on each visit, and a separate link in the header menu.
- **Someone to meet and the photos were then taken off this page,** at the owner's request. Each family's page still has them. Reason not recorded.
- **The heading is "Explore the family".** It was "Everyone", which the owner said would confuse someone arriving for the first time. The menu and side tabs still say "Everyone", where it is one choice among the families.

### Introduce someone different each day
**30 Dec 2026.** Anyone born or married on that date comes first. On other days people take turns.

- **Below the family's name, not above it,** to respect the decision above.
- **The reader's browser chooses,** so the site does not need to be rebuilt each day.

### Offer close matches by counting wrong letters
**26 Dec 2026.** Only when an exact search finds nothing. Short words must match exactly, longer ones may have one or two wrong letters.

- **Why:** it is small, fast and needs no outside library.
- **Known limit:** it will not match "Kathryn" with "Catherine". Lists of name variants can be added if relatives need them.

### Choose a side from a list in the header
**30 Dec 2026.** The owner disliked the "Change" link and asked for a dropdown.

**1 Jan 2027.** The list became a menu that also says who the reader is. See [Choosing "me" also chooses the side](#choosing-me-also-chooses-the-side).

### Name the page's side before the reader's
**30 Dec 2026.** Pages outside the reader's side say "This page is from the Birch Line. You're browsing as the Ashford Line."

- **Why:** the version before it began with the reader's side, and the owner found that confusing while reading about someone from another side. Claude suggested dropping the note, and it was kept.

**1 Jan 2027.** The second sentence became "The site is showing the Ashford Line", because the side is now a filter and not who the reader is.

### Search everyone, in one list
**1 Jan 2027.** Results used to be split, with people outside the chosen side further down under their own heading. The owner asked why they were not with the others. People who search for a name want that person, whichever side they are on, so the chosen side now only comes first.

- **Turned down:** keeping two groups with clearer headings.

### Leave family names out of search results
**1 Jan 2027.** The owner found them unnecessary under each person. The colour behind the name still shows the line, and screen readers still hear it.

## Interactive tree

### Use `family-chart`, and fix its marriage lines ourselves
**1 Jan 2027.** Two libraries were tried with the same five tests.

| | Topola | `family-chart` |
|---|---|---|
| Result | Passed all five | Fell short on remarriage: children seemed to belong to the wrong parent |
| Movement, in the owner's view | More jarring | "Much nicer and less jarring" |
| Latest release at the time | December 2026 | October 2025 |
| Partners | Can end up far apart | Stay side by side |

- **Why:** the owner preferred how it moves. Claude had recommended Topola, and changed its mind once the lines were fixed in the trial.
- **Accepted cost:** `marriage-lines.ts` relies on the library's internal details. The version is fixed at 0.9.0, and the lines must be checked before it changes.
- **Speed:** it was slow with very large trees, so it is given only the relatives in view.

### Leave the family line's name off the cards
**1 Jan 2027.** The owner's choice, and an exception to the brief, which asks for the name as well as the colour. Screen readers still hear it, and stubs still name the line they lead to.

### Put photos on the right of the cards
**1 Jan 2027.** Names then start in the same place on every card, and most people have no photo. The photo has golden ratio proportions, which the owner asked for. Giving the whole card that shape was turned down, because it would leave empty space and show fewer generations.

### Put surnames in capitals on a line of their own
**1 Jan 2027.** The owner's idea. Every card has the same order, and surnames are easy to find. Middle names become initials only where they do not fit.

- **Turned down:** running first names across the whole card, which shrank the photo too much.

### Float the details over the tree
**1 Jan 2027.** The owner chose the place: the middle of the left third of the page. On phones the card is at the foot.

- **Turned down:** the photo as a faint background, because the face and the words got in each other's way. A larger, clear photo was chosen instead.

### Show a "Parents" box above each person, not one button
**1 Jan 2027.** It replaces a button that added the whole older generation. The boxes show exactly whose line goes further back.

### Show a "Children" box below each couple too
**1 Jan 2027.** The owner asked for younger generations to work the same way as the "Parents" boxes. It replaces the "Younger generation" button below the tree, which added a whole row at once.

- **Each couple has a box of its own,** so someone who married twice has two.
- **It always says "Children",** even for one child. The owner's choice.

### Let relatives say "This is me"
**Agreed 26 Dec 2026, built 1 Jan 2027.** The owner's idea. It waited for the tree, where people can find themselves.

- **The choice stays in the reader's browser,** and unlocks nothing private.
- **Only the closest relationship is given.** Cousins who married can make two people related twice, and the second link is not mentioned.
- **No relationship is given through a private person,** and the site does not say why.
- **A living person's adoption is never mentioned.**

### Choosing "me" also chooses the side
**1 Jan 2027.** The owner felt that "This is me" and "your side of the family" overlapped. Saying "This is me" now shows that person's own side, or everyone if they belong to several. The side is otherwise only a filter: changing it never changes who the reader is, and taking back "me" leaves it alone.

- **One menu in the header holds both.** It replaces the reader's name below the tree, built earlier the same day, which would have shown the name twice.
- **The side comes first in the button, with the reader's name below.** The name was above at first, and the owner did not like how it looked.
- **Left out:** a "My family" filter for people who belong to exactly two sides.

## Editing the tree in Gramps

### Never change the real tree directly
**30 Dec 2026.** Claude writes and tests a script on a copy. The owner previews and runs it in Gramps.

- **Why:** the owner can check each change and undo it, and two programs never write to the tree at once.
- **Why SuperTool:** people on the Gramps forum often suggest it for bulk edits. The Gramps command line cannot edit a single record, and the Gramps Web API needs a server.

### Check the evidence before writing a script
**1 Jan 2027.** The owner asked for each claim to be checked against the Genealogical Proof Standard, using the tree, source folders and research notes.

### Keep the `edit-tree` skill outside the repository
**1 Jan 2027.** It moved to the owner's own Claude folder, so that it can be used from any project.

## Still open

- **Site name.** Undecided since 23 December 2026. It is a setting, so nothing depends on it.
- **How people ask for access.** An email link is simplest, but shows the owner's address to the public. A form hides it, but needs a small server function, which the "no server" rule does not allow. Claude leans towards the form. The brief says to stop for the owner's decision.
- **Text size on the tree's cards.** It can be below the 20px rule when the tree opens. `DESIGN.md` says that the owner has not confirmed this.
- **Safari and real phones.** The tree has been tested only in Chrome, at phone sizes. It still needs a check in Safari and on an iPhone before publishing.
- **PDF scans.** They are not shown. Supporting them would be a larger, separate job.
- **Four older bugs,** found while tidying the code on 1 January 2027. The owner chose on 2 January to leave them for now. The first three need records that the real tree does not have.
  - A birth shared with a living twin is hidden, but its date still shows beside the name of the twin who has died.
  - A marriage still shows if only one partner's own link to it is private.
  - A note that says "Soren" is not held back for a living "Søren".
  - The tree offers "This is me" for a living person whose name is withheld, and their own page does not.
