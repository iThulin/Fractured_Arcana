# Session log, 2026-12-30: the first return and the deck minimum

The last three unbuilt parts of the Eternal Academy document, apart from finished art and sound.
Spec: `docs/eternal_academy_v1.md` section 18.

## Built

- **Setting out with a short deck is refused.** "Take the field" says how many cards to add, its Go
  button is off, and "Open the deck" goes to the editor. `Deploy` checks again before anything is spent.
- **Lent cards.** A collection too small for the minimum is topped up with the school's starter cards
  in every fight. The deck editor names them.
- **The campus page.** Shown once after a guild's first expedition, with the Library, the Training
  Grounds, the Refectory, the build list and "Not now". A hall that stands is offered as its next project.

One saved field was added (`CampusDevelopment.WelcomeSeen`), with a round trip that was run.

## Choices, with reasons

- Lent cards are never saved. A saved loan could be upgraded, sold or disenchanted, and would have to
  be taken back later. The Collegium's lent cards already work this way.
- Your own cards go into the deck before any is lent, so a loan is never a way to keep a good card out.
- Only setting out is refused. A defence, an exam, the Convergence and an expedition under way may be
  impossible to put off, so a short deck could lock the timeline.
- The page is for the first timeline only, and not for a guild that skipped the tutorial.
- The document calls the Refectory free. Its last step has always taken 15 gold, or whatever is there,
  so an empty purse still finishes it. The page says so. The 15 gold was left alone.

## Checked

The build was compiled (exit code 0). `--verify-saves` runs `CampusReadyAssert.cs`, and
`FA_PART=welcome` walks the real screens. Results of the full set are in the pull request.
Nothing was played by hand.

## To verify in the game

1. Start a new guild, finish the first expedition and come home. The campus page should come after
   the story pages, not over one.
2. Choose the Training Grounds. The home city should open with Build on and two hints at the lower right.
3. With Thin Deck in force and 7 cards in the deck, end the doctrine and try to take the field.

## Rulings needed

1. Should a defence or an exam also be refused with a short deck? Built: no.
2. Should the Refectory's last step cost nothing at all? Built: up to 15 gold, as before.
