# Hess: The Ninth Ending (archmage arc v1)

**Status:** Ruled 2026-10-15 (every ruling as recommended); drafted 2026-10-14. W5, task 9: Hess's resolution arc, the one seat that breaks the kit on purpose. Checked against `main` at `ba8a0bb`, Part I v1.0.2, Wenna's arc and the other five seats.

**Package:** `arc_hess_v1.zip`: three data files and one patch to `resolutions.json`. This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/archmage_arcs_v1.md` (the six seats together and the shared rulings), `docs/canon_sheet_v1.md` (3.6, 4.5, 7), `docs/quest_hooks_compendium_v1.md` 2.3, `docs/archmage_arc_wenna_v1.md` (the seat kit) and `docs/story_wiring_v1.md` (C1 and C5).

## Summary

You cannot court Hess. After first contact a crow keeps pace with the party, and that is the only sign. Underneath, a hidden audit counts the times you pay a cost where nothing pays you back: gold left in a bowl, a night waited out so the flowers are not trampled, a debt settled that was not yours. At the third she is sitting on a stone at the side of the road, and she tells you what she has told nobody: why she walked out of the hall before the wards broke. She felt the ninth ending coming and left so she would not have to decide whether to let it. Then her stance: the land is louder this year, and she has not decided if that is good. Nothing you say changes what she decides. United, you walk her back into the ceremony hall, and she sits down in the chair she left.

**The strongest case against this:** A hidden audit is invisible design: a player who never pays costs for nothing never meets her properly, never learns why, and may decide Hess is broken. The mechanical reading of "choices made where no reward existed" is also crude; it counts clearing a rockfall at a hull cost the same as feeding a stranger. And one judgment worth 48 breaks the kit's shape: no trials, no graded answers, no early answer in later readings.

**The answer:**

1. The crow, the quest's summary ("whatever she is counting, she has not said") and her first contact ("I'll let you find out what I decided") all say that something is being counted. A player who never pays a cost for nothing still meets her at the audience; only the judgment, and the sway it brings, is withheld. That is her canon: she has already decided.
2. The crude reading is what makes it work with no tagging: any road panel, written by anyone, joins the audit the moment it has a choice that costs and grants nothing, and about one road panel in five already does. The noise is in her favor; she would count the rockfall.
3. Breaking the shape is the content (compendium 2.3: "the asymmetry IS the content"). Every other seat answers what you say. Hess answers only what you did.

**Confidence:** high on voice and on the asymmetry; moderate on the audit's pace (three given deeds a reading depends on how many such choices the pools offer, which is a few per region) and on the definition of a given deed.

**Cost:** about 1,231 words: 3 panels (797), 8 lines (137), the revised audience (231) and one quest (66).

**Needs:** C1 and C5 (`docs/story_wiring_v1.md`), plus the task 9 argument `given` on `on_deed`. Until they land nothing here fires except the audience patch, which works today.

## Rulings

**Ruled 2026-10-15:** every ruling below, as recommended. They were accepted with the go-ahead for W4, with no overrules.

**HS-1. One judgment, no trials**

Hess has no trials and no graded answers. After the third given deed she arrives, and every answer to her is worth the same 160 raw, which lands as 48 at her resistance of 0.7. Unite opens at 40, so the judgment opens it with a little room, and slaying her patrols (3 each) can close it again.

*Recommended:* yes. *Confidence:* moderate to high.

**HS-2. What counts as given**

A road deed counts when the chosen choice costs gold, hull, steps or standing and grants nothing: no gold, hull, steps or standing back, and no card, spell, item, companion, codex entry or revealed points. The engine computes it at the three road sites and passes `given=true`. No panel needs tagging, and some costly choices that are merely prudent will count.

*Recommended:* yes. *Confidence:* moderate.

**HS-3. The audit stays hidden**

The quest shows one objective, "Be seen". Nothing on screen counts for you; the crow is the only sign. The audit starts once the crow has appeared, so the order is always first contact, the crow, then her arrival.

*Recommended:* yes. *Confidence:* moderate.

**HS-4. Why she walked out**

Canon from here: she felt the ninth ending coming up through the floor and knew that if she stayed she would have to decide whether to let it. She has never decided anything, so she left, and let it, and did not have to watch. Her stance on Liberation is the canon draft: undecided, and the land counts seven.

*Recommended:* yes. *Confidence:* high.

**HS-5. Her chair**

In the prologue she rises and leaves by the side door before the naming, so in the frozen hall two chairs are empty: the Astrologer's and hers. Part I's first angle said one; v1.0.2 says two. Her hour inside is sitting back down in hers.

*Recommended:* yes. *Confidence:* high.

**HS-6. Her sentence moves into the hall**

"I have watched eight endings happen. I am willing to watch one be refused." leaves the audience's Unite text and is said in her chair, in front of the ending the Long Second is refusing. The outline also gave this line to the Warden arc's Communion; W4 writes that beat a line of its own.

*Recommended:* yes. *Confidence:* moderate to high.

**HS-7. No early answer**

Later readings get the Register's asides and one extra answer at her arrival ("You left so you would not have to decide"), worth the same as the others. There is no data shortcut: knowing what she counts is the compression.

*Recommended:* yes. *Confidence:* moderate.

**HS-8. Still no coerce**

The audience keeps "Bargain: ask her price" with no verb ("The land does not bargain"). The body now says she walked out of the ninth ending, which is true whether or not you have heard why.

*Recommended:* yes. *Confidence:* high.

## How it plays

1. **First contact** (Part I, I-3): on a stone at the side of the road, with a crow and an apple. Sets `first_contact_hess`.
2. **The Crow,** at the next new moon: it keeps pace with the party and asks nothing. Opens the quest "The Ninth Ending".
3. **The audit,** hidden: each road choice that costs something and grants nothing counts once.
4. **Why She Left,** at the third: she is on a stone at the side of the road. Every answer is worth 160 raw (48). If unite opens by another road first, she is waiting at the audience instead.
5. **The audience,** revised: the body no longer says she has never said why; Unite asks to be walked back into the hall.
6. **Her Chair,** the next campus scene after she unites.
7. **Stops:** once her seat is answered, or she is Corrupted, the crow and the audit stop. A Corrupted Hess sends nothing (Part I).

## The script

Each panel as it ships. Choices follow the panel; the italic line after a result lists what it does. `{tokens}` are filled before the panel shows (Appendix B).

### The Crow

`arc_hess_crow`

**When:** the first new moon after first contact, unless her seat is answered or Corrupted. Once per reading, queued. Neither choice moves her.

> Since the road, a crow has kept pace with the party. It does not come closer and it does not leave. It sits on fence posts and chimney pots and the roofs of burned barns, and when the party moves on, it is on the next one.
>
> It is not a pet, and it is not a messenger. The crows that follow the Witness are present for the same reason carrion birds are present at anything: something is about to happen, and they would like to be there when it does.
>
> 'Be it recorded,' the Register says, 'that the party is being... observed.' It considers this. 'Procedurally, so is everyone. This is different.'
>
> {remembrance}

**1. Leave it be.**

You leave it be. It does not seem to have expected anything else.

**2. Leave it something.**

You set a crust on the post. The crow eats it, and goes on watching. It was not that kind of test.

### The audit

No panel. Three beats on `on_deed` share one group, highest step first, so each given deed moves the count by exactly one: `hess_given_1`, `hess_given_2`, then the arrival. They wait for the crow and stop when she arrives.

### Why She Left

`arc_hess_arrival`

**When:** the third given deed after the crow, queued; or at the audience button when unite is already open, shown at once. The opening line and her reason change with the route (below). Every answer is worth 160 raw. The third choice shows only to a player who heard her in an earlier reading.

> Hess is sitting on a stone at the side of the road with three crows on the wall behind her, eating an apple, as if she has been there all morning. She may have been.
>
> {arrival_open}
>
> She finishes the apple, core and all, and looks at you the way the land looks at weather.
>
> 'I walked out of the hall before the wards broke,' she says. 'Everyone asks me why, so I have never said. I knew something was about to end. I usually do. I have watched eight endings happen, and I let every one of them, because that is what I do. I do not intervene.'
>
> 'I could feel the ninth coming up through the floor. And I knew that if I stayed in my chair I would have to decide whether to let it. I have never decided anything. So I got up and walked out, and let it, and did not have to watch.'
>
> A crow shifts on the wall.
>
> 'The land is louder this year,' she says. 'Every wound where a piece came down is singing. Things are waking that slept through the Seal. He says that is the world breathing again. I have not decided if that is good. They count six, in the almonries. The land counts seven.'
>
> {remembrance}

**1. 'Why tell me?'**

{arrival_reason} She gets up. 'I decided about you before you came over the hill. Now you know what I decided.' The crows go north. She follows them.

*sway +160 (Hess); sets `chronicle_hess_ninth_heard` (Eternal).*

**2. Say nothing.**

You say nothing, and she seems to like that better than anything you could have said. After a while she gets up and goes north with the crows, and you understand that the audience, when you seek it, will be a formality. Hess does not keep formalities. She will make an exception.

*sway +160 (Hess); sets `chronicle_hess_ninth_heard` (Eternal).*

**3. 'You left so you would not have to decide.'**

Hess goes still, in a way the land around her does not. 'Nobody has said that to me,' she says. 'I have said it to myself, at night, and I did not like hearing it then.' She looks at you for a long time. 'You have been here before.' It is not a question. She gets up, and the crows go north, and this time she nods to you before she follows them.

*sway +160 (Hess); shown only with `chronicle_hess_ninth_heard`; sets `chronicle_hess_ninth_heard` (Eternal).*

**Her opening (`{arrival_open}`)**

- *audit:* 'Three,' she says. She does not say three what. You do not need her to.
- *audience:* 'You found me,' she says. 'Most people don't. Sit, if you like.'

**Her reason (`{arrival_reason}`)**

- *audit:* 'Because you paid for things nobody would have paid you back for,' she says. 'Three times. Nobody was watching. I was.'
- *audience:* 'Because the land has decided about you,' she says, 'and I have stopped arguing with it.'

### An Audience with The Witness

`resolution_hess`

**Replaces** `resolution_hess` in `Data/Encounters/resolutions.json` (`patches/resolutions_hess.patch`). What changed: the body says she walked out of the ninth ending instead of that she has never said why; Unite no longer speaks her sentence, which moves to her chair, and asks to be walked back into the hall. Bargain, Overthrow and Withdraw are unchanged.

> You do not find Hess. You arrive where she is, which is different, and she was there first. A crow shifts its weight on her shoulder. She does not ask why you have come.
>
> She has watched eight endings happen and intervened in none of them. The ninth she walked out of, before the wards broke.
>
> She has already decided whether to trust you. She decided before you entered the region. You are not negotiating. You are confirming her suspicions.

**1. Unite: stand and be seen**

A long silence, the kind rivers make. Then she nods, once, the way she nodded to no one on the dais. The Living Compact does not sign, does not seal, does not swear. It simply, from this day, is with you. She asks for one thing, and she asks it of the ground rather than of you: to be walked back into the hall she left.

*resolves: unite.*

**2. Bargain: ask her price**

The land does not bargain. The crow does not even look at you.

**3. Overthrow: take this ground by force**

She does not move. The place you are standing in does. You will fight the valley before you ever reach the woman. And she will not strike first.

*resolves: overthrow.*

**4. Withdraw: this is not the day**

She watches you go. Being watched by Hess is not a punishment. It is worse: it is patience.

### Her Chair

`arc_hess_inside`

**When:** the first campus scene after she unites. Once per reading; on a repeat the Register adds an aside.

> You walk Hess through the edge. She does not like rooms, and she likes this one less than most, and she comes anyway.
>
> In the ceremony hall she stops in the side door, the one she left by. From there she can see all of it: the families in their rows, the Keepers stopped in the east doors, the spell in its line of white fire, the sphere caught breaking. On the dais, among the others, two chairs stand empty. One is the Astrologer's.
>
> The other is hers. She left it a minute before the wards broke, and it has been empty ever since.
>
> She crosses the hall, climbs the dais, and sits down in it.
>
> 'I have watched eight endings happen,' she says, to the hall, or to the land under it. 'I am willing to watch one be refused.'
>
> {remembrance}

**1. Sit with her.**

You sit on the dais step below her chair, and neither of you says anything, and the hour goes by the way water goes downhill. Under your arm the Register writes one line: 'Be it recorded that the Witness has returned to her seat.' Then, more quietly: 'For an hour.'

**2. Leave her to it.**

You leave her to it. When the hour is up she is at the side door, and on her way out she nods to you, which is more than she did for the hall.

### The Register on a repeat reading

`{remembrance}` when a scene repeats an earlier reading's:

**Asides**

- *crow:* 'On file,' the Register murmurs. 'A crow, last time as well. The Register does not think it is the same crow. The Register is not... certain.'
- *arrival:* 'On file,' the Register murmurs. 'The same stone. The same reason. She has still told nobody else.'
- *inside:* 'On file,' the Register murmurs. 'The same chair, the same hour. She sat down the same way.'

### The quest: The Ninth Ending

`q_resolve_hess`, Timeline, Story; shown from `hess_crow_set`.

*Hess decided something about you before you came over the hill, and said you would find out what. A crow has been keeping pace with the party ever since. Whatever she is counting, she has not said, and the crow is not telling.*

1. Be seen (`hess_arrived`).
2. Answer the Witness's seat (`qe_archmage_answered_hess`).

## Canon added

1. **After first contact a crow keeps pace with the party.** It is not a pet or a messenger; it is there because something is about to happen.
2. **Her audit:** she counts the costs you pay where nothing pays you back. At the third she arrives.
3. **Why she walked out** (HS-4), told to the player and to nobody else.
4. **Her stance:** the land is louder this year; things are waking that slept through the Seal; she has not decided if that is good. They count six; the land counts seven.
5. **Two chairs stand empty** in the frozen hall: the Astrologer's and hers.
6. **Brought inside,** she sits down in her chair for the hour and says her sentence there. The Register records that the Witness has returned to her seat, for an hour.

Canon sheet v1.6 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines are file-local, so these beats read only `arc_hess.json`'s lines.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `hess_crow` | `on_lunation_turn` | (any); requires `first_contact_hess`; not with `qe_archmage_answered_hess`, `qe_archmage_corrupted_hess`, `hess_arrived` | `arc_hess_crow` | Timeline, `hess_crow_set` | also Eternal `chronicle_hess_crow_seen`; remembers by `chronicle_hess_crow_seen` |
| `hess_arrival` | `on_deed` | deed=road, given=true; requires `hess_given_2`; not with `qe_archmage_answered_hess`, `qe_archmage_corrupted_hess` | `arc_hess_arrival` | Timeline, `hess_arrived` | group hess_audit; remembers by `chronicle_hess_ninth_heard`; lore `the_ninth_ending` |
| `hess_given_2` | `on_deed` | deed=road, given=true; requires `hess_given_1`; not with `qe_archmage_answered_hess`, `qe_archmage_corrupted_hess`, `hess_arrived` | (flags only) | Timeline, `hess_given_2` | group hess_audit |
| `hess_given_1` | `on_deed` | deed=road, given=true; requires `hess_crow_set`; not with `qe_archmage_answered_hess`, `qe_archmage_corrupted_hess`, `hess_arrived` | (flags only) | Timeline, `hess_given_1` | group hess_audit |
| `hess_arrival_unite_open` | `on_audience_open` | archmage=hess, unite_open=true; not with `qe_archmage_answered_hess`, `qe_archmage_corrupted_hess` | `arc_hess_arrival` | Timeline, `hess_arrived` | immediate; remembers by `chronicle_hess_ninth_heard`; lore `the_ninth_ending` |
| `hess_inside` | `on_scene_ready` | screen=campus; requires `qe_archmage_united_hess` | `arc_hess_inside` | Timeline, `hess_inside` | also Eternal `chronicle_hess_inside_seen`; remembers by `chronicle_hess_inside_seen`; lore `the_witness_sits` |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{arrival_open}` | line | lines key `arrival_open`, matched on route | the key's fallback line, if it has one |
| `{arrival_reason}` | line | lines key `arrival_reason`, matched on route | the key's fallback line, if it has one |
| `{remembrance}` | line | lines key `remembrance`, matched on beat, remembered | the key's fallback line, if it has one |

