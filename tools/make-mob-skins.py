"""Draws the skins the mobs wear, one sheet per mob, into Resources/.

Each part of a mob is a box, and a box is unfolded onto the sheet as a strip of its right side, front, left side
and back, with its top and bottom above the middle of that strip. Keep the offsets and sizes here in step with
Shapes/EntityModelRegistry.cs, which is what the game reads them back out by.

A body that lies along the ground is drawn standing on its hind end: its "front" is the belly, its "back" is the
animal's back, its "top" is the chest and its "bottom" is the rump.

The output is committed, so a build never depends on this having been run. Running it again gives the same
sheets, since the noise in them is seeded.

    python tools/make-mob-skins.py
"""

import os
import random

from PIL import Image


class Skin:
    def __init__(self, height, seed):
        self.image = Image.new("RGBA", (64, height), (0, 0, 0, 0))
        self.random = random.Random(seed)

    def put(self, x, y, color):
        self.image.putpixel((x, y), color + (255,))

    def box(self, u, v, w, h, d, paint):
        """Calls paint(face, x, y, width, height) for every texel of a box and puts down the colour it returns."""
        faces = {
            "top": (u + d, v, w, d),
            "bottom": (u + d + w, v, w, d),
            "right": (u, v + d, d, h),
            "front": (u + d, v + d, w, h),
            "left": (u + d + w, v + d, d, h),
            "back": (u + d + w + d, v + d, w, h),
        }
        for face, (left, top, width, height) in faces.items():
            for y in range(height):
                for x in range(width):
                    self.put(left + x, top + y, paint(face, x, y, width, height))

    def stamp(self, left, top, rows, key):
        """Draws a picture over what is there. Anything that is not in the key is left alone."""
        for y, row in enumerate(rows):
            for x, mark in enumerate(row):
                if mark in key:
                    self.put(left + x, top + y, key[mark])

    def mottled(self, shades, weights=(2, 5, 5, 2)):
        """A paint that picks between neighbouring shades of one colour, so a flat side still has a texture."""
        return lambda *_: self.random.choices(shades, weights)[0]


def shaded(color, factor):
    return tuple(max(0, min(255, round(channel * factor))) for channel in color)


def ramp(color, spread=0.07):
    return [shaded(color, 1 - 1.6 * spread), shaded(color, 1 - 0.5 * spread),
            shaded(color, 1 + 0.4 * spread), shaded(color, 1 + 1.3 * spread)]


def zombie():
    s = Skin(64, seed=7)
    flesh = s.mottled(ramp((92, 138, 76), 0.10))
    rot = s.mottled(ramp((66, 104, 56), 0.10))
    shirt = s.mottled(ramp((44, 124, 128), 0.08))
    trousers = s.mottled(ramp((66, 60, 122), 0.08))
    boots = s.mottled(ramp((62, 60, 66), 0.08))

    s.box(0, 0, 8, 8, 8, lambda face, x, y, w, h: rot() if face in ("top", "bottom") or y == h - 1 else flesh())
    s.stamp(8, 8, [
        "........",
        "..d.....",
        ".dddddd.",
        ".kkddkk.",
        ".kekkek.",
        "...nn...",
        "..mmmmd.",
        "..mtmm..",
    ], {
        "d": (62, 98, 52), "k": (22, 30, 20), "e": (150, 40, 34), "n": (50, 80, 42),
        "m": (38, 44, 28), "t": (196, 196, 160),
    })

    # The shirt has come untucked and torn, a little differently on each side of the body.
    hems = {face: [s.random.choice([9, 10, 10, 11]) for _ in range(8)] for face in ("front", "back", "left", "right")}

    def body(face, x, y, w, h):
        if face == "top":
            return rot() if 2 <= x <= 5 else shirt()
        if face == "bottom" or y > hems[face][x]:
            return trousers()
        if face == "front" and (y == 0 and 2 <= x <= 5 or y == 1 and 3 <= x <= 4):
            return flesh()
        if face == "front" and (x, y) in {(5, 5), (6, 5), (5, 6), (6, 6), (6, 7)}:
            return rot()
        if face == "back" and (x, y) in {(2, 3), (2, 4), (3, 4)}:
            return rot()
        return shaded(shirt(), 0.86) if y == hems[face][x] else shirt()

    s.box(16, 16, 8, 12, 4, body)

    cuffs = {face: [s.random.choice([3, 4, 4, 5]) for _ in range(4)] for face in ("front", "back", "left", "right")}

    def arm(face, x, y, w, h):
        if face == "top" or face in cuffs and y <= cuffs[face][x]:
            return shirt()
        return rot() if face == "bottom" or y >= h - 2 else flesh()

    s.box(40, 16, 4, 12, 4, arm)

    def leg(face, x, y, w, h):
        if face == "bottom" or face != "top" and y >= 10:
            return boots()
        if face == "front" and (x, y) in {(1, 5), (2, 5), (1, 6)}:
            return flesh()
        return trousers()

    s.box(0, 16, 4, 12, 4, leg)
    return s.image


