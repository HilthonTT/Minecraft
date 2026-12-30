"""Draws Resources/items.png, the sheet everything that is not a block is shown as.

The block sheet is photographs of surfaces and had to be drawn by hand. This one is twenty five tools that are
five shapes in five colours, and a handful of materials and meals, so it is generated: the shapes are written down once
below and stamped out in each material's palette. Re-run it after editing a shape or a palette.

    python tools/make-item-atlas.py

The output is committed, so a build never depends on this having been run. Keep the cell coordinates in step
with Shapes/ItemAtlas.cs, which is what the game reads them back out by.

The seeds, the buckets and the door were drawn by hand straight into the sheet. The script starts from the
sheet as it stands and only redraws the cells it owns, so running it leaves those alone.

Requires Pillow.
"""

import math
import os
from PIL import Image

# One cell is drawn at 16x16 and scaled up to the size the block sheet uses, so an item's pixels are the
# same size on screen as a block's texels rather than half of them.
SPRITE = 16
CELLS_PER_ROW = 16
SCALE = 2
CELL = SPRITE * SCALE

CLEAR = (0, 0, 0, 0)

# outline, dark, mid, light, shine. Every tool head is a silhouette shaded in these five from its lower right
# edge up to its upper left one, which is where the light comes from.
MATERIALS = [
    ("wood",    (58, 41, 19),  (96, 70, 34),   (132, 100, 52),  (160, 126, 72),  (184, 150, 94)),
    ("stone",   (54, 54, 56),  (92, 92, 94),   (128, 128, 130), (158, 158, 160), (188, 188, 190)),
    ("iron",    (62, 62, 68),  (128, 130, 136), (188, 190, 194), (224, 226, 228), (255, 255, 255)),
    ("gold",    (92, 58, 12),  (176, 120, 24), (232, 184, 44),  (252, 222, 88),  (255, 250, 180)),
    ("diamond", (14, 62, 60),  (30, 132, 124), (52, 194, 180),  (112, 234, 220), (206, 255, 248)),
]

HANDLE_OUTLINE = (46, 30, 12)
HANDLE_DARK = (84, 58, 26)
HANDLE_MID = (120, 86, 42)
HANDLE_LIGHT = (150, 112, 60)


class Sprite:
    """A 16x16 square of pixels, with the origin at the top left."""

    def __init__(self):
        self.pixels = {}

    def put(self, x, y, color):
        if 0 <= x < SPRITE and 0 <= y < SPRITE:
            self.pixels[(x, y)] = color

    def rect(self, x0, y0, x1, y1, color):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, color)

    def diagonal(self, x, y, steps, color, dx=1, dy=-1):
        """A run of pixels stepping one across and one up, which every tool is built out of."""
        for i in range(steps):
            self.put(x + i * dx, y + i * dy, color)

    def to_image(self):
        image = Image.new("RGBA", (SPRITE, SPRITE), CLEAR)
        for (x, y), color in self.pixels.items():
            image.putpixel((x, y), color + (255,))
        return image.resize((CELL, CELL), Image.NEAREST)


def across(x, y):
    """How far a pixel is off the diagonal every tool lies along: negative above it, positive below."""
    return x + y - 15


def along(x, y):
    """How far up that diagonal a pixel is, from -15 at the bottom left corner to 15 at the top right."""
    return x - y


def every_pixel():
    return ((x, y) for y in range(SPRITE) for x in range(SPRITE))


def handle(sprite, bottom=-12, top=9):
    """The shaft, two pixels of wood with a darker one under them. Shared by everything but the sword."""
    for x, y in every_pixel():
        if bottom <= along(x, y) <= top and abs(across(x, y)) <= 1:
            shades = {-1: HANDLE_LIGHT, 0: HANDLE_MID, 1: HANDLE_OUTLINE}
            # A knot every few pixels keeps it from reading as a painted stripe.
            color = HANDLE_DARK if across(x, y) == 0 and along(x, y) % 4 == 1 else shades[across(x, y)]
            sprite.put(x, y, color)


def shade(sprite, mask, palette):
    """Fills a silhouette in: dark round the edge, and lit from the upper left on the inside."""
    outline, dark, mid, light, shine = palette
    for x, y in mask:
        lower = (x + 1, y) not in mask or (x, y + 1) not in mask
        upper = (x - 1, y) not in mask or (x, y - 1) not in mask
        if lower:
            color = outline
        elif upper:
            color = dark
        elif (x - 2, y) not in mask or (x, y - 2) not in mask:
            color = shine if (x * 3 + y) % 5 == 0 else light
        else:
            color = mid
        sprite.put(x, y, color)


def silhouette(top, *rows):
    return {(x, top + y) for y, row in enumerate(rows) for x, mark in enumerate(row) if mark == "X"}


def pickaxe(*palette):
    s = Sprite()
    handle(s)
    # Half a hoop about the foot of the shaft, thick where the shaft meets it and running out to two points.
    mask = set()
    for x, y in every_pixel():
        dx, dy = x - 2.5, 12.5 - y
        angle = abs(math.degrees(math.atan2(dy, dx)) - 45)
        thickness = 1.75 - 1.15 * (angle / 40) ** 2
        if angle <= 40 and abs(math.hypot(dx, dy) - 11.6) <= thickness:
            mask.add((x, y))
    shade(s, mask, palette)
    return s


