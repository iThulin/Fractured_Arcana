# Session log 2026-10-04: the Once keyword (slice 10b)

Magos asked whether single-cast spells should have a keyword. Answer: yes, rendered from the flag. He approved "Once".

- **Ruling:** halves with `once_per_fight` show a **Once** chip in the card's tag row (before the speed badge), in gold. The tooltip reads: "Once: this half can be cast once per fight. Its effect lasts the rest of the fight, and every copy of this card shares the limit."
- **Used state:** after the half is cast, every copy's chip reads **Used** (dim). `CardUi.RefreshOnceChip` runs inside RefreshAffordability, so the row is not rebuilt. In the library and upgrade screens there is no fight, so the chip always reads Once, including on tier-4 previews for the rung-granted cards (Hollow Mantle, March and Remember, Assembly Line).
- **Register tip:** the first Once cast fires a `card.once` explain tip from the Register.
- **barks.json** is written back in its original 2-space indent; slice 7's applier had switched it to tabs.
- Rules text is unchanged. The chip is the single source, so text and rule cannot drift.

Cumulative patch: `Claude outputs/slice6_10b_cumulative_2026-10-04.patch`. Device md5 matches.