def pig():
    s = Skin(32, seed=11)
    skin = s.mottled(ramp((238, 158, 154), 0.045))
    deep = s.mottled(ramp((222, 134, 132), 0.045))
    hoof = s.mottled(ramp((122, 78, 74), 0.06))

    s.box(0, 0, 8, 8, 8, lambda face, x, y, w, h: deep() if face == "bottom" else skin())
    s.stamp(8, 8, [
        "p......p",
        "p......p",
        "........",
        "wk....kw",
        "........",
        "........",
        "........",
        "........",
    ], {"p": (206, 112, 114), "w": (250, 250, 250), "k": (28, 20, 24)})
    for left in (0, 16):
        # An ear laid back along each side of the head.
        s.stamp(left + (5 if left == 0 else 0), 8, ["ppp", "ppp", ".p."], {"p": (206, 112, 114)})

    s.box(16, 16, 4, 3, 1, lambda *_: s.random.choice([(236, 140, 140), (230, 132, 134)]))
    s.stamp(17, 17, ["....", "n..n", "...."], {"n": (134, 58, 64)})

    def body(face, x, y, w, h):
        return deep() if face == "front" or face in ("left", "right") and (x > 5 if face == "right" else x < 2) else skin()

    s.box(28, 8, 10, 16, 8, body)
    # A curl of a tail on the rump.
    s.stamp(28 + 8 + 10 + 3, 8 + 1, [".tt.", "t..t", "..tt", ".t.."], {"t": (196, 102, 106)})

    s.box(0, 16, 4, 6, 4, lambda face, x, y, w, h: hoof() if face == "bottom" or face != "top" and y == h - 1 else skin())
    return s.image


def cow():
    s = Skin(64, seed=23)
    hide = s.mottled(ramp((88, 62, 42), 0.10))
    white = s.mottled(ramp((222, 216, 206), 0.04))
    hoof = s.mottled(ramp((48, 42, 40), 0.08))

    s.box(0, 0, 8, 8, 6, lambda *_: hide())
    s.stamp(6, 0, ["...ww...", "...ww...", "...www..", "..www...", "...ww...", "...ww..."],
            {"w": (222, 216, 206)})
    s.stamp(6, 6, [
        "...ww...",
        "...ww...",
        "ek.ww.ke",
        "...ww...",
        "..wwww..",
        "..wwww..",
        "........",
        "........",
    ], {"w": (222, 216, 206), "e": (246, 246, 246), "k": (18, 16, 18)})
    for left in (3, 14):
        s.stamp(left, 7, ["ooo", "oip"] if left == 3 else ["ooo", "pio"],
                {"o": (62, 42, 28), "i": (196, 136, 126), "p": (170, 112, 104)})

    s.box(22, 0, 1, 3, 1, lambda face, x, y, w, h: (214, 208, 190) if y == 0 else (176, 168, 148))

    # Patches are clusters of overlapping blots, measured on the unfolded strip so they carry on round the corners.
    left_edges = {"right": 0, "front": 10, "left": 22, "back": 32}
    blots = [
        (1, 4, 2.6), (4, 6, 3.0), (43, 3, 2.4), (6, 9, 1.8),
        (3, 15, 1.7), (6, 16, 2.2),
        (24, 10, 2.8), (27, 12, 3.2), (30, 14, 2.0), (28, 2, 1.9), (31, 1, 1.8),
        (37, 12, 2.6), (39, 14, 2.2), (35, 6, 1.7),
        (15, 9, 3.0), (17, 11, 2.0),
    ]

    def body(face, x, y, w, h):
        if face == "top" or face == "bottom":
            return white() if (x - 3) ** 2 + ((y - 7) * 1.3) ** 2 < 12 or (x - 7) ** 2 + (y - 9) ** 2 < 5 else hide()
        across = left_edges[face] + x
        ragged = s.random.uniform(-0.5, 0.5)
        for blot_x, blot_y, reach in blots:
            gap = min(abs(across - blot_x), 44 - abs(across - blot_x))
            if (gap ** 2 + ((y - blot_y) * 0.85) ** 2) ** 0.5 < reach + ragged:
                return white()
        return hide()

    s.box(18, 4, 12, 18, 10, body)

    udder = s.mottled(ramp((230, 160, 154), 0.04))
    s.box(52, 0, 4, 6, 1, lambda *_: udder())
    s.stamp(53, 1, ["....", ".t.t", "....", "....", ".t.t"], {"t": (196, 112, 112)})

    def leg(face, x, y, w, h):
        if face == "bottom" or face != "top" and y >= h - 2:
            return hoof()
        return white() if face != "top" and y >= h - 5 + (x % 2) else hide()

    s.box(0, 16, 4, 12, 4, leg)

    muzzle = s.mottled(ramp((206, 176, 164), 0.04))
    s.box(0, 32, 6, 3, 1, lambda *_: muzzle())
    s.stamp(1, 33, [".n..n.", "......", "..mm.."], {"n": (78, 54, 50), "m": (150, 116, 108)})
    return s.image


