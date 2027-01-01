"""Pictures of square buttons: 32x32, a light sign with a dark line, like the signs of the raid screen.

Run it to save them right into the game. Add a path of a folder to get enlarged copies there too.
"""
import math
import sys
from pathlib import Path

from PIL import Image

ICONS = Path(__file__).resolve().parents[4] / 'Assets/Modules/Roguelike/Resources/Icons/Roguelike'
SIZE = 32
LIGHT = (236, 232, 214, 255)
DARK = (18, 16, 24, 255)


def is_inside(x, y, points):
    """A convex polygon with clockwise points, y goes down."""
    for i, (ax, ay) in enumerate(points):
        bx, by = points[(i + 1) % len(points)]
        if (bx - ax) * (y - ay) - (by - ay) * (x - ax) < 0:
            return False
    return True


def draw(is_light):
    image = Image.new('RGBA', (SIZE, SIZE))
    sign = {(x, y) for x in range(SIZE) for y in range(SIZE) if is_light(x + 0.5 - SIZE / 2, y + 0.5 - SIZE / 2)}
    for x, y in sign:
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            image.putpixel((x + dx, y + dy), LIGHT if (x + dx, y + dy) in sign else DARK)
    return image


def refresh(inner=5.6, outer=8.6, start=190, end=300, length=7, width=5):
    """Two arrows that run clockwise one after another."""
    turn = math.radians(end)
    middle = (inner + outer) / 2
    cx, cy = math.cos(turn) * middle, math.sin(turn) * middle
    ahead = (-math.sin(turn), math.cos(turn))
    aside = (math.cos(turn), math.sin(turn))
    head = [(cx + aside[0] * width, cy + aside[1] * width),
            (cx + ahead[0] * length, cy + ahead[1] * length),
            (cx - aside[0] * width, cy - aside[1] * width)]

    def is_arrow(x, y):
        angle = math.degrees(math.atan2(y, x)) % 360
        return inner <= math.hypot(x, y) <= outer and start <= angle <= end or is_inside(x, y, head)

    return draw(lambda x, y: is_arrow(x, y) or is_arrow(-x, -y))


def to_stash():
    """Three arrows that point down: the backpack goes to the common inventory."""
    def is_arrow(x, y):
        for cy in (-7.2, 0.0, 7.2):
            if abs(x) <= 6.2 and abs(y - cy + 1.4) <= 1.3:
                return True
            if y >= cy - 1.6 and y <= cy + 3.4 and abs(x) <= (cy + 3.4 - y) * 1.7:
                return True
        return False

    return draw(is_arrow)


ALL = {'Refresh': refresh, 'ToStash': to_stash}


if __name__ == '__main__':
    for name, create in ALL.items():
        picture = create()
        picture.save(ICONS / f'{name}.png')
        if len(sys.argv) > 1:
            picture.resize((SIZE * 12, SIZE * 12), Image.NEAREST).save(Path(sys.argv[1]) / f'{name}.png')
