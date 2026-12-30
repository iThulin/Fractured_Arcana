#!/usr/bin/env python3
"""Write the campus building scenes from the descriptions below.

    python3 tools/generate_campus_buildings.py            every building
    python3 tools/generate_campus_buildings.py embassy    only the ones named

Each building becomes Scenes/Campus/Buildings/<id>.tscn, with one group for each tier
(T1, T2, T3), and the shared paints become Assets/Materials/Campus/<name>.tres. The rules
for a scene are in Scripts/Systems/Campus/BuildingMeshLibrary.cs, and what each building
should look like is in docs/eternal_academy_v1.md section 17.

A finished model may replace any scene. Put the building's id in HAND_MADE then, or the
next run writes over it.
"""
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SCENES = ROOT / "Scenes/Campus/Buildings"
PAINTS = ROOT / "Assets/Materials/Campus"
HAND_MADE = set()

# name: (colour, roughness, metal, glow)
PAINT = {
    "limestone": ((0.80, 0.73, 0.60), 0.9, 0, 0),
    "trim": ((0.90, 0.85, 0.74), 0.9, 0, 0),
    "shade": ((0.47, 0.48, 0.54), 0.95, 0, 0),
    "weathered": ((0.56, 0.51, 0.43), 1, 0, 0),
    "brick": ((0.58, 0.31, 0.23), 0.9, 0, 0),
    "walnut": ((0.30, 0.19, 0.12), 0.85, 0, 0),
    "plank": ((0.55, 0.39, 0.24), 0.9, 0, 0),
    "slate": ((0.24, 0.31, 0.46), 0.8, 0, 0),
    "tile": ((0.62, 0.27, 0.17), 0.85, 0, 0),
    "copper": ((0.27, 0.53, 0.46), 0.7, 0, 0),
    "thatch": ((0.72, 0.58, 0.30), 1, 0, 0),
    "brass": ((0.86, 0.63, 0.24), 0.45, 0.35, 0),
    "iron": ((0.20, 0.21, 0.25), 0.6, 0.2, 0),
    "lamp": ((1.00, 0.74, 0.38), 0.6, 0, 0.6),
    "glass": ((0.50, 0.78, 0.92), 0.25, 0, 0.35),
    "water": ((0.17, 0.42, 0.58), 0.1, 0, 0.1),
    "sand": ((0.76, 0.66, 0.46), 1, 0, 0),
    "leaf": ((0.27, 0.47, 0.20), 1, 0, 0),
    "paper": ((0.95, 0.91, 0.80), 1, 0, 0),
    # The schools' own colours, from Scripts/Style/SchoolColors.cs.
    "elementalist": ((0.941, 0.416, 0.208), 0.7, 0, 0.35),
    "druid": ((0.427, 0.749, 0.271), 0.7, 0, 0.2),
    "necromancer": ((0.169, 0.659, 0.533), 0.7, 0, 0.35),
    "tinker": ((0.878, 0.580, 0.125), 0.6, 0, 0.2),
    "enchanter": ((0.769, 0.357, 0.620), 0.7, 0, 0.35),
    "arcanist": ((0.482, 0.435, 0.910), 0.7, 0, 0.35),
    "chronomancer": ((0.357, 0.667, 0.933), 0.7, 0, 0.35),
    "adept": ((0.659, 0.651, 0.627), 0.8, 0, 0),
    # The darker shade of each, for the seats' roofs.
    "roof_tinker": ((0.68, 0.45, 0.08), 0.85, 0, 0),
    "roof_necromancer": ((0.102, 0.478, 0.408), 0.85, 0, 0),
    "roof_enchanter": ((0.52, 0.20, 0.42), 0.85, 0, 0),
    "roof_arcanist": ((0.290, 0.255, 0.620), 0.85, 0, 0),
    "roof_chronomancer": ((0.141, 0.439, 0.659), 0.6, 0, 0),
    "roof_adept": ((0.416, 0.408, 0.396), 0.85, 0, 0),
}


