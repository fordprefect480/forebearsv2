# Brief: private family tree website

## Goal

Build a static site generator that turns a Gramps XML export into a website for my family. They mainly read; I am the only author. Only people I invite may see it.

## Stack

- Generator: C# console app on the current .NET LTS release.
- Browser code: a small amount of TypeScript, with no server or database.
- Hosting: Cloudflare Pages behind Cloudflare Access, using emailed one-time codes.
- Favour readable code and descriptive names over terseness.

## Input

- A `.gramps` XML export without bundled media. It may be gzipped or plain XML.
- A local media folder, from which the generator copies only the photos it publishes.
- A settings file:

```json
{
  "branches": [
    {
      "displayName": "Ashford Line",
      "grampsTags": ["TAG 1"],
      "startingPersonGrampsId": "I0001"
    },
    {
      "displayName": "Birch Line",
      "grampsTags": ["TAG 2"],
      "startingPersonGrampsId": "I0002"
    },
    {
      "displayName": "Calder Line",
      "grampsTags": ["TAG 3"],
      "startingPersonGrampsId": "I0003"
    },
    {
      "displayName": "Dunmore Line",
      "grampsTags": ["TAG 4"],
      "startingPersonGrampsId": "I0004"
    }
  ],
  "defaultPersonGrampsId": "I0005",
  "assumeLivingIfBornWithinYears": 110,
  "correctionsEmailAddress": "me@example.com"
}
```

Each branch's starting person is the grandparent, on whom the tree opens. The default person is used for "Everyone". The IDs do not affect who belongs to a branch.

## Branch rules

In Gramps, each person in a line has a tag. Descendants are tagged too, but take only their father's line.

1. A person's own tag gives their main line, used for their colour and label. Never change it.
2. A person's branches are their own tag's branch plus all branches of both parents, applied from the oldest generation down. My father is therefore in both paternal branches, and I am in all four.
3. Pass branches through birth, adopted and unknown parent relationships, but not step or foster ones.
4. An untagged spouse with no branches appears in their partner's branches. Apply this after rule 2, and do not pass these branches to the spouse's other children or relatives.
5. Anyone left without a branch appears only under "Everyone".
6. Families, photos and places take their branches from the people attached to them.

## Privacy rules

- Leave out every record marked private in Gramps, and every reference to it.
- Treat a person as living unless they have a death or burial record, or were born longer ago than the setting allows. With no birth date, estimate from relatives. If still unsure, treat them as living.
- For living people, publish only their name, gender and family links: no dates, places, events, notes or photos. The exception is a family's page, which shows their births, adoptions and marriages with only the year.
- When several people share an event, such as a census, and one of them is living or private, keep it on the pages of those who have died. Never name, count or hint at the living or private person. Leave out the event's notes and scans, and list the event in the report.
- That does not apply to births, baptisms, marriages and similar events, or to events recorded on a family with a living or private partner. Leave those out, apart from the years above.
- If only someone's link to an event is private, treat them the same way: never name or count them there.
- List every source of a published event, even if its title names someone living or private. Say so in a short message on its own page, leave out its scans and any hidden notes and other text, and list it in the report. Treat the titles of citations the same way. Leave out sources and citations that are themselves marked private.
- Apply these rules before writing any output, including search and tree data files. Hiding data in the browser is not enough.
- Leave out group photos that include a living person, and list them in the report.

## Site

- Pages for people, families, places and sources, plus a surname list, search and an interactive tree.
- On the first visit, ask "Which side of the family are you from?" with four branch cards and "Show everyone". Remember the answer in the browser, and offer a switcher in the header.
- The choice filters the home page, tree and surname list, and comes first in search. It is a convenience, not a security barrier.
- A link to someone outside the chosen branch still opens, with a small note.
- Person pages list parents, partners, siblings and children as plain links, so nobody has to use the tree.
- Each page has a "Suggest a correction" email link.
- It must work well on phones and be easy for everyone to use.

## Interactive tree

- Centre the tree on one person, with ancestors above and descendants below. Show two generations each way on phones and three on larger screens, with controls to expand further.
- Tapping a person re-centres the tree and shows a small card with their name, dates, photo and a link to their page. The privacy rules apply to the card.
- Each view has its own web address, so the Back button works and relatives can share a link.
- Open on the chosen branch's starting person, or on the default person for "Everyone".
- Colour each person by main line, and also show the line's name, so colour is not the only cue. Give people without a tag a neutral colour.
- Where the tree leaves the chosen branch, show a labelled stub, such as "Jones Line". Tapping it reveals those relatives without changing the chosen branch.
- Show all of a person's partners, with children under the correct couple.
- If someone appears twice because relatives married, mark both places as the same person.
- Support drag, pinch to zoom, keyboard use and a "Back to start" button.
- Load the tree from a data file made at build time, after the privacy rules have run.

Before building the tree, make a small trial with Topola, and with `family-chart` if Topola falls short. Test remarriage, cousins who marry, re-centring, phone use and stubs. Check each library's licence and maintenance, then recommend one before going further.

## Milestones

Stop after each one so I can check it.

1. **Parse and report.** No pages yet. Report the number of people in each branch, people in none, people treated as living and why, and likely tagging gaps, such as an untagged child of a tagged parent.
2. **Pages.** Generate the person, family, place and source pages, with photos.
3. **Login and publishing.** Deploy with one command. Access must be in force before any real data is uploaded, and must cover the custom domain, the `pages.dev` address and preview deployments. Confirm that a signed-out visitor cannot load a page, photo or data file. Check Cloudflare's current user, file-count and file-size limits.
   - **Access requests.** Someone without access can ask for it from the login page or a public page linked to it, and I am notified with their name, email address and how they are related. Nobody gets in until I approve them. The public part shows no family details, never says whether an email address already has access, and is protected from spam. Before building it, compare a simple email link with a form, which would need a small server function, and stop for my decision.
4. **Branch chooser and search.**
5. **Interactive tree.** Run the library trial first and stop for my decision, then build it.

## Testing

- Develop against `example.gramps` from the Gramps project's GitHub repository, not my family's data.
- Use small hand-written trees to unit test the branch and privacy rules, including cousins who marry, adoption, remarriage, missing dates and private records.
- Test that no private or living person's hidden details appear anywhere in the output folder.
- Test the chooser, search and tree in a real browser at phone and desktop sizes.

## Repository

- Never commit my Gramps export, photos, real settings file or generated site. Add them to `.gitignore` before the first commit, and commit a sample settings file instead.
- I will run the generator on my real data on my own machine.

Start with milestone 1. Ask me about anything unclear first.

## Design

- Use Impeccable for all interface work. Read `PRODUCT.md` first, and `DESIGN.md` once it exists.
- This brief wins if Impeccable's advice conflicts with it, especially on privacy, readability and ease of use.
- Aim for a warm, quiet family archive: large readable text, strong contrast and little motion.
- Shape and agree the person page first, then apply its style to the other pages.
- Make design changes in the generator's templates and styles, never in the generated output.
- Use only sample data for design work, critiques and screenshots.
- Before finishing milestones 2, 4 and 5, run `critique` and `audit`, and fix all P0 and P1 findings.
