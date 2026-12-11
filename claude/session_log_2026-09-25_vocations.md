# Session log, 2026-09-25: increment 19, Vocations

Appended to `docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md` in the repo. Mirrored here.

---

# Increment 19: Vocations

Ruled 2026-09-24 (Magos, in conversation): companions get a second identity
axis for the field postings. Not a stat sheet: one vocation per person, six
kinds, a rank 1 to 3 earned by moons worked, effects only at the rank
thresholds, shown as words (Apprentice, Journeyman, Master). Two rules hold
it in shape: a vocation NEVER GATES a posting, only improves it; and it NEVER
REACHES INTO COMBAT. Trait owns the fight, Vocation owns the map.

## Data

`Companion.Vocation` (string) and `VocationMoons` (int). Authored in the 21
companion JSONs (`"vocation"`), backfilled onto older saves from the template
in `CompanionRoster.EnsureRoster` (never overwriting one already held, since
rank lives with it), rolled evenly by `CandidateGenerator` so a hall always
offers what the guild is short of. Rank thresholds: 4 and 10 moons.

Authored spread: Scout 5 (Yara, Wren, Sable, Corvin, Miro), Warden 4
(Brannoc, Torrin, Harl, Odile), Sapper 4 (Elara, Ruslan, Tamsin, Kael),
Courtier 3 (Seraphine, Ondrej, Isolde), Physician 3 (Petra, Maren, Bram),
Quartermaster 2 (Dagny, Fenna). The two Quartermasters are deliberate: the
depot economy is the loop, and the hall's roll is where the third one comes
from.

## Effects, and where each lands

| Vocation | Rank 1 | Rank 2 | Rank 3 | Where |
| --- | --- | --- | --- | --- |
| Quartermaster | +2 depot yield | garrison costs 0 supplies | +4 yield | `SupplyCacheSystem.YieldOf`, `FieldPostings.SuppliesFor(cycle, force, kind)` |
| Scout | +1 survey ring a moon | +6 splinters a moon | survey takes 2 moons | `FieldPostings.ApplyMoon` (Survey), `Begin` (days) |
| Courtier | envoy at a third of the gold | mission a moon faster | contact on arrival | `FieldPostings.OnBegin` (Envoy) |
| Warden | posting threats -10 | garrison costs 1 | recapture defence doubled | `PostingThreats.RollForForce`, `SuppliesFor`, `SupplyCacheSystem.Tick` step 4 |
| Sapper | +4 siege a moon | +8 | siege costs 2 | `FieldPostings.ApplyMoon` (Siege), `SuppliesFor` |
| Physician | the hurt heal a moon faster | skirmish wounds last 1 moon | a skirmish never wounds | `FieldPostings.TickLunation`, `PostingThreats.RollForForce` |

A force's rank in a vocation is the best among its able members; two Sappers
do not stack. The Sapper's pressure sits above the siege cap on purpose: the
cap is what bodies can do, the vocation is what one of them knows.

**Earning.** `Vocations.RecordMoon` runs at the end of a paid, unstalled,
surviving moon of a posting: every able member whose vocation names that
posting kind earns a moon; a Physician earns one at any posting. A rank-up
posts a desk Note. A posting that ended this moon taught nobody.

## Shown

Posting sheet: a gold line under the member list, re-read on every checkbox
and every kind change, so unticking the Scout shows the survey losing its
ring before the player commits. Party picker: "Elara  ·  Apprentice Sapper".
Forces screen: vocation in the member row, and a Vocation line in the detail
("Journeyman Scout, 6 moon(s) worked, Master at 10. +1 ring a moon, +6
splinters.").

## Known limits

- The envoy gold gate in `FieldPostings.Begin` checks the half price before
  the envoy is chosen; a Courtier who could afford a third but not a half is
  refused. Conservative, rare, and the message names the amount.
- Rank 3 Courtier's "contact on arrival" flips `HasContact` at dispatch,
  which is one moon earlier than Attend Court would. That is the whole
  effect; it does not touch Regard.
- Nothing in combat reads `Vocation`, and nothing should.

## Verification

Balance deltas against HEAD unchanged on all five patched tracked files; the
four new-this-week files balance; all 21 companion JSONs parse and carry a
vocation. Em-dash gates clean. Every `Vocations.*` symbol has a caller. A
second `device_commit_files` to `ForcesScreen.cs` silently did not write
(the same flake as `FieldPostings.cs` on 2026-09-24); the three edits were
re-applied by exact patch and the checksum now matches.

**In-engine confirm owed:** (1) Forces: every companion shows a vocation;
old save shows them too (backfill). (2) Post a survey with Yara: the sheet
says "+1 ring a moon"; pass a moon: two rings open. (3) Pass four moons at a
garrison with Brannoc: the desk says "Brannoc is now a Journeyman Warden";
the garrison's supplies drop to 1 next moon. (4) A hall's candidates carry
vocations.
