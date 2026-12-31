"""Pictures of the enemies added with levels: from the rat to the stone golem.

Run it to save them right into the game. Add a path of a folder to get a contact sheet there too.
An enemy looks at the player, stands on the lower edge and is not higher than 48 pixels.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

GAME = Path(__file__).resolve().parents[4] / 'Assets/Modules/Roguelike/Resources/Enemies/Roguelike'
OUTLINE = (20, 18, 26, 255)

# From light to dark.
FUR = ['#A08672', '#806854', '#64503F', '#483829']
PINK = ['#E8B0A4', '#CC8A80', '#A2645E', '#784642']
RUST = ['#D9744E', '#B8543A', '#8E3C2E', '#642822']
SAND = ['#E8C98A', '#CBA465', '#9E7A48', '#6E5230']
BONE = ['#F6F0DC', '#D8CFB2', '#AFA488', '#7C725E']
STEEL = ['#D5DCE6', '#A3AEBF', '#747F94', '#4B5368']
ROT = ['#A9B98A', '#869868', '#64754C', '#465236']
CLOTH = ['#6E6A78', '#54505E', '#3E3A48', '#2A2732']
NIGHT = ['#6A5A8C', '#4E4070', '#382C54', '#251C3A']
SPIDER = ['#7C6A94', '#5C4C74', '#423456', '#2C223C']
ORC = ['#8FAE62', '#6C8C48', '#506C36', '#384C28']
LEATHER = ['#9A6A40', '#785030', '#583822', '#3C2616']
WOOD = ['#A8784A', '#845A34', '#624024', '#442A18']
PALE = ['#D2D0E0', '#ACA8C4', '#8480A0', '#5E5A7A']
STONE = ['#B4B6BC', '#8E9098', '#6C6E78', '#4C4E58']
SLATE = ['#93A0AC', '#71808E', '#536070', '#3A4452']
BULL = ['#B4764E', '#905838', '#6C3E28', '#4A2A1C']
TROLL = ['#7FB59A', '#5C937A', '#43705E', '#2D5046']
GHOST = ['#C6F0EC', '#86CCD0', '#4F98A8', '#2F6478']
DRAKE = ['#F08A4A', '#CC5A30', '#983A28', '#66241E']
BELLY = ['#FBDC94', '#E8B868', '#C08C48', '#8C6234']
GOLEM = ['#C2B8A4', '#9C927F', '#776E60', '#534C43']


def rgba(color):
    return tuple(int(color[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


class Monster:
    """Parts are laid one over another. Each one is lit from the left upper corner."""

    def __init__(self, width, height):
        self.image = Image.new('RGBA', (width, height), (0, 0, 0, 0))
        self.size = (width, height)

    def part(self, ramp, *shapes, flip=False):
        """Shapes are tuples: ('e', box), ('p', points), ('l', points, width). With flip there is a mirrored copy too."""
        for is_mirrored in (False, True) if flip else (False,):
            mask = Image.new('1', self.size)
            d = ImageDraw.Draw(mask)
            for shape in shapes:
                if shape[0] == 'e':
                    d.ellipse(shape[1], fill=1)
                elif shape[0] == 'p':
                    d.polygon(shape[1], fill=1)
                else:
                    d.line(shape[1], fill=1, width=shape[2])

            if is_mirrored:
                mask = mask.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

            self._lay(mask, [rgba(color) for color in ramp])
        return self

    def _lay(self, mask, ramp):
        box = mask.getbbox()
        if box is None:
            return

        under = self.image.copy().load()
        pixels = self.image.load()
        m = mask.load()
        width, height = self.size
        w, h = max(box[2] - box[0], 1), max(box[3] - box[1], 1)
        for y in range(box[1], box[3]):
            for x in range(box[0], box[2]):
                if not m[x, y]:
                    continue

                t = 0.55 * (x - box[0]) / w + 0.6 * (y - box[1]) / h
                tone = 0 if t < 0.3 else 1 if t < 0.62 else 2
                # A dark line only where the part covers another one.
                for dx, dy in ((1, 0), (0, 1), (-1, 0)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < width and 0 <= ny < height and not m[nx, ny] and under[nx, ny][3]:
                        tone = 3
                        break
                pixels[x, y] = ramp[tone]

    def dots(self, color, *cells, flip=False):
        for x, y in cells:
            self.image.putpixel((x, y), rgba(color))
            if flip:
                self.image.putpixel((self.size[0] - 1 - x, y), rgba(color))
        return self

    def box(self, color, *boxes, flip=False):
        for x0, y0, x1, y1 in boxes:
            self.dots(color, *[(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)], flip=flip)
        return self

    def finish(self):
        """Dark line around the whole figure. The feet stand on the edge."""
        source = self.image.copy().load()
        pixels = self.image.load()
        width, height = self.size
        for y in range(height):
            for x in range(width):
                if source[x, y][3]:
                    continue

                if any(0 <= x + dx < width and 0 <= y + dy < height and source[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    pixels[x, y] = OUTLINE
        box = self.image.getbbox()
        return self.image.crop((box[0], box[1], box[2], height))


def rat():
    m = Monster(38, 28)
    m.part(PINK, ('l', [(28, 24), (34, 22), (35, 15), (32, 11)], 2))
    m.part(FUR, ('e', (7, 9, 30, 27)))
    m.part(PINK, ('e', (6, 4, 14, 12)), flip=True)
    m.part(FUR, ('e', (10, 6, 27, 22)), ('p', [(14, 16), (23, 16), (20, 25), (17, 25)]))
    m.part(PINK, ('p', [(9, 25), (14, 25), (14, 27), (8, 27)]), flip=True)
    m.box('#FF5A3C', (13, 13, 14, 14), flip=True).dots('#FFD0A0', (13, 13), (23, 13))
    m.box('#2A1C1C', (17, 20, 20, 21)).box('#FFF6DC', (18, 23, 19, 25))
    m.dots('#D8C8B4', (12, 20), (10, 19), (12, 22), (10, 23), flip=True)
    return m.finish()


def kobold():
    m = Monster(38, 38)
    m.part(RUST, ('l', [(26, 32), (33, 30), (35, 24)], 3))
    m.part(RUST, ('p', [(12, 27), (17, 27), (16, 37), (10, 37)]), flip=False)
    m.part(RUST, ('p', [(20, 27), (25, 27), (27, 37), (21, 37)]))
    m.part(LEATHER, ('p', [(12, 18), (25, 18), (27, 31), (10, 31)]))
    m.part(SAND, ('p', [(16, 20), (21, 20), (21, 28), (16, 28)]))
    m.part(RUST, ('l', [(12, 20), (6, 25)], 4), ('e', (3, 23, 8, 28)))
    m.part(RUST, ('l', [(25, 20), (30, 24)], 4), ('e', (28, 22, 33, 27)))
    m.part(WOOD, ('l', [(5, 36), (5, 9)], 1))
    m.part(STEEL, ('p', [(3, 10), (5, 3), (8, 10)]))
    m.part(BONE, ('p', [(12, 7), (9, 1), (15, 5)]), ('p', [(25, 7), (28, 1), (22, 5)]))
    m.part(RUST, ('e', (10, 4, 27, 18)), ('p', [(13, 13), (24, 13), (22, 21), (15, 21)]))
    m.box('#FFE05A', (12, 10, 14, 11), flip=False).box('#FFE05A', (23, 10, 25, 11))
    m.box('#241414', (14, 10, 14, 11), (23, 10, 23, 11), (15, 19, 22, 19), (17, 15, 17, 16), (20, 15, 20, 16))
    m.dots('#FFF6DC', (15, 20), (18, 20), (22, 20))
    return m.finish()


def skeleton():
    m = Monster(40, 44)
    m.part(BONE, ('l', [(17, 29), (15, 36), (15, 42)], 3), ('l', [(23, 29), (25, 36), (25, 42)], 3))
    m.part(BONE, ('p', [(11, 41), (17, 41), (17, 43), (11, 43)]), ('p', [(23, 41), (29, 41), (29, 43), (23, 43)]))
    m.part(BONE, ('l', [(20, 16), (20, 30)], 3), ('e', (14, 26, 26, 32)))
    m.part(CLOTH, ('p', [(15, 29), (25, 29), (26, 36), (22, 33), (20, 37), (17, 33), (14, 36)]))
    m.part(BONE, ('e', (12, 15, 28, 27)))
    m.box('#2A2430', (14, 18, 18, 18), (22, 18, 26, 18), (14, 21, 18, 21), (22, 21, 26, 21), (15, 24, 18, 24), (22, 24, 25, 24))
    m.part(BONE, ('l', [(12, 17), (7, 23), (9, 28)], 3), ('l', [(28, 17), (33, 22), (32, 27)], 3))
    m.part(STEEL, ('p', [(32, 24), (31, 5), (33, 2), (35, 5), (34, 24)]))
    m.part(LEATHER, ('p', [(29, 24), (37, 24), (37, 26), (29, 26)]), ('l', [(33, 26), (33, 30)], 2))
    m.part(WOOD, ('e', (2, 21, 14, 35)))
    m.part(STEEL, ('e', (6, 26, 10, 30)))
    m.part(BONE, ('e', (12, 1, 28, 14)), ('p', [(15, 11), (25, 11), (24, 17), (16, 17)]))
    m.box('#1C1622', (14, 6, 18, 9), (22, 6, 26, 9), (19, 11, 20, 12), (16, 14, 24, 14))
    m.dots('#FF6A3C', (16, 8), (24, 8)).dots('#1C1622', (18, 15), (20, 15), (22, 15), (18, 16), (20, 16), (22, 16))
    return m.finish()


def zombie():
    m = Monster(40, 44)
    m.part(CLOTH, ('p', [(12, 29), (19, 29), (18, 43), (10, 43)]), ('p', [(21, 29), (28, 29), (29, 39), (23, 39)]))
    m.part(ROT, ('p', [(23, 38), (28, 38), (30, 43), (22, 43)]))
    m.part(LEATHER, ('p', [(10, 17), (29, 16), (30, 31), (26, 30), (24, 33), (19, 30), (15, 33), (9, 31)]))
    m.part(ROT, ('p', [(16, 21), (23, 20), (24, 27), (17, 28)]))
    m.box('#6A2228', (17, 23, 22, 23), (18, 25, 23, 25))
    m.part(ROT, ('l', [(11, 19), (5, 23), (4, 29)], 5), ('e', (1, 26, 8, 33)))
    m.part(ROT, ('l', [(29, 19), (35, 21), (36, 27)], 5), ('e', (32, 24, 39, 31)))
    m.part(ROT, ('e', (11, 2, 27, 18)), ('p', [(13, 12), (25, 12), (24, 20), (14, 20)]))
    m.part(CLOTH, ('p', [(11, 8), (13, 3), (20, 1), (26, 4), (22, 5), (17, 4), (14, 8)]))
    m.box('#F4F0C8', (14, 9, 16, 11), (22, 9, 24, 11)).dots('#2A1E1E', (15, 10), (23, 11))
    m.box('#3A1A1E', (15, 15, 23, 17)).dots('#EDE4C0', (16, 15), (19, 15), (22, 15), (18, 17), (21, 17))
    m.box('#8C2E34', (24, 6, 25, 7), (12, 13, 12, 14))
    return m.finish()


def spider():
    m = Monster(50, 32)
    for points in ([(18, 18), (8, 7), (2, 18)], [(18, 20), (6, 14), (1, 28)], [(19, 22), (9, 20), (6, 31)], [(20, 23), (14, 24), (13, 31)]):
        m.part(SPIDER, ('l', points, 2), flip=True)
    m.part(SPIDER, ('e', (13, 3, 36, 23)))
    m.part(RUST, ('p', [(22, 5), (27, 5), (25, 9), (27, 13), (22, 13), (24, 9)]))
    m.part(SPIDER, ('e', (16, 13, 33, 28)))
    m.box('#FF4A3C', (19, 18, 21, 20), flip=True).dots('#FFD0B0', (19, 18), (28, 18))
    m.dots('#FF4A3C', (23, 17), (18, 16), (22, 22), flip=True)
    m.part(BONE, ('p', [(20, 25), (23, 25), (22, 31)]), flip=True)
    m.dots('#A8E05A', (22, 31), flip=True)
    return m.finish()


def orc():
    m = Monster(48, 46)
    m.part(LEATHER, ('p', [(15, 32), (22, 32), (21, 45), (13, 45)]), ('p', [(24, 32), (31, 32), (33, 45), (25, 45)]))
    m.part(ORC, ('p', [(11, 18), (35, 18), (32, 34), (14, 34)]))
    m.part(LEATHER, ('p', [(11, 18), (17, 17), (31, 33), (25, 34)]))
    m.part(STEEL, ('e', (6, 14, 16, 23)))
    m.part(ORC, ('l', [(9, 22), (6, 29), (8, 34)], 5), ('e', (4, 31, 12, 38)))
    m.part(WOOD, ('l', [(39, 44), (39, 8)], 2))
    m.part(STEEL, ('p', [(37, 7), (31, 4), (29, 11), (31, 18), (37, 15)]), ('p', [(41, 9), (45, 7), (45, 15), (41, 13)]))
    m.part(ORC, ('l', [(35, 21), (39, 27)], 6), ('e', (35, 25, 43, 32)))
    m.part(LEATHER, ('p', [(13, 31), (33, 31), (33, 34), (13, 34)]))
    m.box('#E0B84A', (22, 31, 25, 34))
    m.part(ORC, ('p', [(12, 9), (7, 6), (13, 13)]), ('p', [(33, 9), (38, 6), (32, 13)]))
    m.part(ORC, ('e', (12, 3, 33, 17)), ('p', [(13, 11), (32, 11), (29, 21), (16, 21)]))
    m.part(CLOTH, ('p', [(19, 5), (21, 0), (25, 0), (27, 5)]))
    m.box('#FF5038', (16, 9, 18, 10), (27, 9, 29, 10)).box('#2A331C', (15, 8, 19, 8), (26, 8, 30, 8), (17, 16, 28, 17))
    m.box('#FFF6DC', (17, 13, 18, 16), (27, 13, 28, 16)).box('#384C28', (21, 12, 24, 13))
    return m.finish()


def cultist():
    m = Monster(40, 45)
    m.part(NIGHT, ('p', [(13, 18), (26, 18), (32, 44), (7, 44)]))
    m.part(CLOTH, ('p', [(17, 24), (22, 24), (23, 44), (16, 44)]))
    m.box('#D8A83C', (10, 41, 14, 42), (25, 41, 29, 42), (18, 29, 21, 30), (19, 28, 20, 34))
    m.part(NIGHT, ('p', [(14, 19), (4, 25), (6, 31), (15, 27)]), ('p', [(25, 19), (33, 25), (31, 32), (24, 27)]))
    m.part(PALE, ('e', (2, 24, 8, 30)), ('e', (30, 25, 36, 31)))
    m.part(['#F0C8FF', '#C070F0', '#8A3CC0', '#5A2088'], ('e', (0, 13, 9, 22)))
    m.box('#FFF4FF', (3, 15, 4, 16)).dots('#C070F0', (4, 11), (8, 10), (1, 10))
    m.part(WOOD, ('l', [(34, 44), (34, 12)], 2))
    m.part(BONE, ('e', (30, 5, 38, 13)))
    m.box('#1C1622', (32, 8, 33, 9), (36, 8, 36, 9), (34, 12, 35, 12))
    m.part(NIGHT, ('p', [(20, 1), (28, 8), (29, 20), (20, 24), (10, 20), (11, 8)]))
    m.part(['#1C1424'] * 4, ('e', (14, 9, 25, 20)))
    m.box('#FF5AD0', (16, 13, 17, 14), (22, 13, 23, 14)).dots('#FFD8F4', (16, 13), (22, 13))
    return m.finish()


def ghoul():
    m = Monster(46, 40)
    m.part(PALE, ('l', [(18, 27), (12, 32), (15, 38)], 5), ('l', [(27, 27), (33, 32), (30, 38)], 5))
    m.part(PALE, ('e', (13, 13, 32, 32)))
    m.box('#5E5A7A', (16, 24, 20, 24), (25, 24, 29, 24), (17, 27, 20, 27), (25, 27, 28, 27))
    m.part(LEATHER, ('p', [(15, 28), (30, 28), (28, 36), (24, 32), (21, 37), (17, 33)]))
    m.part(PALE, ('l', [(14, 17), (5, 22), (6, 32)], 4), ('e', (2, 29, 10, 36)), flip=True)
    m.part(BONE, ('l', [(3, 34), (2, 39)], 1), ('l', [(6, 35), (6, 39)], 1), ('l', [(9, 34), (10, 39)], 1), flip=True)
    m.part(PALE, ('p', [(14, 9), (6, 3), (13, 15)]), flip=True)
    m.part(PALE, ('e', (12, 2, 33, 18)), ('p', [(14, 12), (31, 12), (28, 23), (17, 23)]))
    m.box('#241A2C', (15, 8, 19, 11), flip=True).box('#FFE04A', (17, 9, 18, 10), flip=True)
    m.box('#5A1824', (17, 15, 28, 20)).dots('#FFF6DC', (17, 15), (19, 15), (21, 15), (18, 20), (20, 20), (22, 20), (19, 16), flip=True)
    m.box('#C03A48', (21, 18, 24, 21))
    return m.finish()


def gargoyle():
    m = Monster(56, 46)
    m.part(SLATE, ('p', [(22, 20), (12, 3), (3, 8), (1, 28), (7, 23), (10, 30), (15, 25), (20, 31)]), flip=True)
    m.box('#3A4452', (12, 6, 12, 22), (7, 10, 7, 21), flip=True)
    m.part(STONE, ('p', [(18, 33), (26, 32), (25, 45), (15, 45)]), flip=True)
    m.part(STONE, ('p', [(17, 19), (38, 19), (36, 36), (19, 36)]))
    m.part(STONE, ('l', [(18, 21), (13, 28), (17, 35)], 5), ('e', (13, 31, 21, 39)), flip=True)
    m.box('#4C4E58', (27, 22, 28, 30), (22, 27, 33, 27))
    m.part(BONE, ('p', [(20, 8), (15, 0), (24, 5)]), flip=True)
    m.part(STONE, ('p', [(19, 11), (13, 11), (19, 16)]), flip=True)
    m.part(STONE, ('e', (18, 4, 37, 21)), ('p', [(20, 14), (35, 14), (33, 24), (22, 24)]))
    m.box('#6CE8FF', (21, 11, 24, 12), flip=True).box('#3A3C46', (20, 10, 25, 10), (23, 19, 32, 20), flip=True)
    m.dots('#F6F0DC', (23, 18), (23, 19), (26, 20), flip=True)
    m.dots('#4C4E58', (22, 40), (21, 41), (22, 42), (32, 24), (33, 25), (32, 6), (31, 7))
    return m.finish()


def minotaur():
    m = Monster(58, 48)
    m.part(BULL, ('p', [(19, 34), (28, 34), (26, 45), (17, 45)]), flip=True)
    m.part(CLOTH, ('p', [(16, 43), (26, 43), (26, 47), (15, 47)]), flip=True)
    m.part(BULL, ('p', [(11, 21), (46, 21), (40, 37), (17, 37)]))
    m.part(SAND, ('p', [(20, 24), (37, 24), (34, 34), (23, 34)]))
    m.box('#6E5230', (28, 25, 29, 33), (23, 29, 34, 29))
    m.part(LEATHER, ('p', [(17, 34), (40, 34), (41, 40), (33, 39), (29, 43), (24, 39), (16, 40)]))
    m.box('#E0B84A', (26, 35, 31, 37))
    m.part(BULL, ('l', [(12, 24), (8, 31), (10, 36)], 7), ('e', (5, 32, 15, 41)))
    m.part(WOOD, ('l', [(50, 47), (50, 9)], 2))
    m.part(STEEL, ('p', [(48, 9), (41, 4), (40, 20), (48, 16)]), ('p', [(52, 9), (57, 5), (57, 19), (52, 16)]))
    m.part(BULL, ('l', [(45, 24), (50, 30)], 7), ('e', (45, 27, 55, 36)))
    m.part(BONE, ('p', [(20, 10), (11, 9), (7, 1), (8, 11), (14, 15), (20, 15)]), flip=True)
    m.part(BULL, ('p', [(19, 14), (12, 17), (19, 19)]), flip=True)
    m.part(BULL, ('e', (18, 5, 39, 21)), ('p', [(20, 13), (37, 13), (34, 27), (23, 27)]))
    m.part(SAND, ('e', (21, 18, 36, 28)))
    m.box('#FF4A30', (21, 12, 23, 13), flip=True).box('#3C1E14', (20, 11, 24, 11), (24, 21, 25, 23), flip=True)
    m.dots('#E0B84A', (27, 25), (27, 26), (28, 27), (29, 27), (30, 25), (30, 26))
    return m.finish()


def troll():
    m = Monster(56, 48)
    m.part(TROLL, ('p', [(17, 34), (26, 34), (25, 47), (14, 47)]), flip=True)
    m.part(TROLL, ('e', (12, 14, 43, 42)))
    m.part(SAND, ('e', (19, 24, 36, 39)))
    m.part(LEATHER, ('p', [(15, 36), (40, 36), (41, 43), (35, 41), (31, 45), (25, 41), (20, 45), (14, 42)]))
    m.part(TROLL, ('l', [(14, 21), (6, 28), (6, 38)], 7), ('e', (1, 34, 12, 44)), flip=True)
    m.part(BONE, ('l', [(3, 42), (2, 46)], 1), ('l', [(6, 43), (6, 47)], 1), ('l', [(10, 42), (11, 46)], 1), flip=True)
    m.part(TROLL, ('p', [(17, 11), (8, 7), (17, 17)]), flip=True)
    m.part(RUST, ('p', [(18, 7), (17, 0), (23, 3), (27, 0), (31, 3), (37, 0), (38, 8)]))
    m.part(TROLL, ('e', (16, 4, 39, 22)), ('p', [(17, 14), (38, 14), (35, 26), (20, 26)]))
    m.part(TROLL, ('p', [(26, 11), (30, 11), (32, 19), (28, 21), (24, 19)]))
    m.box('#FFE04A', (20, 11, 22, 12), flip=True).dots('#241A1A', (22, 12), (33, 12))
    m.box('#203A32', (19, 10, 23, 10), (20, 22, 27, 23), flip=True)
    m.box('#FFF6DC', (21, 19, 22, 22), flip=True)
    m.dots('#2D5046', (15, 30), (16, 32), (38, 27), (40, 29))
    return m.finish()


def wraith():
    m = Monster(48, 46)
    m.part(GHOST, ('p', [(12, 18), (35, 18), (39, 34), (36, 44), (32, 37), (28, 45), (24, 38), (19, 45), (16, 37), (11, 43), (8, 33)]))
    m.part(CLOTH, ('p', [(14, 17), (33, 17), (36, 31), (31, 28), (28, 35), (24, 29), (19, 35), (16, 28), (11, 32)]))
    m.part(CLOTH, ('p', [(15, 18), (5, 22), (3, 30), (10, 28), (16, 27)]), flip=True)
    m.part(GHOST, ('l', [(5, 27), (2, 33)], 2), ('l', [(7, 28), (6, 35)], 2), ('l', [(9, 27), (10, 33)], 2), flip=True)
    m.part(CLOTH, ('p', [(23, 0), (33, 6), (35, 19), (28, 24), (19, 24), (12, 19), (14, 6)]))
    m.part(['#10141C'] * 4, ('e', (16, 6, 31, 22)))
    m.part(GHOST, ('e', (18, 8, 29, 18)), ('p', [(20, 15), (27, 15), (26, 21), (21, 21)]))
    m.box('#0C1218', (19, 11, 22, 14), (25, 11, 28, 14), (22, 18, 25, 20)).box('#F0FFFF', (20, 12, 21, 13), (26, 12, 27, 13))
    m.box('#D8B04A', (19, 25, 28, 25)).box('#8FF6FF', (23, 26, 24, 27))
    return m.finish()


def drake():
    m = Monster(58, 46)
    m.part(DRAKE, ('l', [(38, 40), (48, 41), (54, 36), (53, 30)], 4), ('p', [(50, 31), (53, 25), (56, 31)]))
    m.part(DRAKE, ('p', [(22, 22), (14, 4), (4, 3), (1, 20), (7, 17), (9, 25), (15, 21), (19, 29)]), flip=True)
    m.box('#66241E', (13, 7, 13, 19), (7, 7, 7, 16), flip=True)
    m.part(DRAKE, ('e', (16, 20, 41, 45)))
    m.part(BELLY, ('e', (21, 23, 36, 44)))
    m.box('#C08C48', (22, 30, 35, 30), (22, 34, 35, 34), (22, 38, 35, 38))
    m.part(DRAKE, ('e', (13, 33, 23, 45)), flip=True)
    m.part(BONE, ('p', [(13, 42), (22, 42), (22, 45), (12, 45)]), flip=True)
    m.dots('#66241E', (16, 42), (16, 43), (16, 44), (19, 42), (19, 43), (19, 44), flip=True)
    m.part(BONE, ('p', [(21, 9), (15, 1), (25, 5)]), flip=True)
    m.part(DRAKE, ('e', (18, 5, 39, 22)), ('p', [(20, 14), (37, 14), (35, 27), (22, 27)]))
    m.part(DRAKE, ('e', (21, 16, 36, 26)))
    m.box('#FFE84A', (21, 11, 24, 13), flip=True).box('#241010', (23, 11, 23, 13), (20, 10, 25, 10), (25, 18, 26, 19), flip=True)
    m.box('#4A1414', (23, 23, 34, 26)).box('#FFB03A', (26, 24, 31, 26)).box('#FFF0A0', (28, 25, 29, 26))
    m.dots('#FFF6DC', (23, 23), (23, 24), (26, 23), flip=True)
    return m.finish()


def golem():
    m = Monster(60, 48)
    m.part(GOLEM, ('p', [(17, 34), (28, 34), (27, 47), (14, 47)]), flip=True)
    m.part(GOLEM, ('p', [(14, 15), (45, 15), (47, 27), (40, 38), (19, 38), (12, 27)]))
    m.part(GOLEM, ('p', [(3, 13), (13, 9), (19, 15), (17, 24), (5, 25), (1, 20)]), flip=True)
    m.part(GOLEM, ('p', [(4, 24), (13, 23), (14, 33), (3, 34)]), flip=True)
    m.part(GOLEM, ('p', [(2, 32), (14, 31), (17, 38), (14, 45), (4, 45), (0, 39)]), flip=True)
    m.part(GOLEM, ('p', [(21, 3), (38, 3), (41, 9), (39, 19), (20, 19), (18, 9)]))
    m.box('#2A2622', (21, 9, 27, 12), (24, 16, 35, 16), flip=True).box('#FFB43A', (23, 10, 25, 11), flip=True).dots('#FFF0B0', (23, 10), (34, 10))
    m.part(['#FFE08A', '#FFB43A', '#E07A20', '#8A4418'], ('p', [(29, 22), (34, 27), (29, 33), (25, 27)]))
    m.dots('#534C43', (20, 25), (21, 26), (21, 27), (22, 28), (38, 23), (39, 24), (39, 25), (38, 26), (8, 16), (9, 17), (9, 18), (52, 36), (51, 37), (51, 38), (22, 40), (21, 41), (21, 42))
    m.box('#6E9A4A', (19, 3, 23, 4), (4, 12, 9, 13), (43, 10, 47, 11), (36, 15, 40, 15)).dots('#8FBE60', (20, 3), (6, 12), (44, 10))
    return m.finish()


MONSTERS = {
    'Rat': rat, 'Kobold': kobold, 'Skeleton': skeleton, 'Zombie': zombie, 'Spider': spider, 'Orc': orc, 'Cultist': cultist,
    'Ghoul': ghoul, 'Gargoyle': gargoyle, 'Minotaur': minotaur, 'Troll': troll, 'Wraith': wraith, 'Drake': drake, 'Golem': golem,
}


def make_sheet(pictures, scale=5):
    sheet = Image.new('RGB', (7 * 62 * scale, 2 * 54 * scale), (62, 60, 70))
    for i, picture in enumerate(pictures.values()):
        big = picture.resize((picture.width * scale, picture.height * scale), Image.Resampling.NEAREST)
        x = (i % 7) * 62 * scale + (62 * scale - big.width) // 2
        sheet.paste(big, (x, (i // 7 + 1) * 54 * scale - big.height - 10), big)
    return sheet


def main():
    pictures = {name: draw() for name, draw in MONSTERS.items()}
    for name, picture in pictures.items():
        assert picture.height <= 48, name
        picture.save(GAME / (name + '.png'))
        print(name, picture.size)
    if len(sys.argv) > 1:
        make_sheet(pictures).save(Path(sys.argv[1]) / 'monsters.png')


if __name__ == '__main__':
    main()
