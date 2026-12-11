# Session log 2026-09-29: remote casting and The Hand (building slice 12b)

Magos: "ok lets do 12b". Closes the building spec: no doctrine is blocked any more.

## Built (patch `remote_casting_slice12b_2026-09-29.patch`, applied on device, md5 match)

- `RemoteCasting.cs` (new): Reach (None, Dive, Defense), Scrying tier gate, The Hand, casts per fight (1, +1), Essence cost 2 in dives, `IsCastableRemotely` (effect-type allowlist, composites recurse, damaging and denied statuses refused, self-only dash, imbued tile without bonus damage, ItemCanAim targeting), `Spells` (active deck, guarded against HydrateActiveDeck's random fallback).
- `CombatManager.RemoteCast.cs` (new): reach from the board, block reasons, The Lens tray card, PopupMenu picker, arming from the focus ally with BuildItemLegalTiles, click handling, cast through Rules.TryCastWithTargets with ItemCastFree (no AP), Essence spend.
- `CombatManager.Maneuvers.cs`: lens in both tray branches, press routing, AnyCardArmed and DisarmManeuver cover it, click routing.
- `scrying_chambers.json`: The Hand unblocked; T1 names the lens.
- Headers: LoreHalls, SignaturePool (CastableRemotely unused, derived), Administrator's combat note mentions the lens.

## Review (subagent) and fixes

Five allowlisted effects could deal damage (push, aimed push, dash at a unit, raise terrain, imbued tile bonus): removed or constrained. MovementBuffEffect was dead (not an IEffect): removed. Dominated and geas denied. Cast from the focus ally, not whatever is selected. A fallen wizard still counts as present. Stunned allies cannot be the focus. Spell list guarded against a random fallback deck.

Design doc §20 written; the spec's doctrine list is complete.
