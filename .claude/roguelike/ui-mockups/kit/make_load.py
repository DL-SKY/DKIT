"""Draws the sprites of the loading screen and its mockup. The rest of the kit is in kit_art.py.

Run: python make_load.py
"""
import math
import random
from functools import lru_cache
from pathlib import Path

from PIL import Image, ImageDraw

import kit_art as art
from make_kit import INK, Screen

HERE = Path(__file__).resolve().parent

# The picture is larger than the 270x540 screen: it covers tall and wide screens and the area under a cutout.
WIDTH, HEIGHT = 540, 704
TOP = (HEIGHT - 540) // 2
CX = WIDTH // 2
FLOOR = TOP + 378
SPRING = TOP + 226
RADIUS = 80
FRAME = 18
VANISH = TOP + 292
FAR = 0.27
MORTAR = '#13131B'
EDGE = '#0D0B10'     # The same color fills the screen behind the picture.
BRICKS = ('#2B2D3B', '#303243', '#272936', '#343749')
STONES = ('#454960', '#4B4F67', '#40445A')
GLOW = ('#0A111C', '#0D1A2A', '#11273B', '#163850', '#1E4F6C', '#2B6C8B', '#3F8FAC', '#66B4C8')


def rgb(color):
    return tuple(int(color[i:i + 2], 16) for i in (1, 3, 5)) if isinstance(color, str) else color[:3]


def mix(a, b, part):
    return tuple(round(x + (y - x) * part) for x, y in zip(rgb(a), rgb(b))) + (255,)


def inside(x, y, radius=RADIUS):
    """Coordinates are relative to the middle of the passage, y is the row of the picture."""
    if y > FLOOR:
        return False
    if y >= SPRING:
        return abs(x) <= radius
    return x * x + (y - SPRING) ** 2 <= radius * radius


def noise(*key):
    return random.Random(repr(key)).random()


def wall(d, rnd):
    for row, y in enumerate(range(FLOOR - 16 * 30, FLOOR, 16)):
        x = -(row % 2) * 16 - rnd.randrange(8)
        while x < WIDTH:
            w = rnd.choice((22, 26, 30, 34))
            color = rnd.choice(BRICKS)
            d.rectangle((x, y, x + w - 1, y + 15), fill=MORTAR)
            d.rectangle((x + 1, y + 1, x + w - 2, y + 14), fill=color)
            d.line((x + 2, y + 1, x + w - 3, y + 1), fill=mix(color, '#7A7F99', 0.3))
            d.line((x + 1, y + 14, x + w - 2, y + 14), fill=mix(color, '#000000', 0.35))
            for _ in range(3):
                sx, sy = x + rnd.randrange(3, w - 6), y + rnd.randrange(3, 12)
                d.line((sx, sy, sx + rnd.randrange(1, 5), sy), fill=mix(color, '#000000', 0.25))
            for px, py in ((x + 1, y + 1), (x + w - 2, y + 1), (x + 1, y + 14), (x + w - 2, y + 14)):
                if rnd.random() < 0.6:
                    d.point((px, py), fill=MORTAR)
            if rnd.random() < 0.12:
                cx, cy = x + rnd.randrange(6, w - 6), y + 1
                for _ in range(rnd.randrange(6, 12)):
                    d.point((cx, cy), fill=MORTAR)
                    cx, cy = cx + rnd.choice((-1, 0, 1)), cy + 1
            x += w


def floor(d, rnd):
    y, step, rows = FLOOR, 8, []
    while y < HEIGHT:
        rows.append((y, round(y + step)))
        y, step = round(y + step), step * 1.3
    for index, (top, bottom) in enumerate(rows):
        near = min(1, (top - FLOOR) / 160)
        shift = (index % 2) * 0.5
        for i in range(-22, 22):
            def at(line, i=i):
                return CX + (i + shift) * (20 + (line - FLOOR) * 0.34)
            color = mix(mix('#2C3247', '#1D1E2A', near), rnd.choice(('#000000', '#3A4260')), rnd.random() * 0.16)
            d.polygon(((at(top), top), (at(top) + at(top, i + 1) - at(top), top),
                       (at(bottom, i + 1), bottom), (at(bottom), bottom)), fill=color)
            d.line((at(top), top, at(bottom), bottom), fill=MORTAR)
        d.line((0, top, WIDTH, top), fill=MORTAR)
        d.line((0, top + 1, WIDTH, top + 1), fill=mix('#465673', '#262838', near))


