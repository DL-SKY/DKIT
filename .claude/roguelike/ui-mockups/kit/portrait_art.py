"""Portraits of mercenaries, 44x44. Run it to save them right into the game.

A portrait belongs to a race and a sex, never to a class: clothes are plain and there are no weapons.
The background is transparent, a dark cell of the window is seen behind the bust.
"""
from pathlib import Path

from kit_art import GOLD, OUTLINE, new, outline, pen

GAME = Path(__file__).resolve().parents[4] / 'Assets/Modules/Roguelike/Resources'
SIZE = 44
LAST = SIZE - 1

PALE = {'light': '#FFDDB8', 'base': '#EDB98D', 'shade': '#CC8C66', 'dark': '#96583F', 'lips': '#B9614F'}
TAN = {'light': '#E9B27F', 'base': '#CE8F5C', 'shade': '#A66B42', 'dark': '#74452B', 'lips': '#94483A'}
DEEP = {'light': '#B07A50', 'base': '#8E5A38', 'shade': '#6C4029', 'dark': '#48291C', 'lips': '#6E2F2B'}

GINGER = {'light': '#F0924A', 'base': '#CB6226', 'dark': '#8A3A18'}
STRAW = {'light': '#FBE394', 'base': '#E0B552', 'dark': '#A5772F'}
SILVER = {'light': '#E8EBF0', 'base': '#B4BAC6', 'dark': '#7A8192'}
RAVEN = {'light': '#6A6C8C', 'base': '#40415A', 'dark': '#2A2A3C'}

TEAL = {'light': '#5FB3AC', 'base': '#35807F', 'dark': '#1F5357'}
WINE = {'light': '#C65560', 'base': '#93303F', 'dark': '#5C1C2B'}
LINEN = {'light': '#EADBBB', 'base': '#C6B08A', 'dark': '#8E7858'}
LEATHER = {'light': '#A8703F', 'base': '#7D4D2A', 'dark': '#50301C'}
VIOLET = {'light': '#9C7BD0', 'base': '#6B4C9E', 'dark': '#433068'}
MOSS = {'light': '#9DB35C', 'base': '#6C823A', 'dark': '#435325'}
FUR = {'light': '#D9C3A2', 'base': '#A98D6B', 'dark': '#735B43'}


def both(d, points, left, right=None):
    """The same shape on both sides, the light comes from the left."""
    d.polygon(points, fill=left)
    d.polygon([(LAST - x, y) for x, y in points], fill=right or left)


def layer(image, draw):
    """A part with its own dark line, so that it does not melt into the part under it."""
    part = new(SIZE)
    draw(pen(part))
    outline(part)
    image.paste(part, (0, 0), part)


def shoulders(image, cloth, top=32, half=19):
    x = 21 - half

    def draw(d):
        d.polygon([(x, LAST), (x, top + 6), (x + 4, top + 2), (15, top), (28, top), (LAST - x - 4, top + 2),
                   (LAST - x, top + 6), (LAST - x, LAST)], fill=cloth['base'])
        d.polygon([(x, LAST), (x, top + 6), (x + 4, top + 2), (15, top), (15, top + 1), (x + 5, top + 4),
                   (x + 2, top + 8), (x + 2, LAST)], fill=cloth['light'])
        d.polygon([(LAST - x - 5, LAST), (LAST - x - 4, top + 5), (LAST - x, top + 6), (LAST - x, LAST)], fill=cloth['dark'])

    layer(image, draw)


def neck(image, skin, half):
    def draw(d):
        d.rectangle((22 - half, 25, 21 + half, 34), fill=skin['shade'])
        d.rectangle((22 - half, 31, 21, 34), fill=skin['base'])
        d.rectangle((22 - half, 27, 21 + half, 30), fill=skin['dark'])

    layer(image, draw)


def head(image, skin, wide, ears=True):
    """Square jaw for a man, a narrow chin for a woman."""
    def draw(d):
        if ears:
            both(d, [(11, 18), (13, 17), (13, 23), (12, 23), (11, 21)], skin['base'], skin['shade'])
        if wide:
            d.polygon([(13, 10), (30, 10), (30, 22), (29, 26), (26, 29), (17, 29), (14, 26), (13, 22)], fill=skin['base'])
            d.polygon([(30, 12), (30, 22), (29, 26), (26, 29), (25, 27), (28, 22), (28, 12)], fill=skin['shade'])
        else:
            d.polygon([(13, 10), (30, 10), (30, 21), (28, 25), (24, 29), (19, 29), (15, 25), (13, 21)], fill=skin['base'])
            d.polygon([(30, 12), (30, 21), (28, 25), (24, 29), (24, 27), (28, 21), (28, 12)], fill=skin['shade'])
        d.rectangle((16, 12, 22, 13), fill=skin['light'])
        d.rectangle((15, 21, 17, 22), fill=skin['light'])

    layer(image, draw)


