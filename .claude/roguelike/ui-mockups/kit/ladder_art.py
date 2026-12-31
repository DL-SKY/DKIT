"""Wood of the ladders at the way in and the way down: a strip of four 48x48 tiles. Run it to save it right into the game.

A stick is two or three pixels wide and takes the left edge of a tile, the grain goes along the stick.
"""
import random
from pathlib import Path

from PIL import Image

GAME = Path(__file__).resolve().parents[4] / 'Assets/Modules/Roguelike/Resources'
SIZE = 48
TILES = 4
LIGHT, BASE, SHADE, DARK = '#B98A54', '#96683A', '#74492A', '#4E2F1D'


def tile(seed):
    rng = random.Random(seed)
    image = Image.new('RGB', (SIZE, SIZE), BASE)
    for x in range(SIZE):
        y = 0
        while y < SIZE:
            length = rng.randint(4, 11)
            color = rng.choice((LIGHT, BASE, BASE) if x % 3 == 0 else (BASE, BASE, SHADE) if x % 3 == 1 else (SHADE, SHADE, BASE))
            for row in range(y, min(y + length, SIZE)):
                image.putpixel((x, row), tuple(int(color[i:i + 2], 16) for i in (1, 3, 5)))
            y += length
    # Knots.
    for _ in range(14):
        x, y = rng.randrange(SIZE), rng.randrange(SIZE)
        image.putpixel((x, y), tuple(int(DARK[i:i + 2], 16) for i in (1, 3, 5)))
    for y in (rng.randrange(6, 20), rng.randrange(28, 44)):
        image.putpixel((1, y), tuple(int(DARK[i:i + 2], 16) for i in (1, 3, 5)))
    return image


def main():
    strip = Image.new('RGB', (SIZE * TILES, SIZE))
    for i in range(TILES):
        strip.paste(tile(i + 1), (i * SIZE, 0))
    strip.save(GAME / 'Styles/Roguelike/Dungeon/DungeonLadder.png')


if __name__ == '__main__':
    main()