def axe(*palette):
    s = Sprite()
    handle(s, top=11)
    # A broad blade hung off the upper side of the shaft. Lopsided on purpose, which is what tells it apart.
    shade(s, silhouette(
        1,
        "........XX......",
        "......XXXXX.....",
        "....XXXXXXXX....",
        "...XXXXXXXXX....",
        "...XXXXXXXX.....",
        "...XXXXXXX......",
        "....XXXXXX......",
        ".....XX.XX......",
    ), palette)
    return s


def shovel(*palette):
    s = Sprite()
    handle(s, top=4)
    shade(s, {
        (x, y) for x, y in every_pixel()
        if ((along(x, y) - 7.5) / 5.4) ** 2 + (across(x, y) / 3.9) ** 2 <= 1
    }, palette)
    return s


def hoe(*palette):
    s = Sprite()
    handle(s, top=10)
    shade(s, silhouette(
        1,
        "......XXXXXX....",
        "....XXXXXXXXX...",
        "....XXXXXXXXXX..",
        "....XX....XXX...",
    ), palette)
    return s


def sword(*palette):
    outline, dark, mid, light, shine = palette
    s = Sprite()
    for x, y in every_pixel():
        off, up = across(x, y), along(x, y)

        # The blade: a bright edge, a ridge down the middle and a dark line either side, closing to a point.
        if -3 <= up <= 15 and abs(off) <= min(2, 15 - up):
            s.put(x, y, {-2: dark, -1: shine, 0: light, 1: mid, 2: outline}[off])
            if abs(off) == 15 - up:
                s.put(x, y, outline)

        # The grip, wound in darker leather.
        if -12 <= up <= -7 and abs(off) <= 1:
            wound = HANDLE_DARK if up % 4 < 2 else HANDLE_MID
            s.put(x, y, HANDLE_OUTLINE if off == 1 else wound)

    # The guard crosses the blade rather than running along it.
    for x, y in every_pixel():
        off, up = across(x, y), along(x, y)
        if -7 <= up <= -4 and abs(off) <= 6:
            s.put(x, y, outline if up == -7 or abs(off) >= 5 else mid if up < -4 else dark)

    s.rect(0, 13, 2, 15, outline)
    s.put(1, 14, light)
    s.put(1, 13, dark)
    s.put(2, 14, dark)
    return s


TOOLS = [
    ("pickaxe", 0, pickaxe),
    ("axe", 1, axe),
    ("shovel", 2, shovel),
    ("sword", 3, sword),
    ("hoe", 6, hoe),
]


def stick():
    s = Sprite()
    handle(s, bottom=-9, top=9)
    return s


def lump(*palette):
    """An irregular nugget, which is what coal and charcoal both come out as."""
    s = Sprite()
    shade(s, silhouette(
        3,
        "......XXXX......",
        "....XXXXXXXX....",
        "...XXXXXXXXXX...",
        "..XXXXXXXXXXX...",
        "..XXXXXXXXXXXX..",
        "..XXXXXXXXXXXX..",
        "...XXXXXXXXXXX..",
        "...XXXXXXXXXX...",
        ".....XXXXXXX....",
    ), palette)
    s.put(9, 8, palette[3])
    s.put(10, 7, palette[2])
    s.put(6, 9, palette[1])
    s.put(7, 9, palette[1])
    return s


def ingot(*palette):
    """A bar lying at an angle, its top face to the light and its end and side in shade."""
    outline, dark, mid, light, shine = palette
    s = Sprite()
    shade(s, silhouette(
        4,
        ".........XXXX...",
        "......XXXXXXXX..",
        "...XXXXXXXXXXXX.",
        ".XXXXXXXXXXXXXX.",
        ".XXXXXXXXXXXXXX.",
        ".XXXXXXXXXXXX...",
        ".XXXXXXXXX......",
        "..XXXXX.........",
    ), (outline, dark, light, light, shine))
    for x, y in [(2, 8), (3, 9), (4, 9), (5, 10), (6, 9), (7, 9), (8, 9), (9, 8), (10, 8), (11, 8), (12, 7), (13, 7)]:
        s.put(x, y, dark)
    for x, y in [(2, 9), (3, 10), (4, 10), (6, 10), (7, 10), (8, 10) , (9, 9), (10, 9), (11, 9), (12, 8), (13, 8)]:
        if (x, y) in s.pixels and s.pixels[(x, y)] != outline:
            s.put(x, y, mid)
    return s


