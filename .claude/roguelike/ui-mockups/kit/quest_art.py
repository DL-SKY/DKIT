"""Pictures of the raid quest: the relic, the boss and the reward chest.

Run it to save them right into the game. The boss is not higher than 48 pixels.
The chest, the boss armor and the relic share one gold ornament and cyan gems.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

from kit_art import CLEAR, OUTLINE, new, outline, pen
from monster_art import BONE, GOLEM, Monster, rgba

GAME = Path(__file__).resolve().parents[4] / 'Assets/Modules/Roguelike/Resources'
GOLD = {'light': '#FFE9A0', 'base': '#E0B44A', 'dark': '#8A6420'}
WOOD = {'light': '#C48A4A', 'base': '#8A5428', 'dark': '#4A2C14'}
IRON = {'light': '#D5DCE6', 'base': '#8A93A4', 'dark': '#3E4554'}
GEM = {'light': '#B8F6FF', 'base': '#3FC6E0', 'dark': '#1E7A9C'}
LORD = ['#C46A4A', '#9A4634', '#6E2E24', '#431C18']
ARMOR = ['#8A3A30', '#6A2A24', '#4A1C1A', '#2E1212']


def put(image, x, y, color):
    if 0 <= x < image.width and 0 <= y < image.height:
        image.putpixel((x, y), rgba(color) if isinstance(color, str) else color)


def diamond(image, cx, cy, fill, light=None):
    put(image, cx, cy - 1, fill)
    put(image, cx - 1, cy, fill)
    put(image, cx, cy, light or fill)
    put(image, cx + 1, cy, fill)
    put(image, cx, cy + 1, fill)


def gem(image, x, y):
    """A 3x3 cyan jewel. x, y is the top left."""
    put(image, x + 1, y, GEM['dark'])
    put(image, x, y + 1, GEM['dark'])
    put(image, x + 1, y + 1, GEM['base'])
    put(image, x + 2, y + 1, GEM['dark'])
    put(image, x + 1, y + 2, GEM['dark'])
    put(image, x + 1, y, GEM['light'])
    put(image, x, y + 1, GEM['base'])


def ornament_band(image, x0, x1, y):
    """Gold strip with a repeating diamond. y is the middle of the strip."""
    for x in range(x0, x1 + 1):
        put(image, x, y - 1, GOLD['dark'])
        put(image, x, y, GOLD['base'])
        put(image, x, y + 1, GOLD['dark'])
    x = x0 + 2
    while x + 1 <= x1 - 1:
        diamond(image, x, y, GOLD['light'], GOLD['light'])
        x += 4


def relic():
    image = new(24, 24)
    d = pen(image)
    d.polygon([(12, 2), (20, 10), (12, 22), (4, 10)], fill=GOLD['dark'])
    d.polygon([(12, 4), (18, 10), (12, 20), (6, 10)], fill=GOLD['base'])
    d.polygon([(12, 6), (16, 10), (12, 14), (8, 10)], fill=GEM['base'])
    d.polygon([(12, 7), (14, 10), (12, 12), (10, 10)], fill=GEM['light'])
    # The same diamonds as on the chest, one on each gold face.
    diamond(image, 12, 5, GOLD['light'])
    diamond(image, 12, 17, GOLD['light'])
    diamond(image, 7, 10, GOLD['light'])
    diamond(image, 17, 10, GOLD['light'])
    put(image, 9, 8, GOLD['light'])
    outline(image)
    return image


def chest(is_open):
    width, height = (52, 44) if is_open else (52, 38)
    image = Image.new('RGBA', (width, height), CLEAR)
    d = ImageDraw.Draw(image)
    top = 14 if is_open else 10
    d.rectangle((4, top, 47, height - 3), fill=WOOD['dark'], outline=OUTLINE)
    d.rectangle((6, top + 2, 45, height - 5), fill=WOOD['base'])
    d.rectangle((6, top + 2, 45, top + 6), fill=WOOD['light'])
    if is_open:
        d.polygon([(4, 14), (10, 2), (42, 2), (47, 14)], fill=WOOD['dark'], outline=OUTLINE)
        d.polygon([(8, 13), (12, 5), (40, 5), (44, 13)], fill=WOOD['base'])
        d.rectangle((10, 16, 41, 21), fill=GOLD['dark'])
        d.rectangle((12, 17, 39, 20), fill=GOLD['base'])
        gem(image, 11, 4)
        gem(image, 38, 4)
        band_y = 25
        lock_top = 23
    else:
        d.rectangle((4, 4, 47, 14), fill=WOOD['dark'], outline=OUTLINE)
        d.rectangle((6, 6, 45, 13), fill=WOOD['base'])
        d.rectangle((6, 6, 45, 8), fill=WOOD['light'])
        ornament_band(image, 8, 43, 10)
        gem(image, 6, 5)
        gem(image, 43, 5)
        band_y = top + 8
        lock_top = top + 6

    ornament_band(image, 8, 43, band_y)
    # Lock plate with the same jewel as the corners.
    d.rectangle((21, lock_top, 30, lock_top + 10), fill=GOLD['dark'], outline=OUTLINE)
    d.rectangle((22, lock_top + 1, 29, lock_top + 9), fill=GOLD['base'])
    gem(image, 24, lock_top + 3)
    d.rectangle((4, height - 8, 47, height - 3), fill=IRON['dark'], outline=OUTLINE)
    d.rectangle((6, height - 7, 45, height - 5), fill=IRON['base'])
    for x in (8, 16, 24, 32, 40):
        put(image, x, height - 6, GOLD['base'])
        put(image, x + 1, height - 6, GOLD['light'])
    gem(image, 6, height - 8)
    gem(image, 43, height - 8)
    outline(image)
    return image


def boss():
    m = Monster(56, 48)
    m.part(LORD, ('p', [(16, 34), (26, 34), (25, 47), (13, 47)]), flip=True)
    m.part(LORD, ('p', [(12, 16), (43, 16), (46, 28), (38, 38), (17, 38), (10, 28)]))
    m.part(ARMOR, ('p', [(16, 18), (39, 18), (41, 28), (36, 36), (19, 36), (14, 28)]))
    m.part(LORD, ('p', [(2, 14), (12, 10), (18, 16), (16, 26), (4, 26), (0, 20)]), flip=True)
    m.part(ARMOR, ('p', [(1, 12), (12, 9), (16, 14), (14, 20), (3, 20), (0, 16)]), flip=True)
    m.part(LORD, ('p', [(3, 25), (13, 24), (14, 34), (3, 35)]), flip=True)
    m.part(GOLEM, ('p', [(20, 4), (35, 4), (38, 10), (36, 18), (19, 18), (17, 10)]))
    m.part(BONE, ('p', [(18, 2), (22, 8), (16, 10)]), flip=True)
    m.box('#2A1010', (21, 9, 25, 12), flip=True).box('#FFB43A', (22, 10, 24, 11), flip=True)

    image = m.image
    # Shoulder and chest use the chest ornament: gold band, diamonds, cyan gems.
    ornament_band(image, 18, 37, 21)
    ornament_band(image, 18, 37, 33)
    for x in (20, 26, 32):
        diamond(image, x, 27, GOLD['base'], GOLD['light'])
    gem(image, 26, 24)
    gem(image, 4, 13)
    gem(image, 49, 13)
    diamond(image, 8, 17, GOLD['light'])
    diamond(image, 47, 17, GOLD['light'])
    return m.finish()


def save(folder, name, image):
    path = GAME / folder / 'Roguelike' / (name + '.png')
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path)
    print(name, image.size)


def main():
    save('Items', 'QuestRelic', relic())
    save('Enemies', 'QuestBoss', boss())
    save('Effects', 'RewardChestClosed', chest(False))
    save('Effects', 'RewardChestOpen', chest(True))
    if len(sys.argv) > 1:
        sheet = Image.new('RGB', (280, 80), (62, 60, 70))
        relic_pic = relic().resize((48, 48), Image.Resampling.NEAREST)
        sheet.paste(relic_pic, (8, 16), relic_pic)
        picture = boss()
        sheet.paste(picture, (70, 16), picture)
        closed = chest(False)
        sheet.paste(closed, (150, 20), closed)
        opened = chest(True)
        sheet.paste(opened, (210, 16), opened)
        sheet.save(Path(sys.argv[1]) / 'quest.png')


if __name__ == '__main__':
    main()
