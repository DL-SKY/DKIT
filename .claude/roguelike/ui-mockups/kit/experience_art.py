"""Icons of the three experience potions: the bottle and the number of arrows grow with the potion.

Run: python experience_art.py [output folder]. Without a folder it writes into the game resources.
"""
import sys
from pathlib import Path

from PIL import Image

SIZE = (20, 26)
OUTLINE = '#16121C'
CORK = ('#96623C', '#7A4C2C')
GLASS = {'light': '#C3DBF7', 'base': '#8FA0B6', 'rim': '#A9BFD8', 'dark': '#5E6B7C'}
DRINK = {'light': '#7DF5DC', 'base': '#25C7AE', 'dark': '#12806F'}
MARK = '#FFF3A8'
MARK_SHADE = '#0B5A50'

# Radii of the body, half of the neck, height of the neck, tops of the arrows.
POTIONS = {
    'SmallExperiencePotion': (6.0, 5.0, 2, 2, [18]),
    'MediumExperiencePotion': (7.6, 6.8, 2, 3, [15, 19]),
    'LargeExperiencePotion': (9.0, 8.6, 3, 3, [11, 15, 19]),
}


def draw(rx, ry, neck, neck_height, arrows):
    image = Image.new('RGBA', SIZE)
    cells = {}
    cx, cy = 9.5, 24.5 - ry
    for y in range(SIZE[1]):
        for x in range(SIZE[0]):
            dx, dy = (x - cx) / rx, (y - cy) / ry
            distance = dx * dx + dy * dy
            if distance > 1:
                continue

            inner = ((x - cx) / (rx - 1.1)) ** 2 + ((y - cy) / (ry - 1.1)) ** 2
            slope = dx * 0.5 + dy
            if inner > 1 or dy < -0.55:
                cells[x, y] = GLASS['rim'] if slope < 0 else GLASS['dark']
            else:
                cells[x, y] = DRINK['light'] if slope < -0.45 else DRINK['base'] if slope < 0.45 else DRINK['dark']

    top = round(cy - ry)
    left, right = 10 - neck, 9 + neck
    for y in range(top - neck_height, top + 2):
        for x in range(left, right + 1):
            cells[x, y] = GLASS['light'] if x == left else GLASS['base']

    rim = top - neck_height - 1
    for x in range(left - 1, right + 2):
        cells[x, rim] = GLASS['rim']

    for y in range(rim - 2, rim):
        for x in range(left, right + 1):
            cells[x, y] = CORK[0] if x < right else CORK[1]

    for y in arrows:
        for x, row in ((9, 0), (10, 0), (8, 1), (11, 1), (7, 2), (12, 2)):
            cells[x, y + row] = MARK
            if cells.get((x, y + row + 1)) != MARK:
                cells[x, y + row + 1] = MARK_SHADE

    shine = round(cx - rx * 0.6), round(cy - ry * 0.35)
    cells[shine] = '#FFFFFF'
    cells[shine[0], shine[1] + 1] = '#FFFFFF'

    for x, y in list(cells):
        for near in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            cells.setdefault(near, OUTLINE)

    for (x, y), color in cells.items():
        if not (0 <= x < SIZE[0] and 0 <= y < SIZE[1]):
            raise ValueError(f'The picture does not fit: {x}, {y}')

        image.paste(color, (x, y, x + 1, y + 1))
    return image


if __name__ == '__main__':
    default = Path(__file__).resolve().parents[4] / 'Assets/Modules/Roguelike/Resources/Items/Roguelike' if len(sys.argv) < 2 else None
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else default
    for name, numbers in POTIONS.items():
        draw(*numbers).save(folder / f'{name}.png')
