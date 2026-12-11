# Claude instructions - Fractured Arcana

## Writing style (mandatory)

- Never use the em dash (U+2014) in ANY authored text: code comments, C# string
  literals, JSON data, scene-file comments, docs, help/UI copy, commit messages.
  This includes the escaped form (backslash-u-2014) inside JSON and C# strings.
- Do NOT substitute another dash for it. A hyphen, a spaced hyphen ( - ), or an
  en dash is not an acceptable replacement: the sentence gets REWRITTEN instead.
  Pick the connective the sentence actually wants:
  - elaboration or afterthought: end the sentence, start a new one
  - explanation or a list that follows: a colon
  - an aside or appositive: commas, or parentheses when commas would be ambiguous
  - a cross-reference ("X - see Y"): "X (see Y)" or "X. See Y."
  - interrupted or trailing dialogue: a period, a comma, or an ellipsis
- The one exception is a BARE placeholder glyph in UI code, e.g. `Text = "-"` or
  `hasThing ? "yes" : "-"`, where the character is a "no value" marker and not
  prose. A single plain hyphen is correct there.
- The entire codebase (Scripts, Data, Scenes, README) was purged of em dashes on
  2026-08-19, every occurrence rewritten as prose. Do not reintroduce them. Both
  of these must stay empty:
  `grep -rP "\x{2014}" Scripts Data Scenes README.md`
  `grep -r '\\u2014' Scripts Data`
- This rule does NOT apply to box-drawing banner characters, section rules, or
  arrows. Those are different codepoints and remain in use. When a rewrite
  shortens a banner line, re-pad its rule characters to keep the column width.
- Prefer plain, direct phrasing generally. If a sentence only parses because of
  a dash or a pile of clauses, split it.

## Player-facing text (mandatory, see docs/voice_and_terms_v1.md)

- Every player-facing string is one of three kinds. Instruction (buttons, labels,
  tooltips, dialogs, toasts, fight and action results, errors, tutorial steps,
  quest objectives) is plain: say what happened, what it changes, and what to do,
  with numbers, addressed to "you", with no metaphor and nothing acting that
  cannot act. Rules text (cards, items, buildings, spells) follows
  docs/card_text_style_guide_v1.md. Story (the Register's remarks, encounters,
  the chronicle, lore) keeps its voice.
- Story never carries the only copy of a rule, and a choice states its cost or
  effect in plain words after its label.
- One name per thing in instruction text: timeline (not reading or cycle), moon
  (not lunation), unlock and exam (Declaration and Practical survive only as the
  proper names of the ceremony and the fight, with the plain word beside them),
  doctrine (not charter), expedition, assignment.
- A theme word may stay as a proper noun with a plain gloss beside it. It is
  never a bare verb or status the player has to decode.
- A disabled button shows its reason in visible text, not only in a tooltip.

## Engineering rules (mandatory)

- The build is a gate, not an assumed step. After any C# change run
  `tools/build-check.sh` (Mac) or `tools\build-check.cmd` (Windows) and read
  `build.log`. Work is not done until it ends in `=== exit code: 0 ===`. Never
  report a change as working on the strength of reading the code alone.
- Read the live file before editing it. Never patch from memory, from a design
  doc, or from an earlier copy in the conversation. This matters most for
  high-churn and save-adjacent files: the `CombatManager` partials (about 48
  files), `Scripts/Systems/Combat/Core/Unit.cs`, and everything under
  `Scripts/Data/SaveState/`.
- Edits are exact find and replace with one match per site. If a search string
  matches zero times or more than once, stop and re-read the file. Do not
  retype a block by hand to get around a failed match.
- No stubs. Every registered effect, intent, and handler has real working
  logic. Do not add placeholder types, `UnbuiltEffect` style markers, or TODO
  bodies that compile but do nothing.
- Spec before code. A new system gets a spec in `docs/` before implementation,
  and the spec's rulings are authoritative over this file's general guidance.
  If the code or a task cites a `docs/` file that is not in the checkout, stop
  and ask for it. Do not infer the spec from the code.
- Extend the existing system before building a parallel one. A new manager,
  state object, or consequence pipeline needs a stated reason why the existing
  one cannot carry it.
- Save graph changes are capped at two new structs per session. Each new or
  changed save-adjacent type ships with a round-trip assertion (serialize,
  deserialize, compare) that has been run. Saves use `System.Text.Json` with
  the CamelCase policy and `IncludeFields`. See README section 7 for the
  property-name exceptions.
- End a design or build session with a short "rulings needed" list of open
  decisions. When told to choose, choose, and record the reason beside the
  choice.

## Code conventions (mandatory)

- Formatting follows `.editorconfig`: Allman braces, 4-space C#, 2-space JSON,
  LF line endings. Comment and header conventions are README section 10.
- No namespaces. None of the C# files in `Scripts/` declares one. Keep it so.
- Private members are `_camelCase`. Public members are `PascalCase`.
- Use `var` only when the type is apparent from the right-hand side.
- UI built in code follows the six rules in README section 8 (deferred
  `BuildUI`, anchors set in the `.tscn`, no `ScrollContainer` directly under a
  `TabContainer`, `ShrinkBegin` for a `MarginContainer` in a
  `ScrollContainer`, deferred `make_current`, deferred `add_child` on the
  root). They are about deferred tree building on Mac and still bind under
  Forward+.
- Colours in new UI code come from `Scripts/UI/UITheme.cs`,
  `Scripts/Style/SchoolColors.cs`, or `Scripts/Style/ElementColors.cs`. Do not
  add a new inline `new Color(...)` to UI code. Older files still have inline
  colours. Move them when you are already editing that block, not as a
  separate sweep.

## Git and files

- Branching and commit prefixes are README section 9. Do not commit, push, or
  switch branches unless asked. Never commit directly to `main`.
- `Claude outputs/` is the ignored drop folder for apply scripts and drop-in
  copies. Nothing the game needs lives there.
- New files written by Claude are delivered complete. Changes to existing
  files are minimal edits. Do not rewrite or reformat a whole file to change
  part of it.

## Design record

- Read `docs/current_state.md` at the start of a session. It names the live
  workstream, the standing rulings, and the open ones.
- `docs/INDEX.md` lists every spec by area. Specs are named
  `<system>_v<N>.md`, with addenda beside them.
- `claude/` at the repo root holds dated session logs, handoffs, audits and
  playtest notes. Code comments cite both folders by repo-relative path.
- A status line at the top of a spec is a snapshot from when it was written.
  Trust the code and `git log` over it.
- When a session ends with something built, add a dated log to `claude/`
  saying what was built, what was not done, and what still has to be verified
  in the game. Say plainly whether the build was compiled and whether it was
  run.
