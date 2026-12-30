"""Draws the picture of the death screen: a gravestone and candles in front of a dark wall.

Run: python death_art.py. Then copy sprites/Panels/Gravestone.png to Art/UI/Panels.
"""
import random
from pathlib import Path

import kit_art as art

WIDTH, HEIGHT = 248, 112
FLOOR = HEIGHT - 13
MIDDLE = WIDTH // 2
GLOW = (232, 140, 50)

# Center, top and half of the width. The first two are tall and give light.
CANDLES = ((48, 68, 5), (WIDTH - 49, 68, 5), (30, 80, 4), (WIDTH - 31, 80, 4))


def draw_wall(d):
    rnd = random.Random(5)
    for row in range(-1, 9):
        y = row * 14
        for column in range(-1, 11):
            x = column * 28 + row % 2 * 14
            d.rectangle((x + 1, y + 1, x + 26, y + 12), fill=rnd.choice(('#1E1F29', '#21222D', '#1B1C25')))
            d.line((x + 1, y + 1, x + 26, y + 1), fill=art.STONE['shade'])
            if rnd.random() < 0.3:
                d.line((x + 6, y + 6, x + 9 + rnd.randrange(6), y + 8), fill='#15141C')


def add_glow(image):
    """Light in steps, without a smooth gradient."""
    pixels = image.load()
    for cx, _, _ in CANDLES[:2]:
        for y in range(HEIGHT):
            for x in range(WIDTH):
                distance = ((x - cx) ** 2 + ((y - 62) * 1.1) ** 2) ** 0.5
                part = 0.34 if distance < 16 else 0.22 if distance < 28 else 0.11 if distance < 42 else 0
                if part:
                    old = pixels[x, y]
                    pixels[x, y] = tuple(int(old[i] * (1 - part) + GLOW[i] * part) for i in range(3)) + (255,)


def draw_arch(d, x0, y0, x1, y1, radius, color):
    d.pieslice((x0, y0, x1, y0 + 2 * radius), 180, 360, fill=color)
    d.rectangle((x0, y0 + radius, x1, y1), fill=color)


def carved_skull():
    """The skull of the kit in grey stone."""
    skull = art.icon_fallen()
    pixels = skull.load()
    for y in range(skull.height):
        for x in range(skull.width):
            if pixels[x, y][3]:
                light = sum(pixels[x, y][:3]) / 3
                pixels[x, y] = (138, 143, 166, 255) if light > 200 else (104, 108, 132, 255) if light > 120 else (26, 27, 36, 255)
    return skull


def draw_stone(image, d):
    stone, m, h = art.STONE, MIDDLE, HEIGHT
    draw_arch(d, m - 41, 4, m + 41, h - 12, 41, art.OUTLINE)
    draw_arch(d, m - 40, 5, m + 40, h - 12, 40, stone['light'])
    draw_arch(d, m - 38, 7, m + 40, h - 12, 39, stone['base'])
    draw_arch(d, m - 32, 13, m + 32, h - 18, 32, stone['shade'])
    draw_arch(d, m - 31, 15, m + 32, h - 18, 32, '#30323F')

    # Base.
    d.rectangle((m - 50, h - 16, m + 50, h - 5), fill=art.OUTLINE)
    d.rectangle((m - 49, h - 15, m + 49, h - 6), fill=stone['base'])
    d.line((m - 49, h - 15, m + 49, h - 15), fill=stone['light'])
    d.rectangle((m - 49, h - 8, m + 49, h - 6), fill=stone['shade'])

    # Cracks and moss.
    for crack in ([(m + 22, 9), (m + 18, 17), (m + 23, 24), (m + 20, 31)], [(m - 40, 66), (m - 33, 70), (m - 35, 77)]):
        d.line(crack, fill=stone['dark'])
    for x, y in ((m - 37, 88), (m - 35, 90), (m - 37, 91), (m + 36, 84), (m + 37, 87),
                 (m - 47, h - 15), (m - 43, h - 15), (m + 40, h - 15), (m + 44, h - 14)):
        d.rectangle((x, y, x + 2, y + 1), fill='#3F6B3A')

    # The skull and a worn inscription.
    image.alpha_composite(carved_skull(), (m - 16, 26))
    for x, y in ((m - 20, 66), (m - 14, 73)):
        d.rectangle((x, y, 2 * m - x, y + 1), fill=stone['dark'])
        d.line((x, y + 2, 2 * m - x, y + 2), fill=stone['light'])


def draw_candle(d, cx, top, r):
    d.rectangle((cx - r - 1, top, cx + r + 1, HEIGHT - 7), fill=art.OUTLINE)
    d.rectangle((cx - r, top + 1, cx + r, HEIGHT - 8), fill='#D9C08F')
    d.rectangle((cx + r - 2, top + 1, cx + r, HEIGHT - 8), fill='#A98A58')
    d.line((cx - r, top + 1, cx + r, top + 1), fill='#F6E6BC')
    d.rectangle((cx - r + 1, top + 1, cx - r + 2, top + (11 if r == 5 else 7)), fill='#F6E6BC')
    d.rectangle((cx - r - 4, HEIGHT - 9, cx + r + 4, HEIGHT - 6), fill=art.OUTLINE)
    d.rectangle((cx - r - 3, HEIGHT - 8, cx + r + 3, HEIGHT - 7), fill=art.GOLD['dark'])
    d.line((cx, top - 2, cx, top), fill=art.OUTLINE)
    d.polygon([(cx, top - 14), (cx + 4, top - 6), (cx + 2, top - 2), (cx - 2, top - 2), (cx - 4, top - 6)], fill='#E8742A')
    d.polygon([(cx, top - 10), (cx + 2, top - 5), (cx + 1, top - 3), (cx - 1, top - 3), (cx - 2, top - 5)], fill=art.GOLD['light'])


def gravestone():
    image = art.new(WIDTH, HEIGHT, '#15141C')
    d = art.pen(image)
    draw_wall(d)
    add_glow(image)
    d.rectangle((0, FLOOR, WIDTH, HEIGHT), fill='#17161E')
    d.line((0, FLOOR, WIDTH, FLOOR), fill=art.STONE['shade'])
    draw_stone(image, d)
    for candle in CANDLES:
        draw_candle(d, *candle)
    return image.convert('RGB')


if __name__ == '__main__':
    gravestone().save(Path(__file__).resolve().parent / 'sprites/Panels/Gravestone.png')
