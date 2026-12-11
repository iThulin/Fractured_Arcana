# Session Log — 2026-07-17: Player-Facing Text Inventory

## Goal
Isolate all AI-generated player-facing text so Magos can replace it with his own writing (avoiding AI-generation stigma in the game dev community).

## What was done
Swept the full local working copy (D:\Development\Fractured Arcana) and produced `fractured_arcana_text_inventory.xlsx` (delivered in the session), with:

- **Player-Facing Text sheet — 5,962 rows.** Columns: System, Category, Current Text, blank Replacement Text (yellow), Status, File, Location, Notes. Sorted System → Category so each voice can be rewritten in one pass.
- **Dev & Debug sheet — 851 rows** of console/debug-only strings (GD.Print, dev tools, [DEBUG] toasts) for reference; players never see these in normal play.

## Method
1. **JSON data** (583 files under Data/): extracted every display field per schema — card names/rules/upgrades (~3,800 rows), archmagi bios/dialogue, negotiations (openings, 5 mood dialogues, terms), encounters, items, buildings, regions, overworld spells, units, world nodes, companions.
2. **Scenes** (21 .tscn): all text/tooltip/placeholder properties.
3. **C# code** (226 .cs): all ~8,000 string literals extracted and traced to sinks. Auto-classified by sink (AppendActionLog, negotiation AddLog/AppendLog, ShowInfo, .Text/Tooltip assignments, etc. = player-visible; GD.Print / s.Log→GD.Print = dev). 933 ambiguous strings were classified by 6 parallel review agents reading code context; spot-disputes re-verified by hand (e.g. AttunementResolver burst log strings ARE player-visible via AppendActionLog; CampusScreen SchoolDescriptions dict appears to be dead code — included, flagged).
4. **Recovered vocabulary**: enum display names (CardSchool/CardRarity/PlaySpeed/NpcStance/TensionZone/NpcResource), courtier first/surname pools in CourtGenerator, office titles, attunement tier labels, status-effect ids rendered raw in the log, summoned-unit names ("The Honored", "The Fallen", "Hallowed Ground"), outpost names.

## Notes / follow-ups
- Local working copy differs from GitHub main: e.g. `Scenes/Class Select/ClassSelectUI.tscn` exists on main but not locally — the inventory reflects the LOCAL copy.
- Enum-name vocabulary rows require renaming enum values or adding a display mapping, not just editing a string.
- Rows flagged "appears unused" / "consumer unconfirmed" may never render.
- Offered next step: once Magos fills the Replacement Text column, a session can apply the replacements back into JSON/tscn/cs mechanically. A longer-term option (declined for now): centralize strings into a localization file.
- Temp file `_claude_text_stage.tgz` was moved to `_to_delete/` in the repo folder — safe to delete.
