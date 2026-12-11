# Playtest readiness — 2026-07-23

Pre-playtest audit + fixes (commit `ffc9ecd`), plus what to know going in and
what to watch for. Companion to the session logs of 2026-07-22/23.

## Fixed before the run (commit `ffc9ecd`)

1. **World seed was pinned.** `EnsureCycleWorld` overrode every rolled seed with
   the test constant `-2085197503` — every cycle would have generated the
   identical world, silently invalidating half the playtest (worldgen variety,
   rotation feel, echo placement). Restored `cycle.WorldSeed`; the pin is left
   commented for dev use.
2. **`qe_negotiation_deal` / `qe_negotiation_walkaway` were never raised** —
   the Step 1 spec listed them but no call site existed. Wired both in
   `OnNegotiationReturned` (deal branch raises with the kingdom qualifier).
   Without this, **Seraphine's unlock could never fire**.
3. **SwayResistance tuned per archmage** (was uniform 0.3): hess 0.7,
   namer 0.5, conductor 0.45, wenna 0.4, aurel 0.35, joren 0.25,
   engineer 0.1, astrologer 1.0. First-pass values from compendium
   personalities — expect the playtest to move these.

## Know before you start

- **There is no finale.** `AllArchmagiResolved()` has zero call sites; nothing
  triggers a Convergence battle. A "full run" ends at: fragments collected +
  archmagi resolved + unmake/continue at continuity end. Define the playtest
  goal accordingly (e.g. "resolve 3 archmagi, collect 2 fragments, unmake once,
  verify cycle 2 feels different"). The finale is the next big build.
- **Cycle 2 is half the point.** The remembrance/reprise/rotation systems only
  show up on the second cycle — plan to unmake deliberately, not just play one
  long cycle. Verify: rotation changes the hiring hall, echoes seed (needs
  EchoSeeder sources: honored dead, deals, loop record), arc reprises appear,
  Unfinished Business renders.
- **Ripples/echo pools are still empty** (`ripples.json` and echo encounters
  unauthored) — echo_* flags will seed on cycle 2 but no content consumes them.
  Expected silence, not a bug.
- **Existing save slot 0** predates rotation — its current cycle keeps all 5
  starters (grandfathered); rotation begins on the next fresh cycle. A truly
  clean playtest = new guild.
- **DevMode=true in CardLoader** currently changes nothing (0 wip cards exist).
- **New-companion portraits** don't exist — verify missing art renders as
  fallback, not a crash, first time Odile/Petra/Harl/Tamsin appear.

## What to record while playing (the balance pain points most likely to bite)

- **Gold economy**: recruitment costs (45–140) vs combat gold (~8–60/fight) vs
  building costs — can you afford a second companion by lunation 3?
- **Sentiment pacing**: lunations to reach +40 (Unite) on a favored archmage;
  whether −8/corruption-advance makes Unite mathematically impossible by
  mid-campaign (corruption gate: unite ≤1, coerce ≤2).
- **Dossier pace**: attributed combat wins per hint; is coerce's 2-hint gate
  reachable inside the sentiment window (−20…39) before sentiment drifts?
- **Resolution boss difficulty** (known-easy; ResolutionDifficultyMult 1.8 ×
  boss health mult × year escalation — collect data before touching).
- **Step budget / expedition length** vs arc-beat frequency: do companion
  beats crowd out ambient encounters (arc-priority pick) or feel rare?
- **MaxPartySize 2**: does the party-gated stage design (most stage 1s need
  the companion along) feel like a fun constraint or a chore?
- **Lunation clock**: 12 lunations to the Conjunction — is a full campaign
  (met → engaged → hints → resolution, ×N archmagi) physically possible in 12?
  This is the most likely structural bust.

## Suggested first-run script
1. New guild, pick a school. Note the gold/lunation state each return.
2. Recruit 1–2 starters; run expeditions until Kael/Sable unlock (2 wins).
3. Take one companion's arc to completion (Miro is fastest to test: stage 1
   is location-any with a campus Begin button).
4. Push one archmage to audience (met + sentiment moved), try Coerce gating,
   Overthrow one.
5. Trigger a siege (Odile unlock), sign a deal (Seraphine unlock).
6. Unmake. Verify cycle 2: rotation, reprise, echo seeds, Unfinished Business,
   remembrance variant on a replayed arc stage.
7. File everything against the list above.
