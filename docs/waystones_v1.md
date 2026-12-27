# Waystones v1: the field party raises them

Status: ruled by Magos 2026-12-27 and built the same day. The numbers are first guesses, to be tuned in play.

## 1. What was missing

Everything after a waystone stands was already built: stepping to it for free, starting expeditions from it, the traits it reads from its site, and Temper and Deepen on its card. Nothing in the game could raise one. The rule that did belonged to the castle's old sortie, which is gone.

## 2. The rule

A field party standing on a discovered site can be posted to raise a waystone there.

| | |
|---|---|
| Where | Any discovered site with no staging point on it. The castle's own camp does not count as one. |
| Cost | 60 materials, paid when the work starts. No supplies. |
| Time | 7 days (a quarter of a moon). |
| Who | The whole party, or some of it as a detachment. One body is enough, and more do not make it faster. |
| Stopped early | The waystone is lost and all 60 materials come back. This includes being driven off. |
| Risk | The usual posting threat, rolled only if a new moon falls within the 7 days. |

When it stands, any party can step to it at once, it supplies the parties near it, and you can start 1 expedition from it (2 with the Waystone Conduit). It closes when you are next on the strategic map after its last expedition.

## 3. Why these choices

- **The party, not the castle.** The party has to walk to the site first, so a waystone is a place you have earned. The castle already moves its own camp.
- **It is a posting.** `FieldPostings` already splits a party, counts the days, rolls the threats and reports to the desk. A second system would copy all of it.
- **Materials, not gold.** Temper (40) and Deepen (60) already cost materials, so one store pays for everything about a waystone.
- **A full refund.** The time is the cost of changing your mind. A partial refund would need a rule to explain, and stopping is already a loss.

## 4. In the code

`FieldPostings.RaiseStone` is the posting kind. `ExpeditionAnchors.CanRaiseWaystone` says where, and `RaiseWaystone` builds it. The code's older name for the thing is `Waypoint`, which stays because saves use it. No saved field was added. The check is `ProvinceSaveAssert.Waystones.cs`, run by `--verify-saves`.

## 5. Open

- **The numbers:** 60 materials, 7 days and 1 expedition are untested in play.
- **Castle modules cannot be installed.** No screen offers them, so the Waystone Conduit cannot be had yet.