def eyes(d, iris, brow, y=19, lashes=False, count=2):
    for x in (16, 25)[:count]:
        d.rectangle((x, y, x + 2, y + 1), fill='#F6EFE2')
        d.point((x + 1, y), fill=iris)
        d.point((x + 1, y + 1), fill=OUTLINE)
        d.line((x, y - 1, x + 2, y - 1), fill=OUTLINE)
        if lashes:
            d.point((x - 1 if x < 22 else x + 3, y - 1), fill=OUTLINE)
        if brow:
            d.line((x - 1, y - 3, x + 3, y - 3), fill=brow)


def nose(d, skin, wide):
    d.line((21, 19, 21, 22), fill=skin['light'])
    d.line((22, 20, 22, 22), fill=skin['shade'])
    d.line((20 if wide else 21, 23, 23 if wide else 22, 23), fill=skin['dark'])


def mouth(d, color, lower=None, y=26):
    d.line((20, y, 23, y), fill=color)
    if lower:
        d.line((21, y + 1, 22, y + 1), fill=lower)


def male_1():
    """Bald, with a huge ginger beard and a fur collar."""
    image = new(SIZE)
    shoulders(image, LEATHER, 31, 20)
    neck(image, PALE, 6)

    def fur(d):
        d.polygon([(4, 36), (10, 31), (33, 31), (39, 36), (36, 40), (22, 42), (7, 40)], fill=FUR['base'])
        for x in range(6, 38, 4):
            d.line((x, 35, x + 1, 39), fill=FUR['dark'])
            d.line((x + 2, 33, x + 2, 36), fill=FUR['light'])

    layer(image, fur)

    def skull(d):
        both(d, [(11, 18), (13, 17), (13, 23), (12, 23), (11, 21)], PALE['base'], PALE['shade'])
        d.polygon([(13, 24), (13, 13), (15, 8), (19, 5), (24, 5), (28, 8), (30, 13), (30, 24)], fill=PALE['base'])
        d.polygon([(27, 8), (28, 8), (30, 13), (30, 24), (28, 24), (28, 13)], fill=PALE['shade'])
        d.rectangle((17, 8, 21, 9), fill='#FFF0DA')
        d.rectangle((16, 10, 17, 11), fill=PALE['light'])

    layer(image, skull)

    def beard(d):
        d.polygon([(12, 20), (14, 23), (18, 25), (25, 25), (29, 23), (31, 20), (32, 28), (29, 35), (24, 39), (19, 39),
                   (14, 35), (11, 28)], fill=GINGER['base'])
        d.polygon([(29, 24), (31, 20), (32, 28), (29, 35), (24, 39), (22, 39), (27, 33)], fill=GINGER['dark'])
        for x0, y0, x1, y1 in ((14, 25, 15, 32), (18, 31, 18, 36), (12, 22, 12, 27)):
            d.line((x0, y0, x1, y1), fill=GINGER['light'])
        for x0, y0, x1, y1 in ((16, 31, 17, 35), (21, 32, 21, 37), (25, 31, 24, 35)):
            d.line((x0, y0, x1, y1), fill=GINGER['dark'])

    layer(image, beard)
    d = pen(image)
    eyes(d, '#4C8FC0', GINGER['base'], y=18)
    nose(d, PALE, True)
    both(d, [(21, 24), (18, 24), (14, 28), (18, 28), (21, 26)], GINGER['light'], GINGER['base'])
    d.line((20, 28, 23, 28), fill='#6B2A22')
    return image


def male_2():
    """Dark skin, short curls, a red headband."""
    image = new(SIZE)
    shoulders(image, LINEN)
    neck(image, DEEP, 6)
    layer(image, lambda d: d.polygon([(15, 32), (28, 32), (22, 39), (21, 39)], fill=DEEP['base']))
    head(image, DEEP, True)

    def hair(d):
        for x, y in ((14, 7), (18, 4), (22, 3), (26, 4), (29, 7)):
            d.ellipse((x - 3, y - 2, x + 3, y + 5), fill=RAVEN['base'])
        d.rectangle((12, 8, 31, 11), fill=RAVEN['base'])
        d.rectangle((28, 8, 31, 12), fill=RAVEN['dark'])
        for x, y in ((13, 7), (17, 4), (21, 3), (24, 6), (18, 8)):
            d.line((x, y, x + 1, y), fill=RAVEN['light'])

    layer(image, hair)

    def band(d):
        d.rectangle((12, 11, 31, 14), fill=WINE['base'])
        d.line((12, 11, 24, 11), fill=WINE['light'])
        d.rectangle((28, 11, 31, 14), fill=WINE['dark'])
        d.polygon([(32, 12), (36, 16), (35, 22), (33, 17)], fill=WINE['base'])

    layer(image, band)
    d = pen(image)
    # A short beard along the jaw.
    both(d, [(13, 23), (14, 23), (18, 27), (21, 27), (21, 29), (17, 29), (14, 26)], RAVEN['dark'])
    eyes(d, '#5A3418', RAVEN['dark'])
    nose(d, DEEP, True)
    mouth(d, DEEP['lips'], y=25)
    return image