@lru_cache(None)
def depth_scale(x, y):
    """How small the arch must be to pass through this pixel: 1 at the entrance, smaller further away."""
    low, high = 0.01, 1.0
    for _ in range(12):
        middle = (low + high) / 2
        if inside(x / middle, VANISH + (y - VANISH) / middle):
            high = middle
        else:
            low = middle
    return high


def tunnel(image):
    def cell(x, y):
        scale = depth_scale(x, y)
        if scale < FAR:
            return None
        ring = int((1 / scale - 1) * 2.6)
        px, py = x / scale, VANISH + (y - VANISH) / scale
        if py > FLOOR - 1.5:
            return 'floor', ring, math.floor(px / 27 + ring % 2 * 0.5), scale
        if py >= SPRING:
            along = (FLOOR - py) / 22
        else:
            along = (FLOOR - SPRING) / 22 + math.atan2(SPRING - py, abs(px)) * RADIUS / 22
        return 'wall', ring, math.floor(along + ring % 2 * 0.5) * (1 if x > 0 else -1) + (1000 if x > 0 else 0), scale

    for y in range(SPRING - RADIUS, FLOOR):
        for column in range(CX - RADIUS, CX + RADIUS):
            x = column - CX + 0.5
            if not inside(x, y):
                continue
            here = cell(x, y)
            if here is None:
                distance = math.hypot(x * 1.2, y - VANISH - 4)
                level = 7.6 - distance / 13 + (0.25 if (column + y) % 2 else -0.25)
                color = GLOW[max(4, min(7, int(level)))]
            else:
                kind, ring, index, scale = here
                level = (1 - scale) / (1 - FAR) * 4.6 + (0.9 if kind == 'floor' else 0.3) + noise(kind, ring, index) * 1.1
                right, below = cell(x + 1, y), cell(x, y + 1)
                is_joint = any(n is None or n[:3] != here[:3] for n in (right, below) if n is None or inside(x + 1, y))
                level -= 1.7 if is_joint else 0
                color = GLOW[max(0, min(6, int(level)))]
            image.putpixel((column, y), rgb(color) + (255,))


