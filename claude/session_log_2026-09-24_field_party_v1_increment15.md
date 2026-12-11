# Session log, 2026-09-24: Field Party v1 increment 15

Appended to `docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md` in the repo. Mirrored here.

---

# Increment 15: envoy from the field, Seek audience, Concord by foot, a second party, banners

Built 2026-09-24 on the Mac tree, on top of increment 14. Static verification
only; no compiler on this machine.

## Envoy from the field (spec 3.3)

A fifth posting kind, `envoy`. Site: a City-tier settlement that is a
kingdom's seat, or any city whose court already has `HasContact`. The sheet
offers ONLY the two untargeted missions, Attend Court and Gather Intelligence.
Gifts, petitions, courtship and rumour need a courtier chosen, and that picker
is on the council screen where the court is laid out; picking a rumour's
target on the player's behalf would be a decision made for them, so it is not
made. Half the council's gold (ruled), 0 Supplies (the court feeds them), and
the same gates the council screen re-validates at commit: freeze, one mission
per court, envoy cap, contact, band, embassy tier.

`OnBegin` writes the same `EnvoyMission` record the council screen writes, so
`CouncilTick` resolves it with no idea where it was dispatched from. No
`FromField` field was needed: the envoy stays `Posting = Field` in the
detachment throughout, and when the mission is gone from `ActiveMissions` the
posting notices at the next new moon and stops with a desk Note ("back with
them; the herald's report has the outcome"). An imprisoned envoy is moved to
`Posting = Campus` (they are in the gaol, not the detachment) and a Sending
says the gaol is on the map, which it is: the council already sites a Prison
POI at stable coordinates, and a Prison POI is a fight the party can walk to.
Stopping an envoy posting sets `Recalled` on the mission, the council's own
recall semantics.

Order note: `FieldPostings.TickLunation` runs BEFORE `CouncilTick`, so a
resolution is seen one moon after it happens. That is when the envoy walks
back out of the court anyway.

## Seek audience

The road not taken: a negotiation launched straight from the strategic map,
returning to the strategic map. `ExpeditionManager.OnNegotiationReturned` is
about 170 lines of reward application (gold, supplies, fuel, chart radius,
revealed places, deal anchors, safe conduct, lore, tuition and its card, the
court echo, sentiment, quest events) as an instance method of the expedition
scene. A strategic-side twin would have been a second copy that drifts.

Built instead as a FIELD DIVE that opens its table before the first step.
`PlayerSession.AudienceEncounterId` / `AudienceKingdomId` are scene
arguments beside the run kind. `StrategicView.OnSeekAudiencePressed` picks from
the region's negotiation pool (`PickForTerrain` with the kingdom's
`TemplateRegionId`, the same pool a Negotiation POI in that region draws), sets
the statics, and opens the field picker on the party's tile. `ExpeditionManager`
sees the id on a fresh field deploy and defers `OpenAudienceDeferred`, which
loads the encounter and calls the new `LaunchNegotiationAt(encounter, coord,
originKingdomId)`: `TriggerNegotiationEncounter` was split at the point where
the encounter is known, so the POI path and the audience path share one
launcher. Every reward lands through the one path that already pays them, and
the party is then in the field with its rations, exactly as if it had walked
onto a Negotiation POI on its first step.

Gating (`AudienceCourtAt`): city, court exists, seat or contact, no freeze,
once per court per moon (`CycleState.LastAudienceLunation`, a
`Dictionary<string,int>`, additive). The moon is spent when the picker
CONFIRMS, not when the verb is pressed; a cancelled picker clears the statics,
and the strategic map clears them on load, so a stale audience can never ride
into an unrelated dive. The verb hides on a tile with no court, and greys with
the reason on a city that has one but will not sit.

## Concord contact by foot

`FieldPostings.ContactConcordAt`, called from `FieldMarch.BankHere` (arrival
and teleport both pass through it): a party standing on a `PoiKind.Concord`
tile marks it Discovered and flips `Council.ConcordContacted`, once, with a
Messenger on the desk. Nothing else: the Concord's verbs stay on the campus
panel. This is the line that makes E1 to E6 reachable outside debug, and it
is the espionage spec's own rule ("mirrors court first contact").

## MaxFieldParties

`BuildingTierDefinition.FieldPartyBonus`, summed onto
`CycleState.MaxFieldParties` in `ApplyCampusEffects` (reset to 1 first, as
`MaxPartySize` is reset to 2). `grand_hall.json` tier 3 grants one and its
description says so. `ExpeditionAnchors.EnsureFieldParties` raises `field_N`
("Second Party", "Third Party") up to the cap and never removes one;
`EnsureFieldPartySited` calls it and now sites every unsited PARTY with the
castle, never a detachment. The picker, `Deploy` and the roster were made
party-aware in increment 14, so this is the first time two parties exist and
the first time that plumbing is exercised.

Known limit: `MaxFieldParties` is raised only when `ApplyCampusEffects` runs
(campus screens, deck editor, expedition start). It is persisted, so once
raised it stays; a save that builds Grand Hall III and never opens a campus
screen again before the strategic map loads will see the second party on the
next load after any of those.

## Banners (placeholder art)

`WorldAtlas3D.SetPieces` gained an optional parallel list, `partyBanners`. A
non-empty entry draws that piece as `BannerParts`: a thin dark pole and a
pennant in the piece colour hung from its top (the A7 flag material, so it
stays findable at whole-world zoom), plus the stacked label carrying a letter
and the name. Letters, not pictographs: `[G]` garrison, `[S]` survey, `[H]`
hold, `[B]` besiege, `[E]` envoy, `[-]` awaiting collection. The map's fonts
have every letter and not every glyph, and the roster row spells the job out.
A detachment never draws as a second gold body, because a second gold body
reads as a second party, and now there can be one.

The FORCES panel grew from 300 to 440 px; nothing else docks on the left
below it.

## Verification

Balance deltas against HEAD unchanged on all nine patched files; both new
files balance; `grand_hall.json` parses. Em-dash gates clean tree-wide, both
forms. Every new symbol has a definition and at least one caller. Externals
checked against live declarations: `CouncilMissions.All` and its def fields,
`CouncilQueries.EnvoyCap(save)` / `EmbassyTier(save)` / `MissionAt` /
`IsOnMission` / `IsImprisoned`, `CourtState.Band()` / `HasContact` /
`MissionFreezeLunations`, `WorldSettlement.Tier` / `IsSeat` / `KingdomId`,
`KingdomState.TemplateRegionId`, `NegotiationEncounterLoader.PickForTerrain` /
`Load`, `NegotiationEncounterData.Id`, `FlagMaterial`, `AddMarker(Node3D,int,int)`,
`StackedLabel`, the JSON camel-case policy in `BuildingDatabase`.

**In-engine confirm owed, after the build:** (1) walk a party into a seat,
`Post here` offers Attend Court at half price; post one, pass a moon, the
council's herald reports it and the next moon the desk says they are back.
(2) `Seek audience` at the same seat: the table opens before the first step;
walk away, extract, and the verb is greyed "already received you this moon".
Watch for the city services panel opening under the table on the same tile;
if it does, the fix is to skip `OpenCityServices` on the staging tile when an
audience is pending. (3) Walk onto a Concord node: the desk gets the Messenger
and the campus Concord panel works without the debug flag. (4) Build Grand
Hall III, open the campus, return: "Second Party" stands with the castle and
the picker fills it without emptying the first. (5) Post a detachment and
zoom out: a pole and pennant with `[G]`, not a second party body.