def gem(*palette):
    """A cut stone: a table across the top and facets falling away from it."""
    outline, dark, mid, light, shine = palette
    s = Sprite()
    rows = [
        "....XXXXXXXX....",
        "...XXXXXXXXXX...",
        "..XXXXXXXXXXXX..",
        "..XXXXXXXXXXXX..",
        "..XXXXXXXXXXXX..",
        "...XXXXXXXXXX...",
        "....XXXXXXXX....",
        ".....XXXXXX.....",
        "......XXXX......",
        ".......XX.......",
    ]
    mask = silhouette(3, *rows)
    for x, y in mask:
        edge = any(n not in mask for n in [(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)])
        if edge:
            s.put(x, y, outline if x > 7 or y > 8 else dark)
        elif y <= 5:
            s.put(x, y, shine if x < 8 else light)
        elif y == 6:
            s.put(x, y, light)
        else:
            s.put(x, y, light if x < 6 else mid if x < 10 else dark)
    s.put(5, 7, shine)
    return s


def dust(light, mid, dark):
    """Scattered specks rather than a solid body, since redstone comes up as powder."""
    s = Sprite()
    for x, y in [(5, 5), (9, 4), (6, 8), (10, 7), (4, 10), (8, 10), (11, 10), (7, 12), (10, 12)]:
        s.put(x, y, light)
        s.put(x + 1, y, mid)
        s.put(x, y + 1, dark)
    return s


BONE_LIGHT = (240, 236, 224)
BONE_DARK = (196, 188, 170)


def cut(light, mid, dark, fat):
    s = Sprite()
    s.rect(5, 4, 10, 4, fat)
    s.rect(4, 5, 11, 5, fat)
    s.put(3, 6, fat)
    s.put(12, 6, fat)
    s.rect(4, 6, 11, 10, mid)
    s.rect(3, 7, 12, 10, mid)
    s.rect(4, 11, 11, 11, mid)
    s.rect(5, 12, 10, 12, dark)
    s.rect(5, 6, 8, 8, light)
    s.rect(9, 9, 11, 10, dark)
    s.put(3, 10, dark)
    s.put(12, 10, dark)
    return s


def drumstick(light, mid, dark):
    s = Sprite()
    s.rect(8, 2, 11, 2, mid)
    s.rect(7, 3, 12, 7, mid)
    s.rect(8, 8, 11, 8, dark)
    s.rect(8, 3, 10, 5, light)
    s.rect(11, 6, 12, 7, dark)
    s.diagonal(7, 9, 4, BONE_LIGHT, dx=-1, dy=1)
    s.diagonal(8, 9, 4, BONE_DARK, dx=-1, dy=1)
    s.rect(2, 12, 3, 13, BONE_LIGHT)
    s.put(4, 14, BONE_DARK)
    s.put(1, 12, BONE_DARK)
    return s


def loaf(light, mid, dark):
    s = Sprite()
    s.rect(5, 5, 10, 5, light)
    s.rect(4, 6, 11, 6, light)
    s.rect(3, 7, 12, 10, mid)
    s.rect(4, 11, 11, 11, dark)
    s.rect(4, 7, 11, 7, light)
    for x in (5, 8, 11):
        s.put(x, 8, dark)
        s.put(x - 1, 9, dark)
    return s


def build():
    here = os.path.dirname(os.path.abspath(__file__))
    out = os.path.normpath(os.path.join(here, "..", "src", "Minecraft.Core", "Resources", "items.png"))

    with Image.open(out) as existing:
        sheet = existing.convert("RGBA")

    def place(sprite, column, row):
        sheet.paste(sprite.to_image(), (column * CELL, row * CELL))

    for _, row, draw in TOOLS:
        for column, (_, *palette) in enumerate(MATERIALS):
            place(draw(*palette), column, row)

    # The loose materials, in the order ItemAtlas.cs names them.
    place(stick(), 0, 4)
    place(lump((12, 12, 14), (26, 26, 28), (40, 40, 44), (62, 62, 68), (98, 98, 106)), 1, 4)
    place(ingot(*MATERIALS[2][1:]), 2, 4)
    place(ingot(*MATERIALS[3][1:]), 3, 4)
    place(gem(*MATERIALS[4][1:]), 4, 4)
    place(dust((255, 96, 96), (208, 40, 40), (140, 16, 16)), 5, 4)
    place(lump((20, 14, 10), (38, 28, 21), (58, 45, 35), (84, 67, 54), (118, 98, 82)), 6, 4)

    place(cut((236, 118, 118), (204, 62, 62), (150, 34, 34), (244, 234, 222)), 0, 5)
    place(cut((178, 116, 74), (136, 80, 48), (92, 52, 30), (206, 176, 134)), 1, 5)
    place(cut((252, 184, 184), (236, 138, 144), (190, 96, 106), (255, 238, 236)), 2, 5)
    place(cut((222, 166, 114), (184, 124, 78), (132, 82, 50), (238, 208, 162)), 3, 5)
    place(drumstick((228, 104, 104), (198, 60, 60), (146, 34, 34)), 4, 5)
    place(drumstick((176, 118, 76), (138, 84, 50), (94, 54, 32)), 5, 5)
    place(cut((150, 160, 88), (116, 126, 62), (80, 86, 44), (176, 96, 84)), 6, 5)
    place(loaf((236, 190, 110), (204, 148, 72), (152, 102, 46)), 7, 5)

    sheet.save(out)
    print("wrote", out, sheet.size)


if __name__ == "__main__":
    build()