## Appendix C: Tuning

Hess's resistance is 0.7; unite needs 40 and corruption at most 1; coerce needs sentiment from -20 to 39, corruption at most 2 and the second dossier hint. A shift lands as raw times (1 minus resistance), in single precision, truncated toward zero (`CampaignState.ShiftSentiment`).

| Raw | Lands as |
|---|---|
| 160 | 48 |

| Path | Total |
|---|---|
| The arrival (any answer) | 48 |

Her judgment is the arc's only sway. Around it the reading moves her very little: each fight won in her region adds 1, a fair deal there adds 1, cleansing corruption there adds 2 or 1, and a patrol of hers slain costs 3 (`ExpeditionManager`). Without the judgment, unite is practically closed, which is her resistance doing its job.

## Appendix D: Wiring this arc needs

Specified in `docs/story_wiring_v1.md`.

- C1 as specified, with `excludes`, groups and file-local lines.
- C5: the sway fields, `on_lunation_turn`, `on_deed`, `on_audience_open` and `screen` on `on_scene_ready`.
- Task 9: `given` on `on_deed`, true only for a road deed whose choice costs and grants nothing (HS-2). The road sites already hold the applied choice, so it is one predicate.

## Appendix E: The package

| Path | What |
|---|---|
| `Data/Encounters/arc_hess.json` | The 3 arc panels. Loaded by id only. |
| `Data/Story/arc_hess.json` | The arc's scheduler table: 6 beats, 8 lines and the `lineTokens` map. |
| `Data/Quests/arc_hess.json` | The Ninth Ending (`q_resolve_hess`). |
| `patches/resolutions_hess.patch` | `git apply` from the repo root: the revised audience. `git apply --check` is clean on `ba8a0bb`. |

