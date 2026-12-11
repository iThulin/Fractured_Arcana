# Negotiation promises: addendum N1, requirements from the story work

*2026-12-08. Addendum to `docs/negotiation_promises_v1.md`. Requirements only, accepted by Magos the same day. They do not move up the queue; they are recorded so the political work is not finished without them. Reusable capabilities, not Millford exceptions.*

## N1.1 Guard and escort promises

**Acceptance (Magos):** an agreement can be fulfilled, failed, breached or released based on an actual objective outcome and a deadline. Winning a battle alone does not fulfil it.

- Two more `promiseKind` values beside `exclusivity` and `delivery`: `guard` (hold a named place) and `escort` (get named people out). Each names a site and a moon.
- Settlement reads the fight's **objective result** from the combat outcome record, not victory or defeat.

| State | When |
|---|---|
| Fulfilled | The objective was met by the deadline |
| Failed | The guild fought for it and the objective was lost |
| Breached | The guild did not come by the deadline, or left by choice |
| Released | The holder lets it go, or it became impossible (the site is gone, the holder is dead) |

- **Failed is not breached.** Failed costs the material loss and no Regard for deceit. Breached carries the v1 penalty. Each settles exactly once.

## N1.2 Temporary safe conduct

**Acceptance (Magos):** a counterpart can grant an enforceable, time-limited privilege with a defined territorial scope and an expiry.

- This is the "their-side privileges that last" item from v1's known limits.
- Needs: who grants it, which provinces it covers, the moon it ends, and what ends it early. While it runs, the grantor's patrols do not hunt or block the guild inside the scope.
- Shown to the player the way a promise is: on the receipt, in the Ledger, and with a warning before an action that would void it.

## N1.3 A promise held by a commander

- v1 strips promise clauses from any table with no court behind it. The captain's reprieve (`docs/wwc_w20_the_captains_reprieve_v1.md`) is held by a field commander on ground with no court.
- Needs: a promise whose holder is the counterpart at the table, with consequences that fall on that counterpart's own behaviour, not on Regard at a court.

## Open (rule when this is specced)

- Whether a Failed promise leaves any mark at court beyond the loss itself.
- Whether a safe conduct is stored as a favour owed to the guild, reusing the v1 fields, or needs its own record. Check the live `Favor` class first.
