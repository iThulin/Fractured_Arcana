# Session log 2026-10-02: add any card to the debug deck

**Problem (Magos):** the combat debug launcher's "Edit Debug Deck" only reshuffled owned copies, which are the starter cards. You could upgrade cards but not add new ones, so new or reworded cards (for example, slice 6's Written in the Stars) couldn't be tested.

**Change:** `DeckEditorUi.cs` only. Applied on the Mac checkout on top of the uncommitted slice 6; **not compiled yet**.
- Patch: `Claude outputs/debug_deck_library_2026-10-02.patch`.
- Applier: `apply_debugdeck.py`. It has already been run; don't run it again.

**How it works:**
- While `PlayerDeckSave.UseDebugDeck` is set, the stash column lists the **whole card library** under the owned stash, as "Library (debug): add any card".
- The existing search box filters it by name, id or school.
- Each row has two buttons:
  - **+ Deck** mints a fresh unupgraded copy into the debug collection and slots it. It is disabled when the deck is at 20.
  - **+ Stash** mints the copy only.
- Hovering a library row previews the card.
- Minting writes only to `DebugCards` and `DebugDeckInstanceIds`. The real collection, the real deck and `EternalLedger.UnlockedCardBlueprintIds` are never touched, because the "known card" path in `PlayerDeckService` is deliberately not used.
- Slotting into the debug deck is free: the stash-row arrow and drag-to-deck skip `CardSlotCost` there.
- The title reads "Manage Debug Deck" in that mode.
- "Reset Debug Deck" in the launcher still wipes the debug collection back to the class starter, minted cards included.
