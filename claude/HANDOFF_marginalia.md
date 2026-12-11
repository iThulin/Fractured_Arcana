# Session prompt — build the Marginalia

*(Paste everything below into a new session in the Fractured Arcana project.)*

---

I want to build **the Marginalia** today — the last unwired piece of the progression
work from 2026-08-04.

## Read these first, in this order

They're in the project. Don't re-derive what's in them.

1. `docs/progression_card_acquisition_v1.md` — §2a (the organizing law), §8 (the
   acquisition verbs, including the Marginalia paragraph), §1c (naming collisions)
2. `docs/progression_card_acquisition_v1_1.md` — the faculty gate as built
3. `docs/progression_card_acquisition_v1_2.md` — permanence + minting, and §B6 which
   names the Marginalia as the only constant still unwired
4. `claude/session_log_2026-08-04_progression_impl.md` — what shipped and how it was
   verified

## What the Marginalia is

Defeat N of an enemy family and you unlock the blueprint that **is** that enemy's
signature ability — you learn the trick by having it done to you enough times.
Awards `SchoolMasteryService.PointsMarginalia` (currently 1) in that enemy's school.

v1 §8 calls it the highest content-per-hour source in the game, because U1–U6 already
made enemy abilities data (`BehaviorKey`, registered effect keys) — so the effect
already exists and you're reskinning an enemy key as a card half rather than
authoring new mechanics.

## What already exists that this rides on

- `EternalLedger.DeedCounts` — `Dictionary<string,int>` plus `RecordDeed(type, count)`.
  Cross-cycle, already carries `combat_won` / `negotiation_resolved`, and
  `QuestTracker` already reads `deed:<type>`. This is the right host for kill counts.
- `EternalLedger.UnlockedCardBlueprintIds` — **now actually read** by
  `CardDatabase.DraftablePool`, so writing to it has a real effect (it didn't before
  2026-08-04).
- `SchoolMasteryService.Award(save, school, points, reason)` — the award API.
- `ProgressionSweep` — the reconciliation pass that settles permanent rewards on every
  save. If Marginalia unlocks can be derived from counters, they belong here rather
  than in a scattered call site. Read its header for why.
- `UnitRegistry` / `UnitDefinition` (`BehaviorKey`) — the enemy data layer.

## Hard constraints — read before naming anything

- **DO NOT call it the Bestiary.** `Scripts/Cards/Loader/Bestiary.cs` already exists
  and is *Druid wildlife definitions* for `GrowthManager`. Completely unrelated. The
  flag namespace is `marginalia_<family>`.
- **Never write bare "mastery."** There are three: `CardMastery` (per blueprint),
  `SchoolMastery` (per school), `CastMastery` (per owned copy). Every service header
  carries this warning. Say which one you mean, every time.
- **§2a is the organizing law:** in-school and neutral rewards pay in cards;
  off-school rewards pay in SchoolMastery and access, never in cards. Decide
  explicitly how the Marginalia obeys this — see the open questions below.

## Decisions I need to make before you build

Ask me these, don't assume:

1. **What is a "family"?** Per unit type, per faction roster, or a new grouping layer?
   Look at what `UnitRegistry` / the faction rosters actually give you before
   proposing one.
2. **N per family**, and does N scale with the rarity of the card it unlocks?
3. **Does the unlocked card enter the draft pool, or get granted directly?** Breadth
   (draftable) is the cheaper, more consistent answer; a direct grant is stronger but
   collides with how everything else works.
4. **The §2a question:** an enemy family belongs to a school. If I'm not playing that
   school when I complete the entry, do I get the card, or only the SchoolMastery?
5. **Where does the player SEE it?** It needs a read surface or it's invisible
   progress. The Arcane Library and the Records tab are both candidates.

## How to work in this environment — these cost real time if you rediscover them

- **The project's synced GitHub snapshot is STALE.** Always verify against the live
  working tree at `/Users/ianthulin/Development/Fractured_Arcana` (connected via the
  device tools). `GuildSaveData.cs` in particular differs.
- **There is no compiler.** No `dotnet` on the Mac, and the cloud container's package
  registries are 403 (apt/nuget/pypi/npm all dark). The verification that has been
  working instead:
  1. brace/paren/string balance parse on every touched file
  2. grep every cross-file symbol against its declaration *before* using it
  3. **an adversarial subagent review** — this has found real defects every single
     time, including a repeatable splinter exploit and a silent permanent data loss.
     Do not skip it.
- **Reviewer subagents can't see `Data/` if you only stage `Scripts/`.** They will
  confidently report that `grand_hall.json` / `arcane_library.json` don't exist. Both
  do. Stage `Data/` too, or check the JSON yourself before acting on it.
- **Writing files back:** tar the changed files, `SendUserFile`, `device_commit_files`
  into `_to_delete/`, then `tar xzf … --overwrite` on the device. **The `--overwrite`
  flag is required** — the mount refuses to unlink existing files, so a plain
  `tar xzf` silently writes only the *new* files and skips every modified one. Verify
  with md5 on both sides afterwards.
- **git in the mounted folder half-works.** Reads are fine; writes hit
  `.git/index.lock: Operation not permitted`. Don't try to commit from the session.
- **`device_bash` cannot delete.** `rm` fails. Move things to `_to_delete/` instead.
- **Check the file's `using` list before using a `System` type.** `ExpeditionManager.cs`
  imports only `Godot` and `System.Collections.Generic` — bare `Enum.TryParse` there is
  a compile error. Fully qualify rather than adding usings to huge files.

## Working style I want

Lead with the strongest counterargument to whatever I propose, before agreeing with
any of it. Check my premises against the live code before accepting them — the last
three times I asserted something about this codebase, I was wrong about a load-bearing
detail, and finding that out early changed the design. Verify your own claims too, and
say plainly when something is inference rather than something you read.

Record rulings in the docs as they're made, not at the end.