class Group:
    """A list of shapes. Positions are the middle of a shape's foot: x to the right, z to the front."""

    def __init__(self, parts=None):
        self.parts = list(parts or [])
        self.focal = []      # the tier's last piece: left out while the tier waits to be opened
        self.spins = []      # (pivot, axis, parts)
        self._to = self.parts

    def copy(self):
        g = Group(self.parts + self.focal)
        g.spins = list(self.spins)
        return g

    def crown(self):
        """Everything from here on is the tier's defining object."""
        self._to = self.focal
        return self

    def _add(self, kind, size, at, paint, turn=(0, 0, 0)):
        self._to.append((kind, tuple(round(s, 4) for s in size), tuple(round(a, 4) for a in at), paint, turn))
        return self

    def box(self, x, y, z, w, h, d, paint, turn=(0, 0, 0)):
        return self._add("box", (w, h, d), (x, y + h / 2, z), paint, turn)

    def pole(self, x, y, z, r, h, paint, top=None, sides=8, turn=(0, 0, 0)):
        return self._add("cyl", (r if top is None else top, r, h, sides), (x, y + h / 2, z), paint, turn)

    def ball(self, x, y, z, r, paint, squash=1.0):
        return self._add("ball", (r, r * 2 * squash), (x, y, z), paint)

    def ring(self, x, y, z, r, thick, paint, turn=(0, 0, 0), sides=18):
        return self._add("ring", (r - thick, r, sides), (x, y, z), paint, turn)

    def gable(self, x, y, z, w, h, d, paint, along="x"):
        """A pitched roof w wide and d deep, with its ridge along one axis."""
        if along == "z":
            return self._add("prism", (w, h, d), (x, y + h / 2, z), paint)
        return self._add("prism", (d, h, w), (x, y + h / 2, z), paint, (0, 90, 0))

    def hip(self, x, y, z, w, h, d, paint, flat=0.0):
        """A roof that slopes on all four sides."""
        r = math.sqrt(0.5)
        return self._add("hip", (r * flat, r, h, w, d), (x, y + h / 2, z), paint)

    def turning(self, x, y, z, axis, build):
        """Parts that turn slowly around a point. build(g) adds them around the origin."""
        inner = Group()
        build(inner)
        self.spins.append(((x, y, z), axis, inner.parts))
        return self

    # ── Pieces made of several shapes ────────────────────────────────────

    def floor(self, paint="shade", r=0.76):
        return self.pole(0, 0, 0, r, 0.05, paint, sides=6, turn=(0, 30, 0))

    def windows(self, x, y, z, w, n, paint="lamp", side="z", h=0.13, wide=0.08):
        """n lit windows in a row, on a wall that faces front or back (z) or sideways (x)."""
        for i in range(n):
            off = 0 if n == 1 else -w / 2 + w * i / (n - 1)
            if side == "z":
                self.box(x + off, y, z, wide, h, 0.02, paint)
            else:
                self.box(x, y, z + off, 0.02, h, wide, paint)
        return self

    def house(self, x, z, w, h, d, roof, rise=0.24, wall="limestone", along="x", n=3, y=0.04, door=True):
        """Walls on a foot, a pitched roof, a door at the front and lit windows."""
        self.box(x, y, z, w + 0.06, 0.06, d + 0.06, "shade")
        self.box(x, y, z, w, h, d, wall)
        self.gable(x, y + h, z, w + 0.10, rise, d + 0.10, roof, along)
        front = z + d / 2 + 0.005
        if door:
            self.box(x, y, front, 0.13, 0.22, 0.03, "walnut")
        for side in (-1, 1):
            if n > 1:
                self.windows(x + side * w * 0.30, y + h * 0.48, front, w * 0.18, max(1, n // 2))
            self.windows(x + side * (w / 2 + 0.005), y + h * 0.48, z, d * 0.5, 2, side="x")
        return self

    def tower(self, x, z, r, h, roof, rise=0.34, wall="limestone", sides=8, y=0.04):
        self.pole(x, y, z, r, h, wall, sides=sides)
        self.pole(x, y + h, z, r * 1.18, 0.05, "trim", sides=sides)
        self.pole(x, y + h + 0.05, z, r * 1.22, rise, roof, top=0, sides=sides)
        self.windows(x, y + h * 0.72, z + r * 0.97, 0, 1)
        return self

    def arch(self, x, z, w, h, paint="limestone", thick=0.10, y=0.04, turn=0):
        a = math.radians(turn)
        for s in (-1, 1):
            self.box(x + s * w / 2 * math.cos(a), y, z - s * w / 2 * math.sin(a), thick, h, thick, paint, (0, turn, 0))
        return self.box(x, y + h, z, w + thick * 1.6, thick, thick * 1.2, paint, (0, turn, 0))

    def banner(self, x, y, z, paint, h=0.34, w=0.13):
        self.box(x, y + h, z, w + 0.05, 0.02, 0.03, "brass")
        return self.box(x, y, z, w, h, 0.015, paint)

    def tree(self, x, z, h, paint="leaf", y=0.04):
        self.pole(x, y, z, 0.035, h * 0.5, "walnut", sides=5)
        return self.ball(x, y + h * 0.68, z, h * 0.36, paint)

    def worn(self):
        """A landmark still waiting to be put right: grey walls, props on one side and fallen stone."""
        self.parts = [(k, s, a, "weathered" if p in ("limestone", "trim") else p, t) for k, s, a, p, t in self.parts]
        self._to = self.parts
        for x in (-0.56, -0.20):
            self.box(x, 0.04, 0.30, 0.04, 0.66, 0.04, "plank")
        self.box(-0.38, 0.40, 0.30, 0.46, 0.03, 0.12, "plank").box(-0.38, 0.30, 0.30, 0.44, 0.03, 0.03, "plank", (0, 0, 40))
        for x, z, turn in ((0.40, 0.40, 20), (0.54, 0.26, 55), (0.28, 0.50, 80)):
            self.box(x, 0.04, z, 0.15, 0.09, 0.11, "weathered", (0, turn, 0))
        return self

    def fence(self, x0, z0, x1, z1, paint="plank", n=3, h=0.16):
        length, turn = math.hypot(x1 - x0, z1 - z0), -math.degrees(math.atan2(z1 - z0, x1 - x0))
        for i in range(n + 1):
            t = i / n
            self.box(x0 + (x1 - x0) * t, 0.04, z0 + (z1 - z0) * t, 0.04, h, 0.04, paint)
        return self.box((x0 + x1) / 2, 0.04 + h * 0.62, (z0 + z1) / 2, length, 0.03, 0.02, paint, (0, turn, 0))


# ── The five that stand from the start ───────────────────────────────────────

def grand_hall():
    a = Group().floor().house(0, -0.12, 0.92, 0.46, 0.56, "tile", 0.32, n=4)
    a.box(0, 0.04, 0.22, 0.30, 0.03, 0.16, "trim")
    a.crown().banner(0, 0.38, 0.20, "brass", 0.24, 0.12)
    b = a.copy()
    for s in (-1, 1):
        b.house(s * 0.52, -0.06, 0.26, 0.36, 0.72, "tile", 0.20, along="z", n=1, door=False)
    b.crown()
    for s in (-1, 1):
        b.pole(s * 0.52, 0.56, -0.06, 0.05, 0.22, "brass", top=0.0, sides=6)
    c = b.copy()
    c.box(0, 0.50, -0.12, 0.60, 0.36, 0.40, "limestone").windows(0, 0.62, 0.09, 0.42, 5, h=0.18)
    c.gable(0, 0.86, -0.12, 0.70, 0.26, 0.52, "tile")
    c.crown()
    for i, school in enumerate(("elementalist", "druid", "necromancer", "tinker", "enchanter", "arcanist", "chronomancer")):
        c.banner(-0.36 + i * 0.12, 0.60, 0.24, school, 0.24, 0.08)
    c.pole(0, 1.10, -0.12, 0.05, 0.40, "brass", top=0, sides=6)
    return a, b, c


def gatehouse_yard():
    a = Group().floor("sand")
    for s in (-1, 1):
        a.tower(s * 0.36, 0.0, 0.17, 0.46, "tile", 0.26, sides=6)
        a.box(s * 0.62, 0.04, 0.0, 0.34, 0.24, 0.12, "limestone")
    a.box(0, 0.36, 0, 0.56, 0.14, 0.18, "limestone")
    a.crown().banner(0, 0.20, 0.11, "brass", 0.18, 0.12)
    return a,


def dormitory():
    a = Group().floor()
    a.house(-0.10, -0.26, 0.96, 0.34, 0.34, "tile", 0.22, n=4)
    a.house(0.38, 0.14, 0.32, 0.34, 0.54, "tile", 0.20, along="z", n=2, door=False)
    for x in (-0.42, 0.12):
        a.box(x, 0.40, -0.26, 0.09, 0.30, 0.09, "brick")
    a.crown().tree(-0.32, 0.26, 0.40)
    return a,


def armory():
    a = Group().floor()
    a.box(0, 0.04, -0.12, 0.90, 0.44, 0.62, "shade").box(0, 0.48, -0.12, 0.98, 0.06, 0.70, "limestone")
    for x in (-0.44, -0.22, 0, 0.22, 0.44):
        for z in (-0.44, 0.20):
            a.box(x, 0.54, z, 0.11, 0.10, 0.08, "limestone")
    a.box(0, 0.04, 0.20, 0.24, 0.30, 0.03, "walnut").windows(0, 0.28, 0.20, 0.62, 2)
    a.crown()
    for s in (-1, 1):
        a.box(s * 0.34, 0.05, 0.42, 0.04, 0.34, 0.04, "iron", (0, 0, 14 * s))
    a.pole(0, 0.54, -0.12, 0.16, 0.03, "iron", sides=16).pole(0, 0.57, -0.12, 0.06, 0.05, "brass")
    return a,


def sanctum():
    a = Group().floor()
    a.pole(0, 0.04, -0.06, 0.56, 0.10, "trim", sides=12).pole(0, 0.14, -0.06, 0.40, 0.42, "limestone", sides=12)
    for i in range(8):
        t = math.tau * i / 8
        a.pole(math.cos(t) * 0.50, 0.14, -0.06 + math.sin(t) * 0.50, 0.035, 0.42, "trim", sides=6)
    a.pole(0, 0.56, -0.06, 0.58, 0.06, "trim", sides=12)
    a.crown().ball(0, 0.62, -0.06, 0.40, "slate", 0.8).ball(0, 1.02, -0.06, 0.07, "lamp")
    return a,


# ── The shared halls ─────────────────────────────────────────────────────────

def arcane_library():
    a = Group().floor().house(0, -0.12, 1.02, 0.30, 0.60, "slate", 0.22, n=4)
    a.crown().box(-0.52, 0.04, 0.34, 0.18, 0.20, 0.12, "walnut").box(-0.52, 0.24, 0.34, 0.15, 0.06, 0.10, "paper")
    b = a.copy()
    b.box(0, 0.40, -0.12, 0.72, 0.26, 0.34, "limestone").windows(0, 0.50, 0.055, 0.54, 6, h=0.12, wide=0.06)
    b.crown().gable(0, 0.66, -0.12, 0.82, 0.18, 0.44, "slate")
    c = b.copy()
    c.pole(0, 0.72, -0.12, 0.24, 0.34, "limestone", sides=8)
    c.crown().pole(0, 1.02, -0.12, 0.20, 0.22, "lamp", sides=8).pole(0, 1.24, -0.12, 0.28, 0.30, "slate", top=0, sides=8)
    c.pole(0, 1.50, -0.12, 0.02, 0.16, "brass")
    return a, b, c


def scriptorum():
    a = Group().floor().house(-0.06, -0.16, 0.80, 0.40, 0.48, "slate", 0.30, along="x", n=0)
    a.windows(-0.06, 0.18, 0.09, 0.56, 4, h=0.20, wide=0.11)
    a.crown().box(-0.06, 0.12, 0.13, 0.76, 0.03, 0.08, "walnut")
    b = a.copy()
    for x in (-0.50, -0.25, 0, 0.25, 0.50):
        b.pole(x, 0.04, 0.38, 0.035, 0.26, "trim", sides=6)
    b.box(0, 0.30, 0.38, 1.12, 0.05, 0.10, "trim")
    b.crown().box(0, 0.35, 0.28, 1.14, 0.04, 0.32, "slate", (10, 0, 0))
    c = b.copy()
    c.box(0.44, 0.04, -0.30, 0.34, 0.92, 0.34, "limestone").gable(0.44, 0.96, -0.30, 0.42, 0.34, 0.42, "slate", "z")
    c.crown()
    for i, p in enumerate(("arcanist", "enchanter", "lamp", "chronomancer")):
        c.box(0.36 + (i % 2) * 0.16, 0.56 + (i // 2) * 0.18, -0.12, 0.13, 0.15, 0.03, p)
    return a, b, c


def scribes_tower():
    a = Group().floor().house(-0.22, -0.04, 0.60, 0.32, 0.52, "slate", 0.22, n=2)
    a.box(-0.22, 0.30, 0.32, 0.50, 0.02, 0.18, "arcanist", (18, 0, 0))
    a.crown().pole(0.36, 0.04, 0.22, 0.11, 0.14, "iron", top=0.07).pole(0.36, 0.18, 0.22, 0.05, 0.05, "arcanist")
    b = a.copy()
    b.pole(0.32, 0.04, -0.20, 0.27, 0.74, "limestone", sides=8)
    b.pole(0.32, 0.78, -0.20, 0.30, 0.05, "trim", sides=8)
    b.crown().pole(0.32, 0.83, -0.20, 0.26, 0.24, "glass", sides=8).pole(0.32, 1.07, -0.20, 0.30, 0.05, "brass", sides=8)
    c = b.copy()
    c.crown()
    for i in range(7):   # a roof that winds up
        t = math.radians(i * 32)
        r = 0.30 - i * 0.038
        c.box(0.32, 1.12 + i * 0.09, -0.20, r * 1.7, 0.10, r * 1.7, "slate", (0, i * 32, 0))
    c.pole(0.32, 1.74, -0.20, 0.02, 0.18, "brass").ball(0.32, 1.94, -0.20, 0.05, "lamp")
    return a, b, c


def scrying_chambers():
    """Three hexes: (0,0), (1,0) and (0,1). The pool lies where they meet."""
    cx, cz = 0.5, 0.866
    a = Group()
    for x, z in ((0, 0), (1.5, 0.866), (0, 1.732)):
        a.pole(x, 0, z, 0.86, 0.05, "shade", sides=6, turn=(0, 30, 0))
    a.pole(cx, 0.04, cz, 0.66, 0.10, "trim", sides=24).pole(cx, 0.10, cz, 0.56, 0.05, "water", sides=24)
    a.house(-0.10, -0.12, 0.70, 0.34, 0.44, "slate", 0.24, n=2)
    a.crown().ring(cx, 0.16, cz, 0.62, 0.04, "brass")
    b = a.copy()
    b.arch(cx, cz, 1.30, 0.95, "limestone", 0.10, turn=30)
    b.house(1.62, 0.90, 0.46, 0.42, 0.50, "slate", 0.24, along="z", n=1)
    b.crown().ring(cx, 0.72, cz, 0.30, 0.04, "brass", (90, 30, 0)).pole(cx, 0.70, cz, 0.25, 0.03, "glass", sides=20, turn=(90, 30, 0))
    c = b.copy()
    c.tower(-0.06, 1.80, 0.24, 0.80, "slate")
    for i in range(3):
        t = math.tau * i / 3 + 0.5
        c.pole(cx + math.cos(t) * 0.62, 0.10, cz + math.sin(t) * 0.62, 0.04, 1.20, "limestone", sides=6)

    def crown(g):
        g.ring(0, 0, 0, 0.66, 0.05, "brass").ring(0, 0, 0, 0.50, 0.03, "brass", (24, 0, 0))
        for i in range(6):
            t = math.tau * i / 6
            g.ball(math.cos(t) * 0.63, 0.05, math.sin(t) * 0.63, 0.06, "glass")
    c.turning(cx, 1.34, cz, "y", crown)
    return a, b, c


def dissolution_chamber():
    a = Group().floor().box(0, 0.04, -0.12, 0.84, 0.40, 0.56, "shade")
    a.box(0, 0.44, -0.12, 0.92, 0.06, 0.64, "limestone").box(0, 0.04, 0.17, 0.18, 0.26, 0.03, "walnut")
    a.windows(0, 0.20, 0.17, 0.56, 2, "necromancer")
    a.crown().pole(0.22, 0.50, -0.20, 0.10, 0.16, "iron", top=0.06)
    b = a.copy()
    b.crown()
    for x, h in ((-0.32, 0.62), (-0.14, 0.78), (0.04, 0.62)):
        b.pole(x, 0.50, -0.28, 0.065, h, "brick", sides=6).pole(x, 0.50 + h, -0.28, 0.085, 0.05, "iron", sides=6)
    c = b.copy()
    c.crown().ball(0.28, 0.72, 0.0, 0.24, "brass").pole(0.28, 0.50, 0.0, 0.15, 0.10, "iron")
    c.pole(0.12, 0.98, 0.0, 0.05, 0.46, "brass", sides=8, turn=(0, 0, 58)).pole(0.28, 0.90, 0.0, 0.07, 0.12, "brass", top=0.05)
    c.ball(-0.12, 0.62, 0.06, 0.12, "necromancer")
    return a, b, c


def enchanters_workshop():
    a = Group().floor()
    for x in (-0.44, 0.44):
        for z in (-0.44, 0.10):
            a.box(x, 0.04, z, 0.07, 0.42, 0.07, "walnut")
    a.gable(0, 0.46, -0.17, 1.04, 0.22, 0.70, "tile")
    a.box(0, 0.04, -0.17, 0.60, 0.16, 0.24, "plank")
    a.crown().box(-0.12, 0.20, -0.10, 0.18, 0.07, 0.09, "iron").box(0.16, 0.20, -0.17, 0.10, 0.10, 0.10, "enchanter")
    b = a.copy()
    b.box(0, 0.04, -0.34, 0.92, 0.80, 0.26, "limestone").gable(0, 0.84, -0.34, 1.02, 0.16, 0.38, "tile")
    b.crown().windows(0, 0.62, -0.205, 0.66, 4, "enchanter", h=0.19, wide=0.12)
    c = b.copy()
    for x in (-0.62, 0.62):
        c.box(x, 0.04, 0.30, 0.07, 0.94, 0.07, "walnut").box(x, 0.04, -0.52, 0.07, 0.94, 0.07, "walnut")
        c.box(x, 0.96, -0.11, 0.08, 0.06, 0.92, "brass")
    c.box(0, 1.00, 0.10, 1.32, 0.07, 0.09, "brass")

    def hook(g):
        g.box(0, -0.18, 0, 0.02, 0.24, 0.02, "iron").box(0, -0.32, 0, 0.20, 0.16, 0.20, "enchanter")
    c.turning(0.10, 0.94, 0.10, "y", hook)
    return a, b, c


def training_grounds():
    a = Group().floor("sand")
    ring = [(0.70, 0.34), (0.0, 0.70), (-0.70, 0.34), (-0.70, -0.40), (0.0, -0.74), (0.70, -0.40)]
    for i in (0, 1, 2, 3, 5):
        a.fence(*ring[i], *ring[(i + 1) % 6])
    a.house(0.20, -0.50, 0.44, 0.22, 0.24, "tile", 0.16, n=0)
    a.crown().box(-0.36, 0.04, -0.34, 0.30, 0.18, 0.04, "walnut").box(-0.36, 0.10, -0.31, 0.03, 0.24, 0.02, "iron", (0, 0, 20))
    b = a.copy()
    b.crown()
    for x, z in ((-0.34, 0.12), (0.02, 0.30), (0.36, 0.06)):
        b.pole(x, 0.04, z, 0.045, 0.40, "walnut", sides=6).box(x, 0.28, z, 0.24, 0.05, 0.05, "walnut")
        b.pole(x, 0.44, z, 0.07, 0.09, "thatch", sides=8)
    c = b.copy()
    for i in range(3):
        c.box(-0.10, 0.04, -0.32 - i * 0.13, 0.96, 0.16 * (i + 1), 0.13, "limestone")
    for x in (-0.54, 0.34):
        c.box(x, 0.52, -0.60, 0.05, 0.40, 0.05, "walnut")
    c.crown().box(-0.10, 0.92, -0.50, 1.04, 0.04, 0.40, "tile", (12, 0, 0))
    for x in (-0.54, 0.34):
        c.banner(x, 0.56, -0.28, "tile", 0.26, 0.12)
    return a, b, c


def embassy():
    a = Group().floor().house(0, -0.20, 0.84, 0.42, 0.44, "copper", 0.26, n=4)
    a.crown()
    for x in (-0.14, 0.14):
        a.pole(x, 0.04, 0.12, 0.035, 0.34, "trim")
    a.gable(0, 0.38, 0.10, 0.42, 0.12, 0.18, "copper", "z")
    b = a.copy()
    for s in (-1, 1):
        b.box(s * 0.62, 0.04, 0.10, 0.06, 0.18, 0.72, "limestone")
        b.tree(s * 0.44, 0.34, 0.34)
    b.crown().pole(0, 0.04, 0.44, 0.17, 0.08, "trim", sides=12).pole(0, 0.10, 0.44, 0.13, 0.03, "water", sides=12).pole(0, 0.10, 0.44, 0.03, 0.18, "trim")
    c = b.copy()
    c.box(0, 0.46, -0.20, 0.96, 0.05, 0.54, "trim")
    c.box(0, 0.51, -0.28, 0.84, 0.32, 0.30, "limestone")
    c.crown()
    for i, p in enumerate(("tile", "copper", "slate", "brass", "enchanter")):
        x = -0.40 + i * 0.20
        c.pole(x + 0.10 if i < 4 else x - 0.90, 0.51, 0.03, 0.025, 0.32, "trim", sides=6)
        c.banner(x, 0.52, 0.06, p, 0.26, 0.11)
    c.gable(0, 0.83, -0.16, 1.02, 0.24, 0.60, "copper")
    return a, b, c


def courier_station():
    a = Group().floor("sand").house(-0.18, -0.20, 0.58, 0.32, 0.46, "copper", 0.22, n=2)
    a.box(0.34, 0.04, -0.20, 0.40, 0.03, 0.44, "plank")
    for x in (0.18, 0.52):
        a.box(x, 0.04, 0.0, 0.05, 0.28, 0.05, "walnut")
    a.box(0.35, 0.32, -0.20, 0.46, 0.04, 0.52, "plank", (8, 0, 0))
    a.crown().pole(0.52, 0.04, 0.40, 0.025, 0.36, "walnut").box(0.56, 0.30, 0.40, 0.20, 0.08, 0.02, "plank")
    b = a.copy()
    b.box(-0.18, 0.36, -0.20, 0.50, 0.36, 0.40, "plank").windows(-0.18, 0.48, 0.01, 0.28, 2)
    b.crown().gable(-0.18, 0.72, -0.20, 0.62, 0.22, 0.52, "copper", "z")
    c = b.copy()
    c.pole(0.36, 0.04, -0.34, 0.17, 1.14, "limestone", top=0.13, sides=6)
    c.pole(0.36, 1.18, -0.34, 0.22, 0.05, "trim", sides=6)
    c.crown().pole(0.36, 1.23, -0.34, 0.10, 0.14, "lamp", sides=6).pole(0.36, 1.37, -0.34, 0.18, 0.18, "copper", top=0, sides=6)
    c.box(0.36, 0.96, -0.18, 0.50, 0.05, 0.03, "walnut", (0, 0, 28)).box(0.14, 0.80, -0.18, 0.13, 0.13, 0.02, "tile", (0, 0, 28)).box(0.58, 1.04, -0.18, 0.13, 0.13, 0.02, "tile", (0, 0, 28))
    return a, b, c


def undercroft():
    a = Group().floor()
    a.box(0, 0.04, -0.16, 0.74, 0.16, 0.60, "shade").gable(0, 0.20, -0.16, 0.80, 0.22, 0.66, "copper", "z")
    a.box(0, 0.04, 0.18, 0.34, 0.20, 0.12, "limestone")
    a.crown().box(0, 0.04, 0.25, 0.22, 0.17, 0.02, "iron", (-14, 0, 0))
    b = a.copy()
    for i in range(5):
        b.box(0.46, 0.04, 0.44 - i * 0.12, 0.26, 0.06 + 0.05 * i, 0.12, "limestone")
    b.crown().box(0.46, 0.34, -0.14, 0.34, 0.26, 0.10, "shade").box(0.46, 0.34, -0.08, 0.16, 0.20, 0.02, "iron")
    c = b.copy()
    c.box(-0.44, 0.04, -0.10, 0.20, 0.30, 0.80, "shade").box(-0.44, 0.34, -0.10, 0.26, 0.05, 0.86, "limestone")
    c.crown()
    for z in (-0.40, -0.10, 0.20):
        c.box(-0.44, 0.38, z, 0.16, 0.03, 0.18, "lamp")
        for k in (-0.05, 0, 0.05):
            c.box(-0.44 + k, 0.40, z, 0.015, 0.03, 0.18, "iron")
    c.box(-0.44, 0.12, 0.31, 0.12, 0.12, 0.02, "lamp")
    return a, b, c


def teleport_sigil():
    """Seven hexes around the anchor."""
    a = Group().pole(0, 0, 0, 2.25, 0.06, "shade", sides=24).pole(0, 0.05, 0, 1.30, 0.05, "limestone", sides=24)
    for i in range(12):   # a broken circle: some of its stones are gone
        if i in (2, 7, 8):
            continue
        t = math.tau * i / 12
        a.box(math.cos(t) * 1.75, 0.05, math.sin(t) * 1.75, 0.22, 0.30 + 0.12 * (i % 3), 0.34, "limestone", (0, -math.degrees(t), 0))
    a.crown().ring(0, 0.11, 0, 1.05, 0.06, "arcanist", sides=36)
    b = a.copy()
    for i in range(6):
        t = math.tau * i / 6
        b.arch(math.cos(t) * 1.45, math.sin(t) * 1.45, 0.80, 1.05, "limestone", 0.14, turn=90 - math.degrees(t))
    b.crown().ring(0, 0.12, 0, 0.62, 0.05, "arcanist", sides=30).ring(0, 1.24, 0, 1.50, 0.07, "brass", sides=36)
    c = b.copy()
    for i in range(3):
        t = math.tau * i / 3 + math.pi / 6
        c.box(math.cos(t) * 0.80, 1.20, math.sin(t) * 0.80, 1.36, 0.07, 0.07, "brass", (0, -math.degrees(t), 24))

    def keystone(g):
        g.pole(0, 0, 0, 0.30, 0.34, "arcanist", top=0.0, sides=6).pole(0, -0.42, 0, 0.0, 0.42, "arcanist", top=0.30, sides=6)
        g.ring(0, 0, 0, 0.50, 0.04, "brass", (18, 0, 0))
    c.turning(0, 1.05, 0, "y", keystone)
    return a, b, c


# ── The school seats ─────────────────────────────────────────────────────────

def crucible_of_storms():
    a = Group().floor().pole(0, 0.04, -0.06, 0.44, 0.50, "shade", top=0.36, sides=8)
    for i in range(4):
        t = math.tau * i / 4 + math.pi / 4
        a.box(math.cos(t) * 0.34, 0.50, -0.06 + math.sin(t) * 0.34, 0.10, 0.22, 0.10, "limestone", (0, 45, 0))
    a.windows(0, 0.12, 0.34, 0, 1, "elementalist", h=0.24, wide=0.18)
    a.crown().pole(0, 0.52, -0.06, 0.24, 0.10, "iron", sides=8).pole(0, 0.60, -0.06, 0.15, 0.22, "elementalist", top=0, sides=6)
    b = a.copy()
    b.crown()
    for i in range(6):
        t = math.tau * i / 6
        x, z = math.cos(t) * 0.62, -0.04 + math.sin(t) * 0.58
        b.pole(x, 0.04, z, 0.025, 0.74, "iron", sides=5).box(x, 0.74, z, 0.22, 0.06, 0.015, "brass", (0, 30 * i, 0))
    c = b.copy()
    for i in range(4):
        t = math.tau * i / 4 + math.pi / 4
        c.box(math.cos(t) * 0.32, 0.72, -0.06 + math.sin(t) * 0.32, 0.08, 0.56, 0.08, "limestone", (0, 45, 0))

    def eye(g):
        g.ring(0, 0, 0, 0.42, 0.06, "elementalist").ring(0, 0.08, 0, 0.32, 0.04, "chronomancer", (10, 0, 0)).ball(0, 0, 0, 0.11, "lamp")
    c.turning(0, 1.36, -0.06, "y", eye)
    return a, b, c


def theorem_hall():
    a = Group().floor().house(0, -0.14, 0.70, 0.36, 0.52, "roof_arcanist", 0.24, n=2)
    a.crown()
    for i in range(3):
        a.pole(0.52, 0.06 + i * 0.12, 0.12, 0.05, 0.34, "paper", turn=(90, 0, 0))
    a.box(0.46, 0.04, 0.12, 0.03, 0.40, 0.36, "walnut").box(0.59, 0.04, 0.12, 0.03, 0.40, 0.36, "walnut")
    b = a.copy()
    b.box(0, 0.38, -0.14, 0.80, 0.44, 0.60, "limestone").windows(0, 0.52, 0.17, 0.60, 5, h=0.20)
    b.crown().hip(0, 0.82, -0.14, 0.92, 0.24, 0.72, "roof_arcanist", 0.45)
    c = b.copy()
    for s in (-1, 1):
        c.box(s * 0.44, 0.04, 0.24, 0.08, 1.36, 0.08, "limestone")
    c.box(0, 1.38, 0.24, 1.00, 0.06, 0.08, "brass")

    def folio(g):
        for s in (-1, 1):
            g.box(s * 0.17, 0, 0, 0.34, 0.035, 0.42, "paper", (0, 0, 16 * s)).box(s * 0.17, -0.03, 0, 0.36, 0.03, 0.45, "arcanist", (0, 0, 16 * s))
    c.turning(0, 1.20, 0.0, "y", folio)
    return a, b, c


def hall_of_hours():
    a = Group().floor("sand").box(0, 0.04, -0.08, 0.84, 0.10, 0.84, "trim").box(0, 0.14, -0.08, 0.62, 0.38, 0.62, "limestone")
    for x, z in ((0, 0.235), (0, -0.395), (0.315, -0.08), (-0.315, -0.08)):
        a.box(x, 0.14, z, 0.24 if x == 0 else 0.03, 0.28, 0.03 if x == 0 else 0.24, "shade")
    a.crown().ball(0, 0.52, -0.08, 0.30, "roof_chronomancer", 0.85).pole(0, 0.10, 0.44, 0.07, 0.10, "iron", top=0.10).pole(0, 0.20, 0.44, 0.07, 0.18, "elementalist", top=0, sides=6)
    b = a.copy()
    for x in (-0.36, 0.36):
        for z in (-0.44, 0.28):
            b.pole(x, 0.14, z, 0.05, 0.66, "limestone", sides=6).ball(x, 0.82, z, 0.07, "chronomancer")
    b.crown().ring(0, 0.62, -0.08, 0.56, 0.08, "trim", (0, 45, 0), 4)
    c = b.copy()
    c.crown().pole(0, 0.76, -0.08, 0.05, 0.24, "brass")
    c.box(0, 1.02, -0.08, 0.02, 0.56, 0.30, "brass", (0, 0, 32))

    def sky(g):
        g.ring(0, 0, 0, 0.36, 0.03, "brass", (90, 0, 0)).ring(0, 0, 0, 0.30, 0.03, "brass", (30, 0, 0)).ring(0, 0, 0, 0.24, 0.03, "chronomancer", (0, 0, 60)).ball(0, 0, 0, 0.08, "lamp")
    c.turning(0, 1.30, -0.08, "y", sky)
    return a, b, c


def grand_manufactory():
    a = Group().floor()
    a.box(-0.06, 0.04, -0.14, 0.72, 0.30, 0.46, "brick").gable(-0.06, 0.34, -0.14, 0.80, 0.18, 0.54, "roof_tinker")
    a.box(-0.06, 0.04, 0.10, 0.22, 0.22, 0.03, "walnut").windows(-0.06, 0.16, 0.10, 0.54, 2)
    a.crown().box(0.46, 0.04, 0.22, 0.26, 0.18, 0.20, "plank").box(0.46, 0.23, 0.22, 0.24, 0.02, 0.18, "paper", (16, 0, 0))
    b = a.copy()
    for i in range(3):   # a sawtooth roof
        b.box(-0.34 + i * 0.30, 0.34, -0.16, 0.30, 0.26, 0.60, "brick").box(-0.36 + i * 0.30, 0.60, -0.16, 0.05, 0.18, 0.60, "glass").box(-0.22 + i * 0.30, 0.64, -0.16, 0.32, 0.03, 0.64, "roof_tinker", (0, 0, -30))
    b.crown().pole(0.52, 0.04, -0.36, 0.10, 1.00, "brick", top=0.08).pole(0.52, 1.04, -0.36, 0.11, 0.05, "brass")
    c = b.copy()
    c.box(-0.54, 0.04, 0.34, 0.10, 1.16, 0.10, "brass")
    c.box(-0.54, 1.20, 0.34, 0.16, 0.08, 0.16, "iron")

    def crane(g):
        g.box(0.30, 0, 0, 0.86, 0.06, 0.06, "brass").box(-0.20, -0.04, 0, 0.14, 0.12, 0.12, "iron")
        g.box(0.66, -0.26, 0, 0.015, 0.27, 0.015, "iron").box(0.66, -0.38, 0, 0.14, 0.12, 0.14, "tinker")
    c.turning(-0.54, 1.30, 0.34, "y", crane)
    return a, b, c


def house_of_communion():
    a = Group().floor("shade")
    ring = [(0.66, 0.36), (-0.66, 0.36), (-0.66, -0.56), (0.66, -0.56)]
    a.fence(*ring[1], *ring[2], "iron", 5, 0.26).fence(*ring[2], *ring[3], "iron", 6, 0.26).fence(*ring[3], *ring[0], "iron", 5, 0.26)
    a.house(0, -0.24, 0.56, 0.30, 0.38, "roof_necromancer", 0.26, wall="shade", n=0)
    a.crown()
    for s in (-1, 1):
        a.pole(s * 0.40, 0.04, 0.30, 0.02, 0.36, "iron").ball(s * 0.40, 0.44, 0.30, 0.06, "necromancer")
    b = a.copy()
    for i in range(3):   # steps down to the stage
        b.pole(0, 0.04, 0.26, 0.42 - i * 0.09, 0.03 + 0.03 * (3 - i), "limestone" if i % 2 == 0 else "trim", sides=16)
    b.crown().arch(0, 0.04, 0.60, 0.62, "iron", 0.05).box(0, 0.40, 0.03, 0.50, 0.26, 0.02, "necromancer")
    c = b.copy()
    for s in (-1, 1):
        c.tower(s * 0.38, -0.30, 0.13, 0.72, "roof_necromancer", 0.38, "shade", 6)

    def lanterns(g):
        for i in range(7):
            t = math.tau * i / 7
            g.ball(math.cos(t) * 0.46, 0.07 * (i % 3), math.sin(t) * 0.46, 0.055, "lamp" if i % 2 else "necromancer")
    c.turning(0, 1.10, 0.0, "y", lanterns)
    return a, b, c


def resonance_house():
    a = Group().floor().house(0, -0.12, 0.66, 0.44, 0.56, "roof_enchanter", 0.30, along="z", n=0)
    a.windows(0, 0.34, 0.165, 0.36, 2, "enchanter", h=0.12)
    a.crown().pole(-0.50, 0.04, 0.24, 0.10, 0.18, "walnut").ball(-0.50, 0.26, 0.24, 0.08, "enchanter")
    b = a.copy()
    for s in (-1, 1):
        b.box(s * 0.46, 0.04, -0.16, 0.28, 0.32, 0.44, "limestone").box(s * 0.47, 0.36, -0.16, 0.34, 0.04, 0.50, "roof_enchanter", (0, 0, -14 * s))
    b.crown()
    for s in (-1, 1):
        b.pole(s * 0.34, 0.40, 0.14, 0.018, 0.44, "brass").pole(s * 0.22, 0.40, 0.14, 0.018, 0.44, "brass").box(s * 0.28, 0.38, 0.14, 0.14, 0.03, 0.03, "brass")
    c = b.copy()
    c.box(0, 0.62, -0.16, 0.34, 0.52, 0.34, "limestone").windows(0, 0.84, 0.015, 0.18, 2, h=0.20).hip(0, 1.14, -0.16, 0.44, 0.34, 0.44, "roof_enchanter")

    def mirrors(g):
        for i in range(6):
            t = math.tau * i / 6
            g.box(math.cos(t) * 0.46, 0, math.sin(t) * 0.46, 0.13, 0.24, 0.02, "glass", (0, 90 - math.degrees(t), 0))
    c.turning(0, 1.02, -0.16, "y", mirrors)
    return a, b, c


def sacred_grove():
    a = Group().floor("leaf")
    for i in range(7):
        t = math.tau * i / 7 + 0.3
        a.box(math.cos(t) * 0.60, 0.04, math.sin(t) * 0.56, 0.15, 0.34 + 0.08 * (i % 3), 0.10, "shade", (0, 90 - math.degrees(t), 5))
    a.crown().pole(0, 0.04, 0, 0.16, 0.10, "shade", sides=7).ball(0, 0.18, 0, 0.09, "druid")
    b = a.copy()
    b.crown()
    for i in range(7):   # woad on the stones
        t = math.tau * i / 7 + 0.3
        b.box(math.cos(t) * 0.52, 0.16, math.sin(t) * 0.485, 0.07, 0.16, 0.02, "chronomancer", (0, 90 - math.degrees(t), 45))
    b.arch(0, 0.60, 0.34, 0.52, "shade", 0.12)
    c = b.copy()
    c.pole(0, 0.04, -0.05, 0.15, 0.80, "walnut", top=0.08, sides=7)
    for i in range(4):
        t = math.tau * i / 4 + 0.4
        c.pole(math.cos(t) * 0.16, 0.60, -0.05 + math.sin(t) * 0.16, 0.04, 0.46, "walnut", sides=5, turn=(math.sin(t) * 38, 0, -math.cos(t) * 38))
    c.crown().ball(0, 1.22, -0.05, 0.38, "leaf", 0.7)
    for i in range(5):
        t = math.tau * i / 5
        c.ball(math.cos(t) * 0.40, 1.02 + 0.05 * (i % 2), -0.05 + math.sin(t) * 0.36, 0.26, "druid" if i % 2 else "leaf", 0.75)
    return a, b, c


def collegium():
    a = Group().floor().house(0, -0.30, 0.76, 0.36, 0.34, "roof_adept", 0.22, n=2)
    a.crown().box(0, 0.04, 0.22, 0.34, 0.16, 0.16, "walnut").box(0.04, 0.20, 0.22, 0.14, 0.03, 0.10, "paper")
    b = a.copy()
    b.crown()
    for i in range(3):   # benches in a half ring around the floor
        r = 0.44 + i * 0.13
        for k in range(5):
            t = math.radians(20 + k * 35)
            b.box(math.cos(t) * r * 0.95, 0.04, 0.02 + math.sin(t) * r * 0.85, 0.24 + i * 0.04, 0.07 + i * 0.07, 0.10, "plank", (0, 90 - math.degrees(t), 0))
    c = b.copy()
    c.pole(0, 0.04, 0.16, 0.26, 0.05, "trim", sides=20)
    c.box(0, 0.40, -0.30, 0.50, 0.44, 0.30, "limestone").windows(0, 0.56, -0.145, 0.30, 3, h=0.18)
    c.hip(0, 0.84, -0.30, 0.62, 0.22, 0.42, "roof_adept", 0.3)
    c.crown().ring(0, 0.10, 0.16, 0.22, 0.03, "brass")
    for i, p in enumerate(("elementalist", "druid", "necromancer", "tinker", "enchanter", "arcanist", "chronomancer")):
        t = math.tau * i / 7
        c.ball(math.cos(t) * 0.17, 0.42, 0.16 + math.sin(t) * 0.17, 0.045, p)
    return a, b, c


# ── The landmarks: a ruin, then work under way, then restored ────────────────

def belfry():
    a = Group().floor().box(0, 0.04, -0.06, 0.42, 0.62, 0.42, "weathered").box(-0.12, 0.62, -0.06, 0.16, 0.18, 0.40, "weathered")
    a.box(0.42, 0.04, 0.24, 0.22, 0.12, 0.18, "weathered", (0, 25, 8)).box(0.30, 0.04, 0.42, 0.14, 0.10, 0.12, "weathered", (0, 50, 0))
    b = Group().floor().box(0, 0.04, -0.06, 0.42, 0.90, 0.42, "limestone").box(0, 0.94, -0.06, 0.50, 0.05, 0.50, "trim")
    b.pole(0.40, 0.04, 0.26, 0.13, 0.16, "iron", top=0.06)
    c = Group().floor().box(0, 0.04, -0.06, 0.42, 0.90, 0.42, "limestone").box(0, 0.94, -0.06, 0.50, 0.05, 0.50, "trim")
    for x in (-0.18, 0.18):
        for z in (-0.24, 0.12):
            c.box(x, 0.99, z, 0.06, 0.36, 0.06, "limestone")
    c.windows(0, 0.50, 0.155, 0, 1, h=0.22).box(0, 0.04, 0.155, 0.14, 0.24, 0.02, "walnut")
    c.pole(0, 1.06, -0.06, 0.14, 0.20, "brass", top=0.06).hip(0, 1.35, -0.06, 0.56, 0.36, 0.56, "slate")
    return a, b.worn(), c


def refectory():
    a = Group().floor().box(-0.10, 0.04, -0.34, 0.84, 0.28, 0.08, "weathered").box(-0.50, 0.04, -0.10, 0.08, 0.36, 0.52, "weathered").box(0.30, 0.04, 0.10, 0.30, 0.12, 0.08, "weathered", (0, 20, 0))
    b = Group().floor().box(0, 0.04, -0.12, 0.96, 0.36, 0.52, "limestone").box(0, 0.04, 0.15, 0.16, 0.24, 0.03, "walnut").box(0.30, 0.04, -0.12, 0.18, 0.62, 0.18, "brick")
    c = Group().floor().house(0, -0.12, 0.96, 0.36, 0.52, "thatch", 0.34, n=4)
    c.box(0.30, 0.40, -0.12, 0.18, 0.52, 0.18, "brick").box(0.30, 0.92, -0.12, 0.10, 0.03, 0.10, "lamp")
    c.box(-0.16, 0.14, 0.42, 0.62, 0.03, 0.14, "plank").box(-0.16, 0.04, 0.42, 0.50, 0.10, 0.04, "walnut")
    return a, b.worn(), c


def infirmary():
    a = Group().floor().box(-0.20, 0.04, -0.20, 0.50, 0.26, 0.40, "weathered").box(0.30, 0.04, 0.0, 0.10, 0.34, 0.10, "weathered").box(0.34, 0.04, 0.34, 0.22, 0.09, 0.16, "weathered", (0, 40, 0))
    b = Group().floor().box(-0.10, 0.04, -0.18, 0.72, 0.38, 0.46, "trim").box(-0.10, 0.04, 0.06, 0.16, 0.24, 0.03, "walnut")
    c = Group().floor().house(-0.10, -0.18, 0.72, 0.38, 0.46, "copper", 0.26, wall="trim", n=2)
    c.pole(0.46, 0.04, -0.10, 0.22, 0.26, "glass", sides=8).pole(0.46, 0.30, -0.10, 0.24, 0.16, "glass", top=0.04, sides=8)
    for x in (-0.42, -0.18, 0.06, 0.30):
        c.box(x, 0.04, 0.40, 0.18, 0.05, 0.22, "druid")
    return a, b.worn(), c


def observatory():
    a = Group().floor().pole(0, 0.04, -0.06, 0.42, 0.36, "weathered", sides=12).box(0.10, 0.36, -0.20, 0.30, 0.14, 0.16, "weathered", (0, 20, 14)).pole(0.42, 0.04, 0.34, 0.05, 0.34, "iron", turn=(0, 0, 76))
    b = Group().floor().pole(0, 0.04, -0.06, 0.42, 0.50, "limestone", sides=12).pole(0, 0.54, -0.06, 0.46, 0.05, "trim", sides=12)
    c = b.copy().ball(0, 0.59, -0.06, 0.42, "copper").windows(0, 0.26, 0.35, 0.24, 2)
    c.box(0, 0.80, 0.18, 0.13, 0.26, 0.26, "iron", (-30, 0, 0)).pole(0, 0.80, 0.26, 0.07, 0.56, "brass", top=0.09, turn=(48, 0, 0))
    return a, b.worn(), c


def gatehouse():
    a = Group().floor()
    a.pole(-0.40, 0.04, -0.04, 0.22, 0.40, "weathered", sides=8).pole(0.40, 0.04, -0.04, 0.22, 0.60, "weathered", sides=8).box(0, 0.04, 0.14, 0.30, 0.14, 0.24, "weathered", (0, 20, 6))
    b = Group().floor()
    for s in (-1, 1):
        b.pole(s * 0.40, 0.04, -0.04, 0.22, 0.72, "limestone", sides=8)
    b.box(0, 0.44, -0.04, 0.60, 0.10, 0.20, "limestone")
    c = Group().floor()
    for s in (-1, 1):
        c.tower(s * 0.40, -0.04, 0.22, 0.72, "slate", 0.34)
    c.box(0, 0.44, -0.04, 0.60, 0.22, 0.24, "limestone").box(0, 0.05, -0.04, 0.34, 0.38, 0.04, "chronomancer")
    for x in (-0.16, 0, 0.16):
        c.box(x, 0.66, -0.04, 0.09, 0.08, 0.24, "trim")
    return a, b.worn(), c


def library_wing():
    a = Group().floor().box(-0.16, 0.04, -0.30, 0.70, 0.40, 0.08, "weathered").box(-0.48, 0.04, -0.06, 0.08, 0.28, 0.44, "weathered")
    for x, z in ((0.10, 0.10), (0.30, 0.28), (0.02, 0.36)):
        a.box(x, 0.04, z, 0.15, 0.06, 0.11, "paper", (0, x * 200, 0))
    b = Group().floor().box(0, 0.04, -0.14, 0.78, 0.44, 0.50, "limestone").box(0, 0.04, 0.12, 0.16, 0.24, 0.03, "walnut")
    c = Group().floor().house(0, -0.14, 0.78, 0.44, 0.50, "slate", 0.34, along="z", n=2)
    c.box(0, 0.50, 0.12, 0.16, 0.16, 0.03, "lamp")
    for s in (-1, 1):
        for z in (-0.32, 0.04):
            c.box(s * 0.44, 0.04, z, 0.12, 0.30, 0.08, "trim")
    return a, b.worn(), c


def ceremony_hall():
    """Never a ruin and never restored, so it has one look."""
    a = Group().floor().pole(0, 0.04, 0, 0.60, 0.06, "trim", sides=10)
    for i in range(6):
        t = math.tau * i / 6
        a.pole(math.cos(t) * 0.48, 0.10, math.sin(t) * 0.48, 0.05, 0.48, "limestone", sides=8)
    a.pole(0, 0.58, 0, 0.60, 0.06, "trim", sides=10).pole(0, 0.64, 0, 0.60, 0.34, "tile", top=0.10, sides=10)
    a.pole(0, 0.98, 0, 0.09, 0.10, "lamp").pole(0, 0.10, 0, 0.14, 0.16, "trim", sides=8).ball(0, 0.32, 0, 0.07, "lamp")
    return a,


ALL = [grand_hall, gatehouse_yard, dormitory, armory, sanctum,
       arcane_library, scriptorum, scribes_tower, scrying_chambers, dissolution_chamber, enchanters_workshop,
       training_grounds, embassy, courier_station, undercroft, teleport_sigil,
       crucible_of_storms, theorem_hall, hall_of_hours, grand_manufactory, house_of_communion, resonance_house,
       sacred_grove, collegium,
       belfry, refectory, infirmary, observatory, gatehouse, library_wing, ceremony_hall]


# ── Writing ──────────────────────────────────────────────────────────────────

def num(v):
    v = round(v, 4)
    return "0" if v == 0 else f"{v:g}"


def basis(turn, scale=(1, 1, 1)):
    """Godot's order of turns (Y, then X, then Z) as the nine numbers a scene file wants."""
    x, y, z = (math.radians(t) for t in turn)
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    m = [[cy * cz + sy * sx * sz, -cy * sz + sy * sx * cz, sy * cx],
         [cx * sz, cx * cz, -sx],
         [-sy * cz + cy * sx * sz, sy * sz + cy * sx * cz, cy * cx]]
    return [m[r][c] * scale[c] for r in range(3) for c in range(3)]


def mesh_text(kind, size):
    if kind == "box":
        return "BoxMesh", f"size = Vector3({', '.join(map(num, size))})\n"
    if kind == "prism":
        return "PrismMesh", f"size = Vector3({', '.join(map(num, size))})\n"
    if kind == "cyl":
        top, foot, h, sides = size
        return "CylinderMesh", f"top_radius = {num(top)}\nbottom_radius = {num(foot)}\nheight = {num(h)}\nradial_segments = {sides}\nrings = 1\n"
    if kind == "hip":
        top, foot, h = size[:3]
        return "CylinderMesh", f"top_radius = {num(top)}\nbottom_radius = {num(foot)}\nheight = {num(h)}\nradial_segments = 4\nrings = 1\n"
    if kind == "ball":
        return "SphereMesh", f"radius = {num(size[0])}\nheight = {num(size[1])}\nradial_segments = 12\nrings = 6\n"
    inner, outer, sides = size
    return "TorusMesh", f"inner_radius = {num(inner)}\nouter_radius = {num(outer)}\nrings = {sides}\nring_segments = 5\n"


def scene_text(tiers, uid):
    paints, meshes, nodes = [], {}, []

    def part_node(name, parent, part):
        kind, size, at, paint, turn = part
        if paint not in paints:
            paints.append(paint)
        cls, body = mesh_text(kind, size)
        mesh = meshes.setdefault((cls, body), f"m{len(meshes) + 1}")
        turn, scale = tuple(turn), (1, 1, 1)
        if kind == "hip":   # a four-sided cone, turned square to the walls and then stretched over them
            c = math.sqrt(0.5)
            b = [size[3] * c, 0, size[3] * c, 0, 1, 0, -size[4] * c, 0, size[4] * c]
        else:
            b = basis(turn, scale)
        flat = ", ".join(map(num, b + list(at)))
        nodes.append(f'[node name="{name}" type="MeshInstance3D" parent="{parent}"]\ntransform = Transform3D({flat})\n'
                     f'mesh = SubResource("{mesh}")\nsurface_material_override/0 = ExtResource("{paint}")\n')

    for n, tier in enumerate(tiers, 1):
        hidden = "" if n == 1 else "visible = false\n"
        nodes.append(f'[node name="T{n}" type="Node3D" parent="."]\n{hidden}')
        for i, part in enumerate(tier.parts, 1):
            part_node(f"Part{i}", f"T{n}", part)
        if tier.focal:
            nodes.append(f'[node name="Crown" type="Node3D" parent="T{n}"]\n')
            for i, part in enumerate(tier.focal, 1):
                part_node(f"Part{i}", f"T{n}/Crown", part)
        for k, (pivot, axis, parts) in enumerate(tier.spins, 1):
            name = f"Turn{axis.upper()}{k}"
            nodes.append(f'[node name="{name}" type="Node3D" parent="T{n}"]\ntransform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {", ".join(map(num, pivot))})\n')
            for i, part in enumerate(parts, 1):
                part_node(f"Part{i}", f"T{n}/{name}", part)
    head = f'[gd_scene format=3{uid}]\n\n'
    ext = "".join(f'[ext_resource type="Material" path="res://Assets/Materials/Campus/{p}.tres" id="{p}"]\n' for p in paints)
    sub = "".join(f'\n[sub_resource type="{cls}" id="{i}"]\n{body}' for (cls, body), i in meshes.items())
    return head + ext + sub + '\n[node name="BuildingMesh" type="Node3D"]\n\n' + "\n".join(nodes)


def paint_text(colour, rough, metal, glow):
    rgb = ", ".join(map(num, colour))
    text = f'[gd_resource type="StandardMaterial3D" format=3]\n\n[resource]\nalbedo_color = Color({rgb}, 1)\nroughness = {num(rough)}\n'
    if metal:
        text += f"metallic = {num(metal)}\n"
    if glow:
        text += f"emission_enabled = true\nemission = Color({rgb}, 1)\nemission_energy_multiplier = {num(glow)}\n"
    return text


def old_uid(path):
    if not path.exists():
        return ""
    head = path.read_text(encoding="utf-8").split("\n", 1)[0]
    return f' uid="{head.split("uid=")[1].split(chr(34))[1]}"' if "uid=" in head else ""


def write(path, text):
    path.write_text(text, encoding="utf-8", newline="\n")


def main(names):
    known = {f.__name__: f for f in ALL}
    unknown = [n for n in names if n not in known]
    if unknown:
        sys.exit(f"No building called {', '.join(unknown)}. Known: {', '.join(known)}")
    PAINTS.mkdir(parents=True, exist_ok=True)
    for name, look in PAINT.items():
        path = PAINTS / f"{name}.tres"
        uid = old_uid(path)
        write(path, paint_text(*look).replace(" format=3]", f" format=3{uid}]", 1))
    for name in names or known:
        if name in HAND_MADE:
            print(f"{name}: hand made, left alone")
            continue
        path = SCENES / f"{name}.tscn"
        tiers = known[name]()
        write(path, scene_text(tiers, old_uid(path)))
        print(f"{name}: tiers {len(tiers)}, {sum(len(t.parts) + len(t.focal) + sum(len(s[2]) for s in t.spins) for t in tiers)} parts")


if __name__ == "__main__":
    main(sys.argv[1:])
