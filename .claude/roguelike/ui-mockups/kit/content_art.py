"""Pictures of the second wave of content: weapons, armor, potions, skills, statuses, perks and shots.

Run it to save them right into the game. Add a path of a folder to get a contact sheet there too.
Held weapons have no hands, gloves or sleeves.
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

from kit_art import BROWN, CLEAR, GOLD, IRON, OUTLINE, new, outline, pen
from perk_art import GREEN, HEART, add_plus

GAME = Path(__file__).resolve().parents[4] / 'Assets/Modules/Roguelike/Resources'
FIRE = {'light': '#FFE07A', 'base': '#FF8A26', 'dark': '#E0401F'}
ACID = {'light': '#E4FF7A', 'base': '#A6DB2C', 'dark': '#5E8C1C'}
VENOM = {'light': '#B8F07A', 'base': '#5FB53C', 'dark': '#2F6B34'}
HOLY = {'light': '#FFF8D0', 'base': '#FFDB66', 'dark': '#D9942E'}
DARK = {'light': '#C78BEA', 'base': '#7A3FA8', 'dark': '#432063'}
ICE = {'light': '#E8FAFF', 'base': '#8FD3F2', 'dark': '#3F87C0'}
RUNE = {'light': '#B8F6FF', 'base': '#3FC6E0', 'dark': '#1E7A9C'}
SMOKE = {'light': '#D5D8E2', 'base': '#9AA0B2', 'dark': '#626880'}
STEEL = {'light': '#EEF3FA', 'base': '#AEB9CB', 'dark': '#6F7B92'}
NIGHT = {'light': '#8A86B8', 'base': '#4E4A78', 'dark': '#2C2948'}
BLOOD = {'light': '#FF7A6B', 'base': '#D9302E', 'dark': '#8C1C24'}
BARK = {'light': '#B98A52', 'base': '#85572E', 'dark': '#52331C'}
BONE = {'light': '#FFFBEA', 'base': '#E2D9BC', 'dark': '#A39878'}


def layer(image, draw):
    """A part with its own dark line."""
    part = new(*image.size)
    draw(pen(part))
    outline(part)
    image.paste(part, (0, 0), part)


def ball(d, cx, cy, r, c):
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=c['dark'])
    d.ellipse((cx - r, cy - r, cx + r - 2, cy + r - 2), fill=c['base'])
    k = max(r // 3, 1)
    d.ellipse((cx - r // 2 - k, cy - r // 2 - k, cx - r // 2 + k - 1, cy - r // 2 + k - 1), fill=c['light'])


def star(cx, cy, outer, inner, points=5, turn=-90):
    return [(cx + math.cos(math.radians(turn + i * 180 / points)) * (inner if i % 2 else outer),
             cy + math.sin(math.radians(turn + i * 180 / points)) * (inner if i % 2 else outer)) for i in range(points * 2)]


# ---------- Weapons: one description gives the straight picture for the hand and the slanted icon ----------

def weapon(parts, size, length, icon_length=40):
    """Parts are polygons with colors, x from the middle line and y from the tip down."""
    def render(image, place):
        d = pen(image)
        for points, color in parts:
            d.polygon([place(x, y) for x, y in points], fill=color)
        return outline(image)

    w, h = size
    held = render(new(w, h), lambda x, y: (round(w // 2 + x), round(1 + y)))
    k = icon_length / length
    s = math.sqrt(0.5)

    def slant(x, y):
        # The tip is in the right upper corner. The blade gets wider, or a small icon would show a needle.
        a, b = x * k * 1.35, (y - length / 2) * k
        return round(15.5 + a * s - b * s), round(15.5 + a * s + b * s)

    return held, render(new(32), slant)


def box(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def grip(y0, y1, c=BROWN, half=1):
    return [(box(-half, y0, half, y1), c['base']), (box(-half, y0, -half, y1), c['light'])]


def blade(half, y1, c, tip=5):
    return [([(0, 0), (half, tip), (half, y1), (-half, y1), (-half, tip)], c['base']),
            ([(0, 0), (-half, tip), (-half, y1), (-1, y1), (-1, 2)], c['light']),
            ([(half, tip), (half, y1), (half - 1, y1), (half - 1, tip)], c['dark'])]


def rapier():
    parts = blade(1, 48, STEEL, 8) + [(box(-6, 48, 6, 50), GOLD['base']), (box(-6, 48, 2, 48), GOLD['light']),
             ([(5, 50), (8, 53), (7, 59), (2, 62), (2, 60), (5, 57), (5, 53)], GOLD['dark'])]
    return weapon(parts + grip(51, 61) + [(box(-2, 62, 2, 65), GOLD['base'])], (21, 68), 65)


def shadow_blade():
    parts = [([(1, 0), (5, 9), (4, 38), (-3, 38), (-4, 14)], NIGHT['base']), ([(1, 0), (-4, 14), (-3, 38), (-1, 38), (-1, 14)], NIGHT['light']),
             ([(1, 2), (5, 9), (4, 38), (3, 38), (3, 10)], NIGHT['dark']), (box(0, 14, 0, 34), DARK['light']),
             ([(-8, 36), (-5, 39), (5, 39), (8, 36), (7, 42), (-7, 42)], DARK['base']), ([(-8, 36), (-5, 39), (0, 39), (0, 40), (-7, 41)], DARK['light'])]
    return weapon(parts + grip(43, 52, NIGHT) + [(box(-2, 53, 2, 56), DARK['base'])], (21, 59), 56, 38)


def rune_sword():
    parts = blade(4, 46, STEEL, 6)
    for y in (12, 21, 30, 39):
        parts += [([(0, y - 3), (2, y), (0, y + 3), (-2, y)], RUNE['base']), (box(0, y - 1, 0, y), RUNE['light'])]
    parts += [(box(-8, 46, 8, 49), IRON['shade']), (box(-8, 46, 3, 46), IRON['light']), (box(-1, 46, 1, 49), RUNE['base'])]
    return weapon(parts + grip(50, 60) + [(box(-3, 61, 3, 64), RUNE['dark']), (box(-2, 61, 0, 62), RUNE['light'])], (23, 67), 64)


def scimitar():
    parts = [([(7, 0), (8, 8), (7, 22), (3, 36), (2, 42), (-3, 42), (-4, 32), (-1, 16), (3, 6)], STEEL['base']),
             ([(7, 0), (3, 6), (-1, 16), (-4, 32), (-3, 42), (-1, 42), (-2, 32), (1, 17), (5, 7)], STEEL['light']),
             ([(8, 8), (7, 22), (3, 36), (2, 42), (1, 42), (2, 35), (6, 21)], STEEL['dark']),
             (box(-7, 42, 6, 45), GOLD['base']), (box(-7, 42, 1, 42), GOLD['light'])]
    return weapon(parts + grip(46, 55) + [([(-3, 56), (3, 56), (5, 60), (-2, 60)], GOLD['dark'])], (23, 63), 60)


def guisarme():
    parts = grip(24, 82) + [
        ([(0, 0), (3, 8), (3, 26), (-3, 26), (-3, 8)], STEEL['base']), ([(0, 0), (-3, 8), (-3, 26), (-1, 26), (-1, 6)], STEEL['light']),
        ([(3, 10), (9, 7), (12, 1), (12, 10), (8, 16), (3, 18)], STEEL['base']), ([(12, 1), (12, 10), (8, 16), (3, 18), (3, 16), (8, 13)], STEEL['dark']),
        ([(-3, 13), (-9, 16), (-3, 19)], STEEL['base']), (box(-2, 26, 2, 31), GOLD['base']), (box(-2, 26, -1, 31), GOLD['light'])]
    return weapon(parts, (29, 85), 82, 36)


def mace(metal, gem):
    parts = grip(17, 52) + [
        ([(-3, 0), (3, 0), (8, 5), (8, 13), (3, 18), (-3, 18), (-8, 13), (-8, 5)], metal['base']),
        ([(-3, 0), (0, 0), (0, 18), (-3, 18), (-8, 13), (-8, 5)], metal['light']),
        ([(5, 2), (8, 5), (8, 13), (3, 18), (5, 13)], metal['dark']),
        (box(-10, 7, -8, 11), metal['light']), (box(8, 7, 10, 11), metal['dark']),
        (box(-3, 6, 3, 12), OUTLINE), (box(-2, 7, 2, 11), gem['base']), (box(-2, 7, -1, 8), gem['light']),
        (box(-2, 19, 2, 21), metal['dark']), (box(-2, 53, 2, 56), metal['base'])]
    return weapon(parts, (25, 59), 56, 31)


def wand(wood, metal, gem, wings):
    """Shorter than a staff: a crystal on a stick for one hand."""
    parts = grip(17, 44, wood) + [
        ([(0, 0), (4, 6), (3, 13), (-3, 13), (-4, 6)], gem['base']), ([(0, 0), (-4, 6), (-3, 13), (-1, 13), (-1, 5)], gem['light']),
        ([(4, 6), (3, 13), (1, 13), (2, 6)], gem['dark']),
        (box(-3, 14, 3, 17), metal['base']), (box(-3, 14, 0, 14), metal['light']),
        (box(-2, 28, 2, 30), metal['base']), (box(-2, 45, 2, 48), metal['base']), (box(-2, 45, -1, 48), metal['light'])]
    if wings:
        parts += [([(-3, 16), (-7, 11), (-7, 4), (-5, 9), (-3, 12)], metal['light']), ([(3, 16), (7, 11), (7, 4), (5, 9), (3, 12)], metal['base'])]
    return weapon(parts, (19, 51), 48, 31)


def bomb(d, cx, cy, r, c, up=1):
    ball(d, cx, cy, r, c)
    d.rectangle((cx - 1, cy - r - 2, cx + 1, cy - r), fill=IRON['base'])
    d.line((cx + 1, cy - r - 3, cx + 3, cy - r - 5), fill=BONE['base'])
    d.rectangle((cx + 3, cy - r - 7, cx + 5, cy - r - 5), fill=FIRE['base'])
    d.point((cx + 4, cy - r - 6), fill=FIRE['light'])


def bombs(c, big):
    held = new(34, 44)
    d = pen(held)
    bomb(d, 15, 28, 13, c)
    d.rectangle((3, 27, 27, 29), fill=big['base'])
    d.line((3, 27, 18, 27), fill=big['light'])
    icon = new(32)
    for x, y in ((9, 20), (22, 20), (15, 24)):
        layer(icon, lambda p, x=x, y=y: bomb(p, x, y, 6, c))
    return outline(held), icon


# ---------- Armor and potions ----------

def body(c, trim):
    image = new(32)
    d = pen(image)
    d.polygon([(9, 3), (13, 3), (15, 6), (18, 6), (20, 3), (23, 3), (29, 8), (28, 17), (24, 16), (26, 29), (5, 29), (7, 16), (3, 17), (2, 8)], fill=c['base'])
    d.polygon([(9, 3), (12, 3), (12, 29), (5, 29), (7, 16), (3, 17), (2, 8)], fill=c['light'])
    d.polygon([(23, 3), (29, 8), (28, 17), (24, 16), (26, 29), (21, 29), (21, 6)], fill=c['dark'])
    d.rectangle((7, 17, 24, 18), fill=trim['base'])
    d.line((7, 17, 14, 17), fill=trim['light'])
    return image, d


def bark_mantle():
    image, d = body(VENOM, BARK)
    for x, y in ((8, 7), (14, 11), (21, 9), (10, 23), (17, 24), (23, 22)):
        d.polygon([(x, y - 2), (x + 2, y), (x, y + 3), (x - 2, y)], fill=ACID['base'])
        d.point((x, y), fill=VENOM['dark'])
    d.rectangle((5, 27, 26, 29), fill=BARK['base'])
    return outline(image)


def holy_vestment():
    image, d = body(BONE, GOLD)
    d.rectangle((14, 6, 17, 29), fill=GOLD['base'])
    d.line((14, 6, 14, 29), fill=GOLD['light'])
    d.polygon(star(15.5, 12, 5, 2, 8), fill=HOLY['base'])
    d.rectangle((5, 27, 26, 29), fill=GOLD['base'])
    return outline(image)


def potion(c, mark):
    """The same bottle as the other potions, with another drink and a mark on it."""
    image = Image.open(GAME / 'Items/Roguelike/HealingPotion.png').convert('RGBA')
    d = pen(image)
    for y in range(image.height):
        for x in range(image.width):
            r, g, b, a = image.getpixel((x, y))
            if a and r > g + 60 and r > b + 60 and y > 9:
                tone = 'light' if g > 90 else 'dark' if r < 190 else 'base'
                image.putpixel((x, y), Image.new('RGBA', (1, 1), c[tone]).getpixel((0, 0)))
    if mark == 'sword':
        d.line((10, 12, 10, 19), fill=c['light'])
        d.line((8, 17, 12, 17), fill=c['light'])
    elif mark == 'cross':
        d.rectangle((9, 12, 10, 19), fill=HOLY['base'])
        d.rectangle((7, 14, 12, 15), fill=HOLY['base'])
    else:
        d.polygon([(7, 13), (13, 13), (13, 17), (10, 20), (7, 17)], fill=c['light'])
    return image


def gunpowder():
    """A small keg with a black mark and spilled powder."""
    image = new(32)
    d = pen(image)
    d.polygon([(8, 5), (23, 5), (26, 11), (26, 21), (23, 27), (8, 27), (5, 21), (5, 11)], fill=BARK['base'])
    d.polygon([(8, 5), (12, 5), (10, 11), (10, 21), (12, 27), (8, 27), (5, 21), (5, 11)], fill=BARK['light'])
    d.polygon([(21, 5), (23, 5), (26, 11), (26, 21), (23, 27), (21, 27), (23, 21), (23, 11)], fill=BARK['dark'])
    for y in (8, 22):
        d.rectangle((6, y, 25, y + 2), fill=STEEL['dark'])
        d.line((7, y, 13, y), fill=STEEL['light'])
    ball(d, 15, 16, 4, NIGHT)
    d.line((18, 12, 20, 10), fill=FIRE['base'])
    outline(image)
    layer(image, lambda p: (p.polygon([(17, 29), (21, 24), (24, 24), (29, 29)], fill=NIGHT['dark']), p.line((21, 26, 24, 26), fill=NIGHT['light'])))
    return image


def shard():
    """Three pieces of a crystal, ammo of wands."""
    image = new(32)
    for points in ([(8, 9), (13, 15), (11, 27), (6, 27), (3, 16)], [(24, 11), (29, 18), (26, 28), (21, 28), (19, 18)], [(16, 1), (22, 10), (19, 29), (13, 29), (10, 10)]):
        top, right, down, left, far = points
        layer(image, lambda p, a=top, b=right, c=down, e=left, f=far: (
            p.polygon([a, b, c, e, f], fill=RUNE['base']), p.polygon([a, (a[0], b[1] + 2), e, f], fill=RUNE['light']),
            p.polygon([b, c, (c[0] - 2, c[1]), (a[0] + 2, b[1] + 1)], fill=RUNE['dark'])))
    return image


def return_scroll():
    """A rolled gold scroll with a house mark: it takes the reader home."""
    image = new(32)
    d = pen(image)
    d.rectangle((7, 6, 24, 25), fill=GOLD['base'])
    d.rectangle((7, 6, 10, 25), fill=GOLD['light'])
    d.rectangle((22, 6, 24, 25), fill=GOLD['dark'])
    for y in (4, 24):
        d.rectangle((4, y, 27, y + 3), fill=GOLD['base'])
        d.line((4, y, 27, y), fill=GOLD['light'])
        d.line((4, y + 3, 27, y + 3), fill=GOLD['dark'])
        for x in (3, 26):
            d.rectangle((x, y, x + 2, y + 3), fill=BROWN['base'])
    outline(image)
    d = pen(image)
    d.polygon([(10, 16), (16, 10), (22, 16)], fill=BROWN['dark'])
    d.rectangle((12, 16, 20, 22), fill=BROWN['base'])
    d.rectangle((15, 18, 17, 22), fill=GOLD['light'])
    return image


def identify_scroll():
    """An open scroll with an eye on it: it shows what is hidden."""
    image = new(32)
    d = pen(image)
    d.rectangle((6, 5, 25, 26), fill=BONE['base'])
    d.rectangle((6, 5, 9, 26), fill=BONE['light'])
    d.rectangle((23, 5, 25, 26), fill=BONE['dark'])
    for y in (3, 25):
        d.rectangle((3, y, 28, y + 3), fill=BONE['base'])
        d.line((3, y, 28, y), fill=BONE['light'])
        d.line((3, y + 3, 28, y + 3), fill=BONE['dark'])
        for x in (2, 27):
            d.rectangle((x, y, x + 2, y + 3), fill=BARK['base'])
    outline(image)
    d = pen(image)
    d.polygon([(8, 15), (12, 11), (19, 11), (23, 15), (19, 19), (12, 19)], fill=RUNE['dark'])
    d.polygon([(10, 15), (13, 12), (18, 12), (21, 15), (18, 18), (13, 18)], fill=BONE['light'])
    d.ellipse((13, 12, 18, 18), fill=RUNE['base'])
    d.rectangle((15, 14, 16, 16), fill=NIGHT['dark'])
    d.point((14, 13), fill=BONE['light'])
    d.line((11, 22, 20, 22), fill=BONE['dark'])
    return image


def curse_mark():
    """A small skull in the corner of a cell: the item is cursed. Bright, or it is lost on a dark cell."""
    colors = {'#': '#1C0E2A', 'b': '#A85CE0', 'l': '#DCA4FF', 'd': '#7034A4'}
    rows = ('..#######..', '.#bbbbbbb#.', '#blbbbbbbb#', '#bbbbbbbbd#', '#b##bbb##d#', '#b##bbb##d#',
            '#bbbb#bbbd#', '.#dbbbbbd#.', '..#b#b#b#..', '..#d#d#d#..', '...#.#.#...')
    image = new(11)
    d = pen(image)
    for y, row in enumerate(rows):
        for x, symbol in enumerate(row):
            if symbol in colors:
                d.point((x, y), fill=colors[symbol])
    return image


# ---------- Helmets, boots and rings ----------

LEATHER = {'light': '#C98A4E', 'base': '#99602F', 'dark': '#643A1E'}
PLATE = {'light': IRON['light'], 'base': IRON['base'], 'dark': IRON['shade']}
FOREST = {'light': '#7DB55E', 'base': '#4A8040', 'dark': '#2B5230'}


def helmet(c, rim, is_iron):
    """A dome with a rim. The iron one covers the face and has a crest."""
    image = new(32)
    if is_iron:
        layer(image, lambda d: (d.polygon([(14, 1), (18, 1), (20, 6), (12, 6)], fill=BLOOD['base']), d.line((14, 1, 13, 5), fill=BLOOD['light'])))
    bottom = 29 if is_iron else 23

    def dome(d):
        d.polygon([(4, 17), (6, 10), (11, 5), (20, 5), (25, 10), (27, 17), (27, bottom - 3), (24, bottom), (7, bottom), (4, bottom - 3)], fill=c['base'])
        d.polygon([(4, 17), (6, 10), (11, 5), (14, 5), (10, 11), (8, 18), (8, bottom), (7, bottom), (4, bottom - 3)], fill=c['light'])
        d.polygon([(21, 6), (25, 10), (27, 17), (27, bottom - 3), (24, bottom), (22, bottom), (23, 16)], fill=c['dark'])
        if is_iron:
            d.rectangle((6, 15, 25, 18), fill=OUTLINE)
            d.rectangle((14, 6, 17, 26), fill=rim['base'])
            d.line((14, 6, 14, 26), fill=rim['light'])
            for x in (10, 20):
                for y in (22, 25):
                    d.rectangle((x, y, x + 1, y), fill=OUTLINE)
        else:
            d.line((15, 5, 15, 19), fill=c['dark'])
            d.line((16, 5, 16, 19), fill=c['light'])

    layer(image, dome)
    if not is_iron:
        layer(image, lambda d: (d.rectangle((3, 19, 28, 23), fill=rim['base']), d.line((3, 19, 28, 19), fill=rim['light']), d.line((3, 23, 28, 23), fill=rim['dark'])))
        layer(image, lambda d: (d.rectangle((4, 24, 8, 29), fill=c['base']), d.rectangle((23, 24, 27, 29), fill=c['dark'])))
        for x in (6, 12, 19, 25):
            pen(image).rectangle((x, 21, x + 1, 21), fill=GOLD['light'])
    return image


def wizard_hat():
    image = new(32)
    layer(image, lambda d: (
        d.polygon([(9, 23), (12, 11), (17, 4), (26, 2), (28, 6), (22, 8), (21, 13), (23, 23)], fill=DARK['base']),
        d.polygon([(9, 23), (12, 11), (17, 4), (26, 2), (18, 7), (15, 13), (13, 23)], fill=DARK['light']),
        d.polygon([(20, 13), (21, 13), (23, 23), (20, 23)], fill=DARK['dark'])))
    layer(image, lambda d: (d.ellipse((1, 21, 30, 29), fill=DARK['base']), d.arc((1, 21, 30, 29), 20, 160, fill=DARK['dark'], width=2)))
    layer(image, lambda d: (d.rectangle((9, 19, 23, 23), fill=GOLD['base']), d.line((9, 19, 23, 19), fill=GOLD['light']), d.rectangle((14, 18, 18, 23), fill=RUNE['base']),
                            d.rectangle((15, 19, 16, 21), fill=RUNE['light'])))
    return image


def hunter_hood():
    image = new(32)
    layer(image, lambda d: (
        d.polygon([(15, 1), (23, 6), (27, 15), (27, 23), (30, 29), (1, 29), (4, 23), (4, 15), (8, 6)], fill=FOREST['base']),
        d.polygon([(15, 1), (8, 6), (4, 15), (4, 23), (1, 29), (6, 29), (8, 16), (12, 8)], fill=FOREST['light']),
        d.polygon([(20, 6), (23, 6), (27, 15), (27, 23), (30, 29), (25, 29), (24, 16)], fill=FOREST['dark'])))
    d = pen(image)
    d.polygon([(15, 8), (16, 8), (22, 14), (22, 21), (18, 25), (13, 25), (9, 21), (9, 14)], fill=OUTLINE)
    for x in (11, 18):
        d.rectangle((x, 16, x + 2, 17), fill=FIRE['light'])
    layer(image, lambda p: (p.rectangle((13, 25, 18, 28), fill=GOLD['base']), p.line((13, 25, 18, 25), fill=GOLD['light'])))
    return image


def boots(c, trim, draw=None):
    """A pair, the far one is behind and darker."""
    image = new(32)
    shape = [(0, 0), (9, 0), (9, 13), (17, 17), (17, 23), (0, 23)]
    for x, y, tone in ((12, 2, 'dark'), (3, 5, 'base')):
        place = [(x + px, y + py) for px, py in shape]
        layer(image, lambda d, p=place, x=x, y=y, tone=tone: (
            d.polygon(p, fill=c[tone]), d.rectangle((x, y, x + 2, y + 22), fill=c['base' if tone == 'dark' else 'light']),
            d.rectangle((x, y + 22, x + 17, y + 23), fill=OUTLINE if tone == 'dark' else c['dark']),
            d.rectangle((x - 1, y, x + 10, y + 3), fill=trim['dark' if tone == 'dark' else 'base']),
            None if tone == 'dark' else d.line((x - 1, y, x + 10, y), fill=trim['light'])))
    if draw:
        draw(image)
    return image


def boot_strap(image):
    """A pocket on the side."""
    layer(image, lambda d: (d.rectangle((5, 14, 10, 20), fill=BARK['base']), d.rectangle((5, 14, 10, 16), fill=BARK['light']), d.rectangle((7, 16, 8, 17), fill=GOLD['light'])))


def boot_wing(image):
    layer(image, lambda d: (d.polygon([(7, 21), (4, 14), (6, 15), (7, 10), (10, 14), (13, 12), (12, 19)], fill=BONE['base']), d.line((6, 15, 9, 19), fill=BONE['light'])))


def boot_plates(image):
    d = pen(image)
    for y in (13, 18):
        d.line((3, y, 12, y), fill=PLATE['dark'])
        d.line((3, y + 1, 12, y + 1), fill=PLATE['light'])
    d.line((15, 21, 15, 26), fill=PLATE['dark'])


def ring(metal, gem, draw=None):
    image = new(32)

    def band(d):
        d.ellipse((5, 9, 26, 30), fill=metal['base'])
        d.arc((5, 9, 26, 30), 130, 280, fill=metal['light'], width=2)
        d.arc((5, 9, 26, 30), -20, 110, fill=metal['dark'], width=2)
        d.ellipse((10, 14, 21, 25), fill=CLEAR)

    layer(image, band)
    if draw:
        layer(image, draw)
    else:
        layer(image, lambda d: (d.polygon([(11, 2), (20, 2), (24, 7), (16, 14), (15, 14), (7, 7)], fill=gem['base']),
                                d.polygon([(11, 2), (15, 2), (13, 7), (15, 14), (7, 7)], fill=gem['light']), d.polygon([(19, 7), (24, 7), (16, 14)], fill=gem['dark'])))
    return image


def ring_heart(d):
    d.polygon([(8, 5), (10, 2), (13, 2), (15, 4), (16, 4), (18, 2), (21, 2), (23, 5), (23, 8), (16, 15), (15, 15), (8, 8)], fill=BLOOD['base'])
    d.rectangle((10, 4, 12, 6), fill=BLOOD['light'])
    d.polygon([(23, 6), (23, 8), (16, 15), (16, 12)], fill=BLOOD['dark'])


def ring_clover(d):
    for x, y in ((12, 5), (19, 5), (12, 11), (19, 11)):
        ball(d, x, y, 3, FOREST | {'light': '#A9E07F'})
    d.rectangle((15, 7, 16, 9), fill=GOLD['light'])


def ring_fist(d):
    """A bull head for strength."""
    d.polygon([(6, 1), (9, 5), (22, 5), (25, 1), (25, 7), (21, 9), (18, 15), (13, 15), (10, 9), (6, 7)], fill=STEEL['base'])
    d.polygon([(6, 1), (9, 5), (15, 5), (15, 15), (13, 15), (10, 9), (6, 7)], fill=STEEL['light'])
    for x in (12, 18):
        d.rectangle((x, 8, x + 1, 9), fill=BLOOD['base'])


# ---------- Motifs of icons ----------

def note(d, x, y, c, size=1):
    d.ellipse((x, y + 12 * size, x + 6 * size, y + 17 * size), fill=c['base'])
    d.rectangle((x + 5 * size, y, x + 6 * size + 1, y + 14 * size), fill=c['base'])
    d.polygon([(x + 5 * size, y), (x + 12 * size, y + 4 * size), (x + 12 * size, y + 9 * size), (x + 5 * size, y + 5 * size)], fill=c['dark'])
    d.rectangle((x + 1, y + 13 * size, x + 3, y + 14 * size), fill=c['light'])


def shield(d, c, rim):
    d.polygon([(4, 3), (27, 3), (27, 16), (22, 24), (16, 29), (15, 29), (9, 24), (4, 16)], fill=rim['base'])
    d.polygon([(4, 3), (15, 3), (15, 5), (6, 5), (6, 16), (11, 23), (9, 24), (4, 16)], fill=rim['light'])
    d.polygon([(7, 6), (24, 6), (24, 16), (20, 22), (16, 26), (15, 26), (11, 22), (7, 16)], fill=c['base'])
    d.polygon([(16, 6), (24, 6), (24, 16), (20, 22), (16, 26)], fill=c['dark'])


def skull(d, x, y, c):
    d.ellipse((x, y, x + 17, y + 15), fill=c['base'])
    d.rectangle((x + 4, y + 13, x + 13, y + 19), fill=c['base'])
    d.ellipse((x + 2, y + 1, x + 9, y + 7), fill=c['light'])
    for ex in (x + 3, x + 10):
        d.rectangle((ex, y + 7, ex + 4, y + 11), fill=OUTLINE)
    d.rectangle((x + 8, y + 12, x + 9, y + 13), fill=OUTLINE)
    for tx in (x + 6, x + 9, x + 12):
        d.line((tx, y + 17, tx, y + 19), fill=c['dark'])


def drop(d, cx, top, r, c):
    d.polygon([(cx, top), (cx + r, top + r * 2), (cx - r, top + r * 2)], fill=c['base'])
    d.ellipse((cx - r, top + r, cx + r, top + r * 3), fill=c['base'])
    d.arc((cx - r, top + r, cx + r, top + r * 3), -30, 90, fill=c['dark'], width=2)
    d.rectangle((cx - r + 2, top + r * 2 - 1, cx - r + 3, top + r * 2 + 2), fill=c['light'])


def leaf(d, points, c):
    d.polygon(points, fill=c['base'])
    d.line((points[0], points[len(points) // 2]), fill=c['dark'])


def snow(d, cx, cy, r, c):
    for i in range(6):
        a = math.radians(i * 60 + 30)
        x, y = cx + math.cos(a) * r, cy + math.sin(a) * r
        d.line((cx, cy, x, y), fill=c['base'], width=2)
        for turn in (-0.7, 0.7):
            bx, by = cx + math.cos(a) * r * .6, cy + math.sin(a) * r * .6
            d.line((bx, by, bx + math.cos(a + turn) * r * .35, by + math.sin(a + turn) * r * .35), fill=c['light'])
    d.rectangle((cx - 1, cy - 1, cx + 1, cy + 1), fill=c['light'])


def cloud(d, c, dy=0):
    for x, y, r in ((9, 19, 6), (22, 19, 6), (12, 12, 6), (19, 11, 7), (16, 20, 7)):
        d.ellipse((x - r, y - r + dy, x + r, y + r + dy), fill=c['dark'])
    for x, y, r in ((8, 18, 5), (21, 18, 5), (11, 11, 5), (18, 10, 6), (15, 18, 6)):
        d.ellipse((x - r, y - r + dy, x + r, y + r + dy), fill=c['base'])
    for x, y in ((9, 8), (16, 5), (6, 15)):
        d.rectangle((x, y + dy, x + 3, y + 1 + dy), fill=c['light'])


def dagger(d, c, shift=0):
    d.polygon([(25 + shift, 3), (28 + shift, 6), (15 + shift, 21), (11 + shift, 17)], fill=c['base'])
    d.polygon([(25 + shift, 3), (11 + shift, 17), (13 + shift, 18), (26 + shift, 5)], fill=c['light'])
    d.line((8 + shift, 15, 17 + shift, 24), fill=GOLD['base'], width=3)
    d.line((11 + shift, 21, 5 + shift, 27), fill=BROWN['base'], width=3)


def flame(d, cx, bottom, k=1.0):
    for c, m in (('dark', 1.0), ('base', .72), ('light', .4)):
        q = k * m
        d.polygon([(cx - 8 * q, bottom - 6 * q), (cx - 7 * q, bottom - 13 * q), (cx - 3 * q, bottom - 10 * q), (cx, bottom - 24 * q),
                   (cx + 5 * q, bottom - 13 * q), (cx + 8 * q, bottom - 15 * q), (cx + 9 * q, bottom - 6 * q), (cx + 4 * q, bottom), (cx - 4 * q, bottom)],
                  fill=FIRE[c])


def arrow_down(d, x, y, c):
    d.rectangle((x + 3, y, x + 6, y + 6), fill=c['base'])
    d.polygon([(x, y + 6), (x + 9, y + 6), (x + 5, y + 11), (x + 4, y + 11)], fill=c['base'])
    d.line((x + 3, y, x + 3, y + 6), fill=c['light'])


def arrow_up(d, x, y, c):
    d.rectangle((x + 3, y + 5, x + 6, y + 11), fill=c['base'])
    d.polygon([(x, y + 5), (x + 9, y + 5), (x + 5, y), (x + 4, y)], fill=c['base'])
    d.line((x + 3, y + 5, x + 3, y + 11), fill=c['light'])


def icon(*draws):
    image = new(32)
    for draw in draws:
        layer(image, draw)
    return image


# ---------- Skills ----------

def waves(d, c):
    for i, key in enumerate(('light', 'base', 'dark')):
        d.arc((-6 - i * 5, 5 - i * 4, 14 + i * 5, 26 + i * 4), -50, 50, fill=c[key], width=3)


def heart(d):
    d.ellipse((4, 4, 16, 16), fill=HEART['base'])
    d.ellipse((15, 4, 27, 16), fill=HEART['dark'])
    d.polygon([(4, 11), (27, 11), (16, 27), (15, 27)], fill=HEART['base'])
    d.polygon([(21, 11), (27, 11), (16, 27), (16, 24)], fill=HEART['dark'])
    d.rectangle((7, 7, 10, 8), fill=HEART['light'])


def vine(d):
    d.line([(5, 29), (9, 22), (6, 15), (12, 9), (11, 2)], fill=VENOM['dark'], width=3)
    d.line([(27, 29), (22, 23), (26, 16), (20, 10), (22, 2)], fill=VENOM['base'], width=3)
    for x, y, s in ((8, 18, 1), (11, 7, 1), (24, 19, -1), (21, 7, -1)):
        d.polygon([(x, y), (x + 6 * s, y - 2), (x, y + 4)], fill=ACID['base'])


def boot(d):
    d.polygon([(9, 2), (19, 2), (19, 17), (28, 21), (28, 27), (9, 27)], fill=BROWN['base'])
    d.polygon([(9, 2), (12, 2), (12, 27), (9, 27)], fill=BROWN['light'])
    d.rectangle((9, 27, 28, 29), fill=BROWN['dark'])


def rope(d):
    for y in (9, 14):
        d.line((5, y + 1, 23, y - 1), fill=VENOM['base'], width=3)
        d.line((6, y, 22, y - 2), fill=ACID['base'])
    d.line([(22, 14), (26, 10), (29, 13)], fill=VENOM['dark'], width=2)


def shards(d, c, y=30):
    for x, h, w in ((5, 12, 4), (12, 20, 5), (20, 26, 5), (27, 14, 4)):
        d.polygon([(x - w, y), (x - 1, y - h), (x + w, y)], fill=c['base'])
        d.polygon([(x - w, y), (x - 1, y - h), (x - 1, y)], fill=c['light'])


def thorn(d, x, y):
    d.polygon([(x + 11, y), (x + 5, y + 9), (x, y + 11), (x + 2, y + 6)], fill=BARK['base'])
    d.polygon([(x + 11, y), (x + 2, y + 6), (x + 3, y + 7)], fill=ACID['light'])


def dragon_head(d):
    d.polygon([(1, 14), (7, 6), (1, 1), (11, 4), (17, 8), (23, 9), (23, 13), (14, 14), (19, 18), (18, 21), (9, 20), (6, 27), (1, 27)], fill=BLOOD['base'])
    d.polygon([(7, 6), (1, 1), (11, 4), (17, 8), (22, 9), (10, 9), (3, 15)], fill=BLOOD['light'])
    d.rectangle((11, 9, 13, 10), fill=FIRE['light'])
    d.point((21, 10), fill=OUTLINE)


def flask(d):
    d.polygon([(12, 3), (19, 3), (19, 12), (27, 26), (24, 29), (7, 29), (4, 26), (12, 12)], fill=ICE['base'])
    d.polygon([(10, 18), (21, 18), (25, 26), (23, 28), (8, 28), (6, 26)], fill=ACID['base'])
    d.rectangle((11, 21, 13, 23), fill=ACID['light'])
    d.rectangle((17, 24, 18, 25), fill=ACID['light'])
    d.rectangle((11, 2, 20, 4), fill=BROWN['base'])


def slash(d, x, y):
    d.polygon([(x + 17, y), (x + 14, y + 8), (x + 7, y + 14), (x, y + 17), (x + 8, y + 10), (x + 12, y + 5)], fill=STEEL['base'])
    d.line([(x + 17, y), (x + 12, y + 6), (x + 7, y + 11), (x, y + 17)], fill=STEEL['light'])


def cup(d):
    d.polygon([(7, 11), (24, 11), (22, 19), (18, 22), (18, 26), (22, 29), (9, 29), (13, 26), (13, 22), (9, 19)], fill=GOLD['base'])
    d.polygon([(7, 11), (12, 11), (13, 20), (9, 19)], fill=GOLD['light'])
    d.polygon([(21, 11), (24, 11), (22, 19), (18, 22)], fill=GOLD['dark'])


def portal(d):
    d.ellipse((5, 1, 26, 30), fill=DARK['dark'])
    d.ellipse((7, 3, 24, 28), fill=DARK['base'])
    d.ellipse((10, 6, 21, 25), fill=RUNE['base'])
    d.ellipse((13, 10, 18, 21), fill=RUNE['light'])


def shot_forward(d):
    d.line((14, 9, 26, 9), fill=BONE['base'], width=2)
    d.polygon([(24, 4), (31, 9), (24, 14)], fill=STEEL['base'])
    d.polygon([(10, 5), (15, 9), (10, 13), (14, 13), (18, 9), (14, 5)], fill=BLOOD['base'])


def jump_back(d):
    d.arc((8, 14, 27, 34), 185, 350, fill=GREEN['base'], width=4)
    d.polygon([(2, 21), (15, 21), (8, 30)], fill=GREEN['base'])


SKILLS = {
    'Teleport': lambda: icon(portal, lambda d: d.polygon(star(25, 7, 6, 2, 4), fill=HOLY['light']), lambda d: d.polygon(star(6, 25, 5, 2, 4), fill=HOLY['light'])),
    'RetreatShot': lambda: icon(shot_forward, jump_back),
    'Inspire': lambda: icon(lambda d: note(d, 3, 3, HOLY, 1), lambda d: arrow_up(d, 19, 15, GREEN), lambda d: note(d, 15, 1, HOLY, .6)),
    'Discord': lambda: icon(lambda d: note(d, 1, 4, DARK, 1), lambda d: d.line([(18, 3), (23, 10), (17, 15), (25, 21), (20, 29)], fill=BLOOD['base'], width=3)),
    'StunningChord': lambda: icon(lambda d: waves(d, HOLY), lambda d: d.polygon(star(24, 16, 7, 3), fill=HOLY['base'])),
    'Thorns': lambda: icon(lambda d: thorn(d, 17, 3), lambda d: thorn(d, 4, 9), lambda d: thorn(d, 16, 17)),
    'Barkskin': lambda: icon(lambda d: (shield(d, BARK, VENOM), d.line((12, 8, 11, 20), fill=BARK['light']), d.line((19, 9, 20, 18), fill=BARK['light'])),
                             lambda d: d.polygon([(16, 8), (21, 14), (16, 22), (11, 14)], fill=ACID['base'])),
    'Entangle': lambda: icon(vine),
    'Heal': lambda: icon(heart, lambda d: (d.rectangle((13, 9, 18, 22), fill=HOLY['light']), d.rectangle((9, 13, 22, 18), fill=HOLY['light']))),
    'HolyLight': lambda: icon(lambda d: d.polygon(star(16, 16, 15, 7, 8), fill=HOLY['base']), lambda d: ball(d, 16, 16, 6, HOLY)),
    'Judgement': lambda: icon(lambda d: d.polygon([(10, 1), (22, 1), (28, 29), (4, 29)], fill=HOLY['dark']),
                              lambda d: (d.polygon([(13, 1), (19, 1), (23, 29), (9, 29)], fill=HOLY['base']), d.polygon([(15, 1), (17, 1), (19, 29), (13, 29)], fill=HOLY['light'])),
                              lambda d: d.ellipse((2, 24, 29, 30), fill=HOLY['base'])),
    'PoisonBlade': lambda: icon(lambda d: dagger(d, STEEL), lambda d: drop(d, 23, 15, 4, VENOM)),
    'SmokeBomb': lambda: icon(lambda d: cloud(d, SMOKE), lambda d: bomb(d, 8, 25, 4, NIGHT)),
    'Flurry': lambda: icon(*[lambda d, x=x, y=y: slash(d, x, y) for x, y in ((1, 2), (7, 7), (13, 12))]),
    'FireBomb': lambda: icon(lambda d: flame(d, 16, 30, 1.15), lambda d: bomb(d, 13, 21, 7, NIGHT)),
    'Mutagen': lambda: icon(flask),
    'AcidBomb': lambda: icon(lambda d: d.polygon(star(16, 17, 15, 8, 7), fill=ACID['dark']), lambda d: bomb(d, 15, 19, 8, ACID)),
    'Hex': lambda: icon(lambda d: ball(d, 15, 15, 14, DARK), lambda d: d.polygon([(5, 15), (15, 8), (26, 15), (15, 22)], fill=BONE['base']),
                        lambda d: d.ellipse((12, 10, 19, 20), fill=BLOOD['base'])),
    'LifeDrain': lambda: icon(lambda d: drop(d, 11, 2, 7, BLOOD), lambda d: d.arc((8, 8, 28, 28), 300, 120, fill=DARK['base'], width=3),
                              lambda d: d.polygon([(10, 25), (18, 20), (18, 30)], fill=DARK['light'])),
    'Plague': lambda: icon(lambda d: cloud(d, VENOM, 2), lambda d: skull(d, 7, 7, BONE)),
    'RuneStrike': lambda: icon(lambda d: d.polygon(star(21, 10, 10, 4, 4), fill=RUNE['base']), lambda d: dagger(d, RUNE)),
    'RuneShield': lambda: icon(lambda d: shield(d, RUNE, IRON), lambda d: d.line([(12, 21), (12, 9), (19, 13), (12, 16), (19, 22)], fill=RUNE['light'], width=2)),
    'FrostWave': lambda: icon(lambda d: shards(d, ICE)),
    'DragonBreath': lambda: icon(lambda d: (d.polygon([(14, 15), (31, 13), (31, 31), (12, 28)], fill=FIRE['dark']), d.polygon([(15, 17), (30, 18), (28, 29), (17, 24)], fill=FIRE['base']),
                                            d.polygon([(17, 18), (26, 21), (23, 25)], fill=FIRE['light'])), dragon_head),
}

STATUSES = {
    'Rage': lambda: icon(lambda d: (ball(d, 15, 16, 13, BLOOD), d.polygon([(6, 9), (13, 13), (13, 17), (8, 16)], fill=HOLY['light']), d.polygon([(24, 9), (17, 13), (17, 17), (22, 16)], fill=HOLY['light']),
                                    d.rectangle((9, 21, 21, 25), fill=OUTLINE), d.rectangle((10, 21, 12, 22), fill=BONE['light']), d.rectangle((18, 21, 20, 22), fill=BONE['light']))),
    'Bleeding': lambda: icon(*[lambda d, x=x: d.polygon([(x + 8, 2), (x + 5, 14), (x, 24), (x + 2, 12)], fill=BLOOD['base']) for x in (2, 10, 18)], lambda d: drop(d, 23, 13, 5, BLOOD)),
    'Poison': lambda: icon(lambda d: drop(d, 11, 2, 7, VENOM), lambda d: drop(d, 23, 13, 5, VENOM)),
    'Inspired': lambda: icon(lambda d: note(d, 4, 2, HOLY, 1), lambda d: arrow_up(d, 19, 15, GREEN)),
    'Weakened': lambda: icon(lambda d: dagger(d, STEEL, -2), lambda d: arrow_down(d, 20, 16, BLOOD)),
    'Barkskin': lambda: icon(lambda d: shield(d, BARK, VENOM), lambda d: d.polygon([(16, 8), (21, 14), (16, 22), (11, 14)], fill=ACID['base'])),
    'Entangled': lambda: icon(vine),
    'Hobbled': lambda: icon(boot, rope),
    'Hidden': lambda: icon(lambda d: cloud(d, SMOKE, 1)),
    'Mutated': lambda: icon(flask, lambda d: arrow_up(d, 20, 1, GREEN)),
    'Corroded': lambda: icon(lambda d: shield(d, IRON | {'light': '#D6DCE6', 'dark': IRON['shade']}, STEEL), lambda d: drop(d, 20, 3, 5, ACID), lambda d: drop(d, 11, 12, 4, ACID)),
    'Cursed': lambda: icon(lambda d: skull(d, 7, 6, DARK | {'base': '#B27BD8', 'light': '#DDB5F5'})),
    'RuneShield': lambda: icon(lambda d: shield(d, RUNE, IRON), lambda d: d.line([(12, 21), (12, 9), (19, 13), (12, 16), (19, 22)], fill=RUNE['light'], width=2)),
    'Frozen': lambda: icon(lambda d: snow(d, 15, 15, 14, ICE)),
}


def horn(d):
    d.polygon([(4, 5), (12, 20), (26, 28), (28, 18), (18, 14), (9, 2)], fill=BONE['base'])
    d.polygon([(4, 5), (12, 20), (26, 28), (24, 24), (14, 17), (7, 4)], fill=BONE['dark'])


PERKS = {
    'Veteran': lambda: icon(lambda d: (shield(d, BLOOD, GOLD)), lambda d: d.polygon(star(15.5, 14, 8, 3), fill=HOLY['base'])),
    'ArcaneFocus': lambda: icon(lambda d: d.polygon([(6, 29), (26, 29), (22, 22), (10, 22)], fill=BROWN['base']), lambda d: ball(d, 16, 13, 12, RUNE)),
    'Showman': lambda: icon(lambda d: (d.ellipse((3, 13, 19, 29), fill=BROWN['base']), d.ellipse((9, 8, 20, 20), fill=BROWN['light']), d.line((16, 14, 28, 2), fill=BROWN['dark'], width=4),
                                       d.ellipse((9, 17, 13, 21), fill=OUTLINE), d.line((10, 20, 27, 3), fill=HOLY['light'])), lambda d: d.polygon(star(24, 22, 6, 2, 4), fill=HOLY['base'])),
    'WildVigor': lambda: add_plus(icon(lambda d: (d.polygon([(4, 27), (4, 13), (13, 4), (27, 3), (26, 16), (17, 26)], fill=GREEN['base']), d.polygon([(4, 27), (4, 13), (13, 4), (27, 3)], fill=GREEN['light']),
                                                  d.line((4, 27, 24, 6), fill=GREEN['dark'], width=2))), 19, 18),
    'Faith': lambda: icon(lambda d: d.polygon(star(15.5, 10, 11, 5, 8), fill=HOLY['light']), cup),
    'PreciseBlow': lambda: icon(lambda d: (d.ellipse((2, 2, 29, 29), fill=BLOOD['base']), d.ellipse((6, 6, 25, 25), fill=BONE['base']), d.ellipse((10, 10, 21, 21), fill=BLOOD['base'])), lambda d: dagger(d, STEEL, -2)),
    'Concoctions': lambda: icon(*[lambda d, x=x, c=c: (d.rectangle((x + 2, 6, x + 5, 12), fill=ICE['base']), d.rectangle((x + 1, 4, x + 6, 6), fill=BROWN['base']), d.rectangle((x, 12, x + 7, 27), fill=c['base']),
                                       d.rectangle((x + 1, 14, x + 2, 22), fill=c['light'])) for x, c in ((2, BLOOD), (12, ACID), (22, RUNE))]),
    'DarkPact': lambda: icon(lambda d: d.polygon([(4, 3), (27, 3), (27, 27), (4, 27)], fill=BONE['base']), lambda d: skull(d, 7, 3, DARK | {'base': '#B27BD8'}), lambda d: drop(d, 25, 15, 4, BLOOD)),
    'RuneArmor': lambda: icon(lambda d: (d.polygon([(4, 5), (11, 3), (20, 3), (27, 5), (25, 14), (24, 28), (7, 28), (6, 14)], fill=IRON['base']), d.polygon([(4, 5), (11, 3), (13, 28), (7, 28), (6, 14)], fill=IRON['light'])),
                              lambda d: d.polygon([(16, 7), (21, 15), (16, 23), (11, 15)], fill=RUNE['base'])),
    'Recklessness': lambda: icon(lambda d: d.polygon([(27, 2), (29, 5), (9, 26), (5, 27), (6, 22)], fill=BLOOD['base']), lambda d: d.polygon([(4, 2), (2, 5), (22, 26), (26, 27), (25, 22)], fill=STEEL['base'])),
    'KeenEye': lambda: icon(lambda d: d.polygon([(1, 16), (9, 8), (22, 8), (30, 16), (22, 24), (9, 24)], fill=BONE['light']), lambda d: ball(d, 16, 16, 7, FIRE), lambda d: d.rectangle((15, 12, 16, 20), fill=OUTLINE)),
    'HeavyTread': lambda: icon(lambda d: (d.polygon([(8, 2), (19, 2), (19, 17), (28, 21), (28, 28), (7, 28)], fill=IRON['base']), d.polygon([(8, 2), (12, 2), (11, 28), (7, 28)], fill=IRON['light']),
                                          d.rectangle((7, 25, 28, 28), fill=IRON['dark']), d.rectangle((8, 8, 19, 10), fill=GOLD['base']))),
    'GnomeBlood': lambda: icon(lambda d: (d.polygon([(16, 1), (28, 13), (16, 30), (4, 13)], fill=DARK['base']), d.polygon([(16, 1), (4, 13), (16, 30)], fill=DARK['light'])), lambda d: d.polygon(star(16, 14, 6, 2, 4), fill=HOLY['light'])),
    'GoblinBlood': lambda: icon(lambda d: (d.polygon([(1, 8), (11, 12), (20, 12), (30, 8), (24, 20), (20, 27), (11, 27), (7, 20)], fill=VENOM['base']), d.polygon([(1, 8), (11, 12), (7, 20)], fill=VENOM['light']),
                                           d.rectangle((10, 16, 13, 18), fill=HOLY['base']), d.rectangle((18, 16, 21, 18), fill=HOLY['base']), d.rectangle((12, 22, 19, 23), fill=OUTLINE))),
    'OrcBlood': lambda: icon(horn, lambda d: d.rectangle((17, 13, 21, 25), fill=GOLD['base'])),
    'ElfBlood': lambda: icon(lambda d: leaf(d, [(5, 28), (5, 15), (13, 5), (28, 2), (26, 15), (17, 25)], RUNE), lambda d: d.polygon(star(22, 23, 7, 2, 4), fill=HOLY['light'])),
    'TenguBlood': lambda: icon(lambda d: (d.polygon([(5, 29), (6, 17), (14, 6), (27, 2), (26, 13), (18, 23), (9, 26)], fill=NIGHT['base']), d.polygon([(6, 17), (14, 6), (27, 2), (9, 24)], fill=NIGHT['light']),
                                          d.line((4, 30, 24, 6), fill=BONE['base']), d.line((20, 20, 17, 17), fill=NIGHT['dark']))),
    'DwarfBlood': lambda: icon(lambda d: (d.polygon([(1, 8), (9, 6), (29, 6), (29, 13), (21, 17), (21, 21), (26, 24), (26, 28), (6, 28), (6, 24), (11, 21), (11, 16), (5, 13)], fill=IRON['base']),
                                          d.polygon([(1, 8), (9, 6), (29, 6), (29, 8), (4, 9)], fill=IRON['light']),
                                          d.polygon([(21, 17), (21, 21), (26, 24), (26, 28), (19, 28), (17, 21), (17, 17)], fill=IRON['shade'])),
                               lambda d: d.rectangle((12, 9, 23, 12), fill=GOLD['base'])),
    'DragonBlood': lambda: icon(*[lambda d, x=x, y=y: (d.polygon([(x, y), (x + 5, y - 3), (x + 10, y), (x + 10, y + 7), (x + 5, y + 12), (x, y + 7)], fill=BLOOD['base']),
                                       d.polygon([(x, y), (x + 5, y - 3), (x + 5, y + 12), (x, y + 7)], fill=BLOOD['light'])) for x, y in ((1, 17), (19, 17), (10, 15), (5, 7), (15, 7), (10, 4))]),
}


def shot(size, draw):
    image = new(size)
    draw(pen(image))
    return outline(image)


SHOTS = {
    'BombShot': lambda: shot(20, lambda d: bomb(d, 9, 12, 6, NIGHT)),
    'AcidShot': lambda: shot(20, lambda d: bomb(d, 9, 12, 6, ACID)),
    'ThornShot': lambda: shot(14, lambda d: thorn(d, 1, 1)),
    'HolyShot': lambda: shot(18, lambda d: (d.polygon(star(8.5, 8.5, 8, 3, 4), fill=HOLY['base']), d.ellipse((6, 6, 11, 11), fill=HOLY['light']))),
    'DarkShot': lambda: shot(16, lambda d: ball(d, 7, 7, 6, DARK)),
    'NoteShot': lambda: shot(18, lambda d: note(d, 3, 1, HOLY, .85)),
}


def main():
    made = {}

    def save(folder, name, image):
        path = GAME / folder / 'Roguelike' / (name + '.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        image.save(path)
        made[folder + '/' + name] = image

    big, small = {'light': GOLD['light'], 'base': GOLD['base']}, {'light': IRON['light'], 'base': IRON['shade']}
    for name, make in {
        'Rapier': rapier, 'ShadowBlade': shadow_blade, 'RuneSword': rune_sword, 'Scimitar': scimitar, 'Guisarme': guisarme,
        'Mace': lambda: mace(IRON | {'dark': IRON['shade']}, BLOOD), 'HolyMace': lambda: mace(GOLD, RUNE),
        'Bombs': lambda: bombs(NIGHT, small), 'MasterBombs': lambda: bombs(BLOOD, big),
        'Wand': lambda: wand(BROWN, IRON | {'dark': IRON['shade']}, RUNE, False), 'BattleWand': lambda: wand(NIGHT, GOLD, DARK, True),
    }.items():
        held, picture = make()
        save('Items', name + 'Hand', held)
        save('Items', name, picture)
    save('Items', 'BarkMantle', bark_mantle())
    save('Items', 'HolyVestment', holy_vestment())
    save('Items', 'Gunpowder', gunpowder())
    save('Items', 'Shard', shard())
    save('Items', 'IdentifyScroll', identify_scroll())
    save('Items', 'ReturnScroll', return_scroll())
    save('Items', 'LeatherCap', helmet(LEATHER, BARK, False))
    save('Items', 'WizardHat', wizard_hat())
    save('Items', 'HunterHood', hunter_hood())
    save('Items', 'IronHelm', helmet(PLATE, GOLD, True))
    save('Items', 'LeatherBoots', boots(LEATHER, BARK))
    save('Items', 'TravelBoots', boots(BARK, FOREST, boot_strap))
    save('Items', 'SwiftBoots', boots(RUNE, GOLD, boot_wing))
    save('Items', 'IronBoots', boots(PLATE, GOLD, boot_plates))
    save('Items', 'VitalityRing', ring(PLATE, BLOOD, ring_heart))
    save('Items', 'MightRing', ring(LEATHER, STEEL, ring_fist))
    save('Items', 'FortuneRing', ring(GOLD, FOREST, ring_clover))
    save('Items', 'RenewalRing', ring(GOLD, RUNE))
    save('Icons', 'Curse', curse_mark())
    save('Items', 'AimPotion', potion(GOLD, 'sword'))
    save('Items', 'BarkPotion', potion(VENOM, 'shield'))
    save('Items', 'HolyWater', potion(ICE, 'cross'))
    for folder, icons in (('Skills', SKILLS), ('Statuses', STATUSES), ('Perks', PERKS), ('Effects', SHOTS)):
        for name, make in icons.items():
            save(folder, name, make())

    if len(sys.argv) > 1:
        step, columns = 145, 11
        sheet = Image.new('RGB', (columns * step, (len(made) + columns - 1) // columns * step), '#2B2D3B')
        d = ImageDraw.Draw(sheet)
        for i, (name, image) in enumerate(made.items()):
            k = max(1, min(4, 128 // max(image.size)))
            image = image.resize((image.width * k, image.height * k), 0)
            x, y = i % columns * step, i // columns * step
            sheet.paste(image, (x, y), image)
            d.text((x, y + 131), name, fill='white')
        sheet.save(Path(sys.argv[1]) / 'content_sheet.png')


if __name__ == '__main__':
    main()
