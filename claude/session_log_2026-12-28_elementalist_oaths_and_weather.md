# 2026-12-28: the last six Elementalist cards

Asked by Magos: "Lets finish the cards." This session took the Elementalist.
Spec: `docs/class_identity_elementalist_v1.md`, section 3 for the cards and
section 7 for the choices made while building.

## Built

- Oath of the Pyre, Rime, Gale and Mountain, Call the Front, Raise the Glacier:
  both halves, four upgrade tiers each.
- `ElementalOaths.cs`: the Oaths and the called weather. An Oath is held by the
  unit, sleeps while another element is held, and shows as a chip. Called
  weather is held by its caster and stands in for the map's own weather.
- `ElementalistOathEffects.cs`: six new effect types, registered and in the schema.
- `TileData.ElementTeam` records which side made an element, so that the Oath of
  the Pyre spreads your fires only.
- Ragnarok and Maelstrom now pass their caster, so a Wildfire from them runs
  toward the caster's enemies.
- A suite, `elementalist`, in `tools/combat_playtest`: one staged fight with 121
  checks, and six ordinary fights.

## Checked

- Compiled with `tools/build-check.sh`: exit code 0.
- The staged fight: 121 checks, none failed. The six ordinary fights: all won.
- The staged fight closed and reopened after every action ends as it does when
  left alone.
- The card, save, map and enemy field verifiers pass, and so does
  `verify_content.py`.
- The card faces were rendered at tiers 0, 1, 3 and 4. The first texts ran off the
  card, so the Oaths and Call the Front were shortened until they fit.

## Not done

- Not played by hand. The strike of a called weather and the spread of an Oath
  were not looked at in the 3D view.
- No balance pass. Numbers are starting values.
- A saved fight records where the water's surface stood. Raising or lowering a
  tile beside water moves that surface slightly when the fight is reopened. It
  only changes what is drawn. It was seen when the staged fight flattened a
  whole shore. Sinkhole and Ridge Line can do the same on this evidence, as can
  the Oath of the Mountain, but none of them was tried beside water.
- About 155 characters of text fit on a card half. Eleven other card halves are
  longer than 180, up to Sovereign Will at 283, so they probably run off the card
  too. They were not rendered.

## Rulings needed

1. Should the Oath of the Pyre spread from every fire each turn, which can
   double them, or from one fire each turn?
2. Should the Oath of the Mountain keep adding armor every turn, or set it to
   the tile's height?
3. Should Break the Weather end the map's own weather for the whole fight?