**Lore ids granted** (bodies are W7): `the_ninth_ending`, `the_witness_sits`.

**Proposed fields used:** `swayArchmage` (C5: the archmage whose sentiment the choice shifts), `swayAmount` (C5: the raw shift, before the archmage's swayResistance). The build accepts them where they are declared and nowhere else. Until the engine adds them, the game's JSON reader ignores them, so the data loads and simply does without.

**Verified by the build:** every key is a field of its C# class or a declared proposal; no id, title, quest or bark collides with `main`, the prologue, Part I, Wenna's arc or the other seats; every hook, `when` value, substitution, `show` target and token resolves, and every line a beat can reach is keyed on something it supplies; every flag a beat, choice or quest waits on is produced by this package, the packages it reads, the engine, or a later task (listed as future flags); the trial panels pay the seat's three amounts with the precise answer in a different place on each; the worst completed path reaches 45; the audience keeps its id, title, key order and verbs, and no unite or coerce choice carries flags the campus would drop; the copy rules (no dashes, no "tithe", American spelling, and the rest). Injected faults are each rejected (`_build/negtest.py`).

**Simulated:** `_build/simulate_seats.py` runs the reference scheduler over the shipped JSON of Part I, Wenna's arc and all six seats together: the crow, an audit that ignores ungiven deeds and field and table deeds, her arrival on the third, the arrival at the audience when unite is already open, the stops, the audience's buttons, her chair, and a second reading with the extra answer and every aside. It checks the sway arithmetic against the engine's single-precision rounding.

**Not verified:** nothing has run in Godot; C1, C3 and C5 do not exist yet; the raise sites are read from code.

