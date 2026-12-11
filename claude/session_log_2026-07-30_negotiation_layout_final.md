# Session log — 2026-07-30: Negotiation layout — final scheme (supersedes the hotfix notes in the fairness-pass log)

Iterated live against user screenshots (Windows machine, game viewport ≈1890×1050). Final vertical layout of NegotiationScene (NegotiationManager.BuildUI):

## The scheme
**One flexible region, one scrollbar.** Every section sizes to its content except the top strip (portrait column | conversation log), which is the page's only `SizeFlagsVertical = Expand` child — so the log absorbs all spare height, and it is the ONLY scrolling element on screen (user directive).

- **Conversation log**: ScrollContainer (vertical Auto) inside the log panel. Header row = always-on intent tell (left, tiny, amber) + "Table details" toggle (right). No static "THE CONVERSATION" label.
- **Clause strip** (`_termsScroll`): Vertical Disabled → ScrollContainer min height tracks the tallest card = strip always exactly fits the cards; no vertical scrollbar, no clipped position labels. Horizontal Auto retained solely as a fallback for very wide authored tables. No min height, no expand.
- **Moves list** (`actionsScroll`): BOTH scroll directions Disabled → pure fit-content. Spoken rows are compact: 44px chips (same as NPC rack), token name folded into the effect line ("CHARM · They're wavering: …") instead of an under-chip caption, grid separations 24/6. A row ≈48px; full 8-token pool = 4 rows ≈ 210px. `MakeTokenChip` deleted (chips built inline in BuildSpokenRows).
- **Action row**: Pass/Shake/Walk Away + the live "Signs now for: +Xg · +Y rep · ★★★☆☆ [· tuition if Cordial]" preview label inline beside the buttons.

## Known floor (accepted by user)
No safety valve outside the log: with a full 8-token pool and 2-line clause descriptions the page needs ≈1000-1050px of game-viewport height. Typical pools (5-6 tokens → 3 rows) fit comfortably at 1080p. Below that, the bottom clips — by design, per "the only place a scrollbox should live is in the narrative box". If small-window support is ever needed, the release valve is re-enabling vertical Auto + Expand on the moves list only.

## File state (v6.3, attachments — bridge unreachable from this session)
- NegotiationManager.cs — layout scheme above + all prior passes (receipt, markers, log tiers, threat tags, soft intent, spent chips).
- NegotiationState.cs / NegotiationTuning.cs — unchanged since fairness pass (patience floor, Guile retarget, PredictNpcAction, projections).
Next session on the Windows desktop app: verify on-disk matches, audit Data/Negotiations JSON patience/pools, commit via bridge.
