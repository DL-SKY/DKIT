"""Icons of the perks for the window of a new level. Run it to save them right into the game."""
from pathlib import Path

from PIL import Image

from kit_art import BROWN, GOLD, IRON, OUTLINE, new, outline, pen

GAME = Path(__file__).resolve().parents[4] / 'Assets/Modules/Roguelike/Resources'
GREEN = {'light': '#9BE05A', 'base': '#5DB03A', 'dark': '#34752A'}
HEART = {'light': '#FF8A7A', 'base': '#E23B35', 'dark': '#9E2226'}
SAND = '#F2CF7A'


def fill_heart(image, cx, top, half):
    """Two circles and a corner under them, darker on the right."""
    d = pen(image)
    r = half // 2
    middle = top + r

    def shape(color, x0, x1):
        layer = new(*image.size)
        p = pen(layer)
        p.ellipse((cx - half, top, cx - 1, top + 2 * r), fill=color)
        p.ellipse((cx, top, cx + half - 1, top + 2 * r), fill=color)
        p.polygon([(cx - half, middle + 1), (cx + half - 1, middle + 1), (cx, top + 2 * half - 2), (cx - 1, top + 2 * half - 2)], fill=color)
        part = layer.crop((x0, 0, x1, image.height))
        image.paste(part, (x0, 0), part)

    shape(HEART['dark'], 0, image.width)
    # The same heart moved to the left leaves a dark edge on the right.
    base = new(*image.size)
    p = pen(base)
    p.ellipse((cx - half, top, cx - 1, top + 2 * r), fill=HEART['base'])
    p.ellipse((cx, top, cx + half - 4, top + 2 * r - 2), fill=HEART['base'])
    p.polygon([(cx - half, middle + 1), (cx + half - 4, middle + 1), (cx - 1, top + 2 * half - 5)], fill=HEART['base'])
    image.paste(base, (0, 0), base)
    d.rectangle((cx - half + 4, top + 3, cx - half + 7, top + 4), fill=HEART['light'])
    d.rectangle((cx - half + 3, top + 5, cx - half + 4, top + 8), fill=HEART['light'])


def add_plus(image, x, y):
    """Green plus 12x12 with its own dark line."""
    layer = new(*image.size)
    d = pen(layer)
    d.rectangle((x + 4, y + 1, x + 7, y + 10), fill=GREEN['base'])
    d.rectangle((x + 1, y + 4, x + 10, y + 7), fill=GREEN['base'])
    d.line((x + 4, y + 1, x + 7, y + 1), fill=GREEN['light'])
    d.line((x + 1, y + 4, x + 4, y + 4), fill=GREEN['light'])
    d.line((x + 4, y + 1, x + 4, y + 4), fill=GREEN['light'])
    outline(layer)
    image.paste(layer, (0, 0), layer)
    return image


def toughness():
    image = new(32)
    fill_heart(image, 16, 3, 14)
    return outline(image)


def regeneration():
    image = new(32)
    fill_heart(image, 14, 2, 12)
    return add_plus(outline(image), 19, 18)


def big_backpack():
    image = new(32)
    bag = Image.open(GAME / 'Icons/Roguelike/Backpack.png').convert('RGBA')
    image.paste(bag, (-2, 0), bag)
    return add_plus(image, 20, 19)


def thick_skin():
    """Shield of stitched leather."""
    image = new(32)
    d = pen(image)
    d.polygon([(4, 4), (27, 4), (27, 16), (22, 24), (16, 29), (15, 29), (9, 24), (4, 16)], fill=BROWN['dark'])
    d.polygon([(6, 6), (25, 6), (25, 16), (21, 22), (16, 26), (15, 26), (10, 22), (6, 16)], fill=BROWN['base'])
    d.polygon([(6, 6), (15, 6), (15, 26), (10, 22), (6, 16)], fill=BROWN['light'])
    d.line((15, 6, 15, 26), fill=OUTLINE)
    for y in (9, 13, 17, 21):
        d.line((13, y, 18, y), fill=SAND)
    for x, y in ((8, 8), (23, 8)):
        d.rectangle((x - 1, y - 1, x, y), fill=GOLD['base'])
    return outline(image)


def fortune():
    """Clover with four leaves."""
    image = new(32)
    d = pen(image)
    d.line((16, 16, 19, 24), fill=GREEN['dark'], width=2)
    d.line((19, 24, 23, 29), fill=GREEN['dark'], width=2)

    leaf = new(12)
    p = pen(leaf)
    p.ellipse((0, 0, 6, 6), fill=GREEN['base'])
    p.ellipse((5, 0, 11, 6), fill=GREEN['base'])
    p.polygon([(0, 4), (11, 4), (6, 11), (5, 11)], fill=GREEN['base'])
    p.line((5, 4, 5, 9), fill=GREEN['dark'])
    p.rectangle((2, 1, 3, 2), fill=GREEN['light'])
    p.rectangle((7, 1, 8, 2), fill=GREEN['light'])
    for angle, x, y in ((0, 10, 2), (90, 3, 9), (270, 17, 9), (180, 10, 16)):
        turned = outline_leaf(leaf.rotate(angle))
        image.paste(turned, (x - 1, y - 1), turned)
    return outline(image)


def outline_leaf(leaf):
    """Dark green line keeps the leaves apart."""
    image = new(14)
    image.paste(leaf, (1, 1))
    return outline(image, GREEN['dark'])


def mastery():
    """Hourglass: skills are ready sooner."""
    image = new(32)
    d = pen(image)
    glass, shine = '#B9D8EA', '#E6F5FC'
    d.polygon([(8, 6), (23, 6), (23, 10), (17, 16), (23, 22), (23, 26), (8, 26), (8, 22), (14, 16), (8, 10)], fill=glass)
    d.polygon([(11, 10), (20, 10), (16, 15), (15, 15)], fill=GOLD['base'])
    d.line((11, 10, 20, 10), fill=GOLD['light'])
    d.line((15, 15, 15, 22), fill=GOLD['base'])
    d.polygon([(15, 19), (16, 19), (21, 25), (10, 25)], fill=GOLD['base'])
    d.line((15, 19, 11, 24), fill=GOLD['light'])
    d.line((9, 7, 9, 10), fill=shine)
    d.line((9, 22, 9, 25), fill=shine)
    for y in (3, 26):
        d.rectangle((5, y, 26, y + 3), fill=BROWN['base'])
        d.line((5, y, 26, y), fill=BROWN['light'])
        d.line((5, y + 3, 26, y + 3), fill=BROWN['dark'])
    for x in (5, 25):
        d.rectangle((x, 7, x + 1, 25), fill=IRON['shade'])
    return outline(image)


def thrift():
    """Arrow that is not lost."""
    image = new(32)
    arrow = Image.open(GAME / 'Items/Roguelike/Arrow.png').convert('RGBA')
    image.paste(arrow, (-1, -1), arrow)
    return add_plus(image, 20, 19)


PERKS = {
    'BigBackpack': big_backpack,
    'Fortune': fortune,
    'Mastery': mastery,
    'Regeneration': regeneration,
    'ThickSkin': thick_skin,
    'Thrift': thrift,
    'Toughness': toughness,
}


def main():
    folder = GAME / 'Perks/Roguelike'
    folder.mkdir(parents=True, exist_ok=True)
    for name, make in PERKS.items():
        make().save(folder / (name + '.png'))


if __name__ == '__main__':
    main()