def male_3():
    """Old, with long silver hair, a moustache and a patch on the eye."""
    image = new(SIZE)
    layer(image, lambda d: d.polygon([(9, 12), (14, 5), (29, 5), (34, 12), (35, 34), (30, 37), (13, 37), (8, 34)], fill=SILVER['dark']))
    shoulders(image, TEAL)
    neck(image, TAN, 6)
    layer(image, lambda d: both(d, [(12, 31), (21, 37), (21, 41), (10, 35)], TEAL['light'], TEAL['dark']))
    head(image, TAN, True, ears=False)

    def hair(d):
        d.polygon([(9, 14), (12, 7), (18, 3), (26, 3), (31, 7), (34, 14), (34, 33), (31, 35), (30, 16), (27, 10), (22, 8),
                   (17, 10), (13, 16), (12, 35), (9, 33)], fill=SILVER['base'])
        d.polygon([(31, 7), (34, 14), (34, 33), (32, 35), (32, 16)], fill=SILVER['dark'])
        d.line((14, 7, 20, 4), fill=SILVER['light'])
        d.line((10, 14, 10, 30), fill=SILVER['light'])
        d.line((15, 9, 19, 6), fill=SILVER['light'])
        d.line((22, 4, 22, 7), fill=SILVER['dark'])

    layer(image, hair)
    d = pen(image)
    d.line((18, 13, 22, 13), fill=TAN['shade'])
    d.line((15, 22, 16, 23), fill=TAN['shade'])
    eyes(d, '#4F7F57', SILVER['base'], count=1)
    d.line((14, 14, 30, 20), fill=OUTLINE)
    d.rectangle((24, 17, 28, 21), fill=OUTLINE)
    d.line((25, 18, 26, 18), fill='#5A4650')
    nose(d, TAN, True)
    both(d, [(21, 24), (18, 24), (15, 27), (15, 30), (18, 26), (21, 26)], SILVER['light'], SILVER['base'])
    mouth(d, TAN['dark'], y=27)
    return image


def female_1():
    """Two ginger braids and freckles."""
    image = new(SIZE)
    layer(image, lambda d: d.polygon([(11, 10), (16, 4), (27, 4), (32, 10), (33, 24), (10, 24)], fill=GINGER['dark']))
    shoulders(image, MOSS, 33, 17)
    neck(image, PALE, 4)
    layer(image, lambda d: d.polygon([(16, 33), (27, 33), (24, 37), (19, 37)], fill=PALE['base']))
    head(image, PALE, False, ears=False)

    def hair(d):
        d.polygon([(10, 20), (10, 11), (15, 4), (21, 2), (28, 4), (33, 11), (33, 20), (30, 22), (29, 14), (22, 7), (21, 7),
                   (14, 14), (13, 22)], fill=GINGER['base'])
        d.polygon([(28, 4), (33, 11), (33, 20), (31, 21), (31, 13), (26, 7)], fill=GINGER['dark'])
        d.line((12, 11, 16, 6), fill=GINGER['light'])
        d.line((15, 9, 19, 5), fill=GINGER['light'])
        d.line((21, 2, 21, 6), fill=GINGER['dark'])

    layer(image, hair)

    def braid(x, light, base, dark):
        def draw(d):
            for i, y in enumerate((21, 25, 29, 33)):
                d.ellipse((x - 3 + i % 2, y, x + 2 + i % 2, y + 4), fill=base)
                d.line((x - 2 + i % 2, y + 3, x + 1 + i % 2, y + 4), fill=dark)
                d.line((x - 1 + i % 2, y + 1, x + i % 2, y + 1), fill=light)
            d.rectangle((x - 2, 37, x + 2, 38), fill=TEAL['base'])
            d.polygon([(x - 2, 39), (x + 2, 39), (x, 42)], fill=base)

        layer(image, draw)

    braid(10, GINGER['light'], GINGER['base'], GINGER['dark'])
    braid(33, GINGER['base'], GINGER['dark'], '#5E2410')
    d = pen(image)
    eyes(d, '#4E9A55', GINGER['dark'], lashes=True)
    nose(d, PALE, False)
    for x, y in ((16, 22), (18, 23), (16, 24), (25, 22), (27, 23), (25, 24)):
        d.point((x, y), fill=PALE['shade'])
    mouth(d, PALE['lips'], PALE['lips'])
    return image