def frame(d, rnd):
    outer = RADIUS + FRAME
    for y in range(FLOOR - 19, SPRING - 19, -19):
        top = max(y, SPRING)
        for side in (-1, 1):
            wide = rnd.choice((0, 3))
            x0 = CX - outer - (wide if side < 0 else 0) if side < 0 else CX + RADIUS
            x1 = x0 + FRAME + wide - 1
            d.rectangle((x0, top, x1, y + 18), fill=MORTAR)
            d.rectangle((x0 + 1, top + 1, x1 - 1, y + 17), fill=rnd.choice(STONES))
            d.line((x0 + 1, top + 1, x1 - 1, top + 1), fill='#6B708C')
            edge = x1 - 1 if side < 0 else x0 + 1
            d.line((edge, top + 2, edge, y + 16), fill='#35708C')
    count = 13
    colors = [rnd.choice(STONES) for _ in range(count)]
    colors[count // 2] = '#565B75'
    for y in range(SPRING - outer - 1, SPRING):
        for column in range(CX - outer - 1, CX + outer + 1):
            x = column - CX + 0.5
            r = math.hypot(x, y - SPRING)
            if not RADIUS < r <= outer:
                continue
            part = (math.atan2(SPRING - y, -x) / math.pi) * count
            index = min(count - 1, int(part))
            is_edge = r > outer - 1.2 or (part - index) * math.pi / count * r < 1.2
            color = MORTAR if is_edge else '#6B708C' if r > outer - 2.6 else '#35708C' if r < RADIUS + 1.6 else colors[index]
            d.point((column, y), fill=color)


def rubble(d, rnd):
    """Fallen stones along the walls. The way in stays free."""
    for side in (-1, 1):
        for _ in range(34):
            x = CX + side * (RADIUS + 20 + rnd.randrange(170))
            y = FLOOR + rnd.randrange(-3, 16)
            w, h = rnd.randrange(6, 20), rnd.randrange(5, 12)
            color = rnd.choice(BRICKS)
            d.polygon(((x - 1, y + 1), (x + w // 4, y - h - 1), (x + w * 3 // 4, y - h), (x + w + 1, y + 1)), fill=MORTAR)
            d.polygon(((x + 1, y), (x + w // 4 + 1, y - h), (x + w * 3 // 4 - 1, y - h + 1), (x + w - 1, y)), fill=color)
            d.line((x + w // 4 + 1, y - h, x + w * 3 // 4 - 1, y - h), fill=mix(color, '#8A90AC', 0.4))


def flame(size=1):
    image = art.new(20, 32)
    f = ImageDraw.Draw(image)
    f.polygon(((10, 1), (12, 7), (16, 12), (17, 19), (15, 26), (11, 29), (7, 29), (3, 25), (3, 17), (6, 12), (8, 8)), fill='#D9491F')
    f.polygon(((10, 8), (12, 13), (15, 18), (13, 25), (10, 28), (7, 26), (5, 21), (7, 15)), fill='#F59A2C')
    f.polygon(((10, 16), (12, 21), (11, 26), (9, 27), (7, 23)), fill='#FFE08A')
    f.point(((5, 8), (15, 5)), fill='#F59A2C')
    return art.outline(image, '#5A1A14')


def torch(image, x, y):
    for radius, part in ((58, 0.07), (42, 0.10), (27, 0.14)):
        for py in range(y - radius - 12, y + radius):
            for px in range(x - radius, x + radius):
                distance = math.hypot(px - x, py - y + 12)
                if distance < radius - (2 if (px + py) % 2 else 0) and not inside(px - CX, py):
                    image.putpixel((px, py), mix(image.getpixel((px, py)), '#F08A30', part))
    d = ImageDraw.Draw(image)
    d.rectangle((x - 3, y + 2, x + 2, y + 28), fill=art.OUTLINE)
    d.rectangle((x - 2, y + 3, x + 1, y + 27), fill=art.BROWN['base'])
    d.line((x - 2, y + 3, x - 2, y + 27), fill=art.BROWN['light'])
    d.rectangle((x - 8, y + 12, x + 7, y + 17), fill=art.OUTLINE)
    d.rectangle((x - 7, y + 13, x + 6, y + 16), fill=art.IRON['dark'])
    d.line((x - 7, y + 13, x + 6, y + 13), fill=art.IRON['shade'])
    image.alpha_composite(flame(), (x - 10, y - 30))
    d.polygon(((x - 9, y - 5), (x + 8, y - 5), (x + 5, y + 4), (x - 6, y + 4)), fill=art.OUTLINE)
    d.polygon(((x - 7, y - 4), (x + 6, y - 4), (x + 4, y + 3), (x - 5, y + 3)), fill=art.IRON['shade'])
    d.line((x - 7, y - 4, x + 6, y - 4), fill=art.IRON['light'])


def hero(image):
    """A dark figure from behind with a shield and a torch."""
    figure = art.new(72, 84)
    d = ImageDraw.Draw(figure)
    body = '#080B12'
    d.ellipse((27, 8, 44, 27), fill=body)                                              # Helmet.
    d.rectangle((26, 18, 45, 22), fill=body)
    d.polygon(((35, 3), (36, 3), (38, 10), (33, 10)), fill=body)
    d.polygon(((19, 27), (28, 23), (43, 23), (52, 27), (54, 34), (48, 40), (47, 54), (50, 62), (21, 62), (24, 54), (23, 40), (17, 34)), fill=body)
    d.polygon(((22, 60), (34, 60), (33, 81), (22, 81)), fill=body)                     # Legs.
    d.polygon(((37, 60), (49, 60), (49, 81), (38, 81)), fill=body)
    d.rectangle((19, 79, 33, 82), fill=body)
    d.rectangle((38, 79, 52, 82), fill=body)
    d.polygon(((19, 29), (12, 40), (12, 50), (20, 48), (24, 36)), fill=body)           # Left arm and shield.
    d.ellipse((3, 34, 22, 59), fill=body)
    d.polygon(((49, 28), (58, 34), (62, 26), (58, 24), (55, 28)), fill=body)           # Raised arm and torch.
    d.rectangle((57, 18, 62, 28), fill=body)
    d.line((60, 10, 59, 30), fill=body, width=2)
    source = figure.copy()
    for y in range(1, 83):
        for x in range(1, 71):
            if not source.getpixel((x, y))[3]:
                continue
            if not source.getpixel((x, y - 1))[3]:
                figure.putpixel((x, y), mix('#2F6F8C', body, y / 95))
            elif not (source.getpixel((x - 1, y))[3] and source.getpixel((x + 1, y))[3]):
                figure.putpixel((x, y), mix('#245A74', body, y / 95))
    fire = art.new(10, 13)
    f = ImageDraw.Draw(fire)
    f.polygon(((5, 1), (8, 6), (8, 10), (5, 12), (2, 10), (2, 6)), fill='#E4602A')
    f.polygon(((5, 5), (7, 9), (5, 11), (3, 9)), fill='#FFD470')
    left, top = CX - 36, FLOOR + 10 - 83
    # Light of the small torch.
    for radius, part in ((22, 0.16), (13, 0.22)):
        for py in range(-radius, radius):
            for px in range(-radius, radius):
                if math.hypot(px, py) < radius - (px + py) % 2:
                    at = (left + 60 + px, top + 6 + py)
                    image.putpixel(at, mix(image.getpixel(at), '#F0A050', part))
    shadow = art.new(WIDTH, HEIGHT)
    ImageDraw.Draw(shadow).ellipse((CX - 30, FLOOR + 4, CX + 30, FLOOR + 16), fill=(6, 7, 12, 190))
    image.alpha_composite(shadow)
    image.alpha_composite(figure, (left, top))
    image.alpha_composite(fire, (left + 55, top - 1))


def background():
    rnd = random.Random(7)
    image = art.new(WIDTH, HEIGHT, EDGE)
    d = ImageDraw.Draw(image)
    wall(d, rnd)
    floor(d, rnd)
    tunnel(image)
    frame(d, rnd)
    rubble(d, rnd)
    for y in range(FLOOR + 1, FLOOR + 70):
        half = RADIUS + (y - FLOOR) * 0.5
        for x in range(int(CX - half), int(CX + half)):
            if (x + y) % 2 or y < FLOOR + 30:
                image.putpixel((x, y), mix(image.getpixel((x, y)), '#3A90AB', 0.32 * (1 - (y - FLOOR) / 70)))
    for x in (CX - 115, CX + 114):
        torch(image, x, TOP + 268)
    hero(image)
    # Steps of darkness to the edges. The last pixels have the color of the fill behind the picture.
    for y in range(HEIGHT):
        for x in range(WIDTH):
            part = max((TOP + 110 - y) / 190, (y - TOP - 440) / 170, (abs(x - CX) - 120) / 150, 0)
            part = min(1, int(part * 12 + (0.5 if (x + y) % 2 else 0)) / 12)
            if part:
                image.putpixel((x, y), mix(image.getpixel((x, y)), EDGE, part))
    return image


def sign():
    """A parchment on two straps with a seal. The place for the title is 176 x 44 in the middle."""
    w, h = 220, 110
    image = art.new(w, h)
    d = ImageDraw.Draw(image)
    for x in (24, w - 38):                                                              # Straps.
        d.rectangle((x, 0, x + 13, 84), fill=art.OUTLINE)
        d.rectangle((x + 1, 1, x + 12, 83), fill=art.BROWN['dark'])
        d.rectangle((x + 2, 1, x + 4, 83), fill=art.BROWN['base'])
        art.rivet(d, x + 6, 5, art.OUTLINE, art.IRON['light'])
        art.rivet(d, x + 6, 78, art.OUTLINE, art.IRON['light'])
    cloth = [(w // 2 - 15, 66), (w // 2 + 14, 66), (w // 2 + 14, 96), (w // 2, 106), (w // 2 - 15, 96)]
    d.polygon(cloth, fill=art.BROWN['dark'], outline=art.OUTLINE)
    rnd = random.Random(5)
    paper = art.new(w, h)
    p = ImageDraw.Draw(paper)
    y0, y1 = 14, 72
    lefts, rights, value = [], [], [2, 2]
    for _ in range(y0, y1):
        for i in (0, 1):
            value[i] = max(0, min(5, value[i] + rnd.choice((-1, 0, 0, 1))))
        lefts.append(6 + value[0])
        rights.append(w - 7 - value[1])
    for i, y in enumerate(range(y0, y1)):
        color = art.PAPER['light'] if i < 2 else art.PAPER['dark'] if i > 54 else art.PAPER['shade'] if i > 50 else art.PAPER['base']
        p.line((lefts[i], y, rights[i], y), fill=color)
        p.line((lefts[i], y, lefts[i] + 2, y), fill=art.PAPER['shade'])
        p.line((rights[i] - 2, y, rights[i], y), fill=art.PAPER['shade'])
    for _ in range(46):
        x, y, length = rnd.randrange(16, w - 22), rnd.randrange(y0 + 5, y1 - 9), rnd.randrange(1, 6)
        p.line((x, y, x + length, y), fill=art.PAPER['spot'])
    for _ in range(9):                                                                  # Torn places.
        x, edge, length = rnd.randrange(14, w - 24), rnd.choice((y0, y1 - 1)), rnd.randrange(3, 9)
        p.line((x, edge, x + length, edge), fill=art.CLEAR)
        p.line((x + 1, edge + (1 if edge == y0 else -1), x + length - 1, edge + (1 if edge == y0 else -1)), fill=art.CLEAR)
    art.outline(paper)
    image.alpha_composite(paper)
    for x in (30, w - 32):
        for y in (20, 60):
            art.rivet(d, x, y, art.BROWN['dark'], art.BROWN['light'])
    stamp = seal_blank()
    image.alpha_composite(stamp, (w // 2 - stamp.width // 2, 66))
    return image


def seal_blank():
    """The wax seal of the kit without the cross: a cross means a close button."""
    image = art.new(26)
    d = ImageDraw.Draw(image)
    d.ellipse((2, 1, 23, 22), fill=art.RED['base'])
    d.rectangle((5, 20, 8, 24), fill=art.RED['base'])
    d.rectangle((16, 19, 20, 23), fill=art.RED['base'])
    d.arc((2, 1, 23, 22), 180, 300, fill=art.RED['light'])
    d.ellipse((6, 5, 19, 18), fill=art.RED['shade'], outline=art.RED['dark'])
    d.polygon(((12, 7), (13, 7), (16, 11), (13, 16), (12, 16), (9, 11)), fill=art.RED['light'])
    return art.outline(image)


def bar_end():
    """Left end of the bar. The right one is the same picture turned over."""
    image = art.new(13, 22)
    d = ImageDraw.Draw(image)
    d.polygon(((1, 11), (9, 2), (11, 2), (11, 19), (9, 19)), fill=art.IRON['dark'])
    d.line((1, 11, 9, 3), fill=art.IRON['base'])
    d.polygon(((5, 11), (9, 7), (9, 15)), fill='#120D12')
    return art.outline(image)


SPRITES = {'Load/LoadBackground': background, 'Load/LoadSign': sign, 'Load/BarEnd': bar_end}


def main():
    pictures = {name: make() for name, make in SPRITES.items()}
    for name, picture in pictures.items():
        path = HERE / 'sprites' / (name + '.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        picture.save(path)
    s = Screen(270, 540)
    s.image = pictures['Load/LoadBackground'].crop((CX - 135, TOP, CX + 135, TOP + 540))
    s.draw(pictures['Load/LoadSign'], 25, 26)
    s.text('ROGUELIKE', 135, 26 + 42, 150, INK, 'mm')
    end = pictures['Load/BarEnd']
    s.bar('Elements/BarLoading', 22, 502, 226, 0.4)
    s.draw(end, 11, 498)
    s.draw(end.transpose(Image.FLIP_LEFT_RIGHT), 246, 498)
    s.render().save(HERE / 'mockup-load.png')


if __name__ == '__main__':
    main()