def sheep():
    s = Skin(64, seed=31)
    skin = s.mottled(ramp((196, 164, 140), 0.05))
    hoof = s.mottled(ramp((86, 70, 60), 0.06))

    s.box(0, 0, 6, 6, 8, lambda *_: skin())
    s.stamp(8, 8, [
        "......",
        "wk..kw",
        "......",
        "..pp..",
        "..mm..",
        "......",
    ], {"w": (246, 246, 246), "k": (22, 20, 24), "p": (222, 142, 138), "m": (150, 112, 98)})

    s.box(28, 8, 8, 16, 6, lambda *_: skin())
    s.box(0, 16, 4, 12, 4, lambda face, x, y, w, h: hoof() if face == "bottom" or face != "top" and y >= 11 else skin())

    # Wool is curls thrown down at random, each lit from above and shadowed underneath. They wrap round the edges
    # of the tile they are drawn on, so the same fleece can be laid over every box.
    size = 16
    tile = [[(228, 226, 220)] * size for _ in range(size)]
    curls = [(x, y) for x in range(0, size, 3) for y in range(0, size, 3)]
    s.random.shuffle(curls)
    for x, y in curls:
        x += s.random.randint(-1, 1)
        y += s.random.randint(-1, 1)
        for dx, dy, color in [
            (0, 0, (250, 249, 246)), (1, 0, (246, 245, 241)), (-1, 1, (240, 238, 233)), (0, 1, (236, 234, 228)),
            (1, 1, (230, 228, 222)), (0, 2, (212, 209, 203)), (1, 2, (206, 203, 197)),
        ]:
            tile[(y + dy) % size][(x + dx) % size] = color

    def fleece(face, x, y, w, h):
        return tile[y % size][(x + {"left": 5, "back": 9, "top": 3}.get(face, 0)) % size]

    s.box(28, 40, 8, 16, 6, fleece)
    s.box(0, 48, 4, 6, 4, fleece)
    s.box(0, 32, 6, 6, 6, fleece)

    # The hood is open at the front apart from a fringe, which is where the face looks out.
    for y in range(6):
        for x in range(6):
            if y >= 2 or (y == 1 and 1 <= x <= 4):
                s.image.putpixel((6 + x, 38 + y), (0, 0, 0, 0))
    return s.image


if __name__ == "__main__":
    here = os.path.dirname(os.path.abspath(__file__))
    resources = os.path.normpath(os.path.join(here, "..", "src", "Minecraft.Core", "Resources"))

    for draw in (zombie, pig, cow, sheep):
        path = os.path.join(resources, draw.__name__ + ".png")
        draw().save(path)
        print("wrote", path)