def female_2():
    """Dark skin, a high bun and golden earrings."""
    image = new(SIZE)

    def bun(d):
        d.ellipse((15, 0, 28, 10), fill=RAVEN['base'])
        d.line((18, 2, 22, 1), fill=RAVEN['light'])
        d.line((17, 4, 18, 3), fill=RAVEN['light'])
        d.line((26, 4, 27, 7), fill=RAVEN['dark'])

    layer(image, bun)
    shoulders(image, VIOLET, 33, 17)
    neck(image, DEEP, 4)
    layer(image, lambda d: d.polygon([(14, 33), (29, 33), (25, 38), (18, 38)], fill=DEEP['base']))
    head(image, DEEP, False)

    def hair(d):
        d.polygon([(12, 18), (12, 12), (16, 8), (27, 8), (31, 12), (31, 18), (29, 14), (25, 12), (18, 12), (14, 14)], fill=RAVEN['base'])
        d.line((15, 10, 20, 9), fill=RAVEN['light'])
        d.rectangle((16, 7, 27, 8), fill=GOLD['base'])
        d.line((16, 7, 21, 7), fill=GOLD['light'])

    layer(image, hair)

    def gold(d):
        for x in (11, 32):
            d.rectangle((x - 1, 24, x + 1, 27), fill=GOLD['base'])
            d.point((x - 1, 24), fill=GOLD['light'])
        d.line((16, 34, 21, 37), fill=GOLD['base'])
        d.line((22, 37, 27, 34), fill=GOLD['dark'])

    layer(image, gold)
    d = pen(image)
    eyes(d, '#B07A2C', RAVEN['dark'], lashes=True)
    nose(d, DEEP, False)
    mouth(d, '#B04A48', '#C9625A')
    return image


def female_3():
    """Short straw hair combed to one side, a scar and a red scarf."""
    image = new(SIZE)
    layer(image, lambda d: d.polygon([(10, 12), (15, 5), (28, 5), (33, 12), (34, 27), (29, 29), (14, 29), (9, 27)], fill=STRAW['dark']))
    shoulders(image, LEATHER, 33, 18)
    neck(image, TAN, 4)
    head(image, TAN, False, ears=False)

    def scarf(d):
        d.polygon([(11, 32), (15, 30), (28, 30), (32, 32), (33, 36), (28, 39), (15, 39), (10, 36)], fill=WINE['base'])
        d.line((12, 33, 20, 35), fill=WINE['light'])
        d.line((13, 36, 24, 38), fill=WINE['dark'])
        d.line((21, 35, 30, 33), fill=WINE['dark'])
        d.polygon([(26, 37), (31, 36), (32, 43), (27, 43)], fill=WINE['base'])
        d.line((31, 37, 32, 43), fill=WINE['dark'])

    layer(image, scarf)

    def hair(d):
        d.polygon([(9, 26), (9, 12), (14, 5), (21, 3), (29, 5), (34, 12), (34, 26), (31, 28), (30, 16), (27, 9), (24, 12),
                   (18, 15), (14, 16), (13, 28)], fill=STRAW['base'])
        d.polygon([(29, 5), (34, 12), (34, 26), (32, 27), (32, 14), (27, 7)], fill=STRAW['dark'])
        d.line((11, 13, 16, 7), fill=STRAW['light'])
        d.line((15, 12, 22, 6), fill=STRAW['light'])
        d.line((11, 15, 11, 25), fill=STRAW['light'])
        d.line((18, 13, 25, 8), fill=STRAW['dark'])

    layer(image, hair)
    d = pen(image)
    eyes(d, '#4C8FC0', STRAW['dark'], lashes=True)
    nose(d, TAN, False)
    mouth(d, TAN['lips'], TAN['lips'])
    d.line((27, 22, 25, 26), fill='#F7D3B0')
    return image


PORTRAITS = {
    'Male_1': male_1,
    'Male_2': male_2,
    'Male_3': male_3,
    'Female_1': female_1,
    'Female_2': female_2,
    'Female_3': female_3,
}


def main():
    folder = GAME / 'Portraits/Roguelike/Human'
    folder.mkdir(parents=True, exist_ok=True)
    for name, make in PORTRAITS.items():
        make().save(folder / (name + '.png'))


if __name__ == '__main__':
    main()
