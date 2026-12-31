"""Portraits of mercenaries of the fantasy races, 44x44. Run it to save them right into the game.

The rules are the same as in portrait_art.py: race and sex only, plain clothes, no weapons.
Gnomes, goblins, orcs, elves and dwarves look straight ahead, beaks and snouts are turned a little to the left.
"""
from kit_art import GOLD, IRON, OUTLINE, new, pen
from portrait_art import (DEEP, FUR, GAME, GINGER, LAST, LEATHER, LINEN, MOSS, PALE, RAVEN, SILVER, SIZE, STRAW, TAN, TEAL,
                          VIOLET, WINE, both, layer, mouth, neck, shoulders)

SLATE = {'light': '#8C98B4', 'base': '#5C6684', 'dark': '#3A4159'}
RUST = {'light': '#D98A55', 'base': '#AD5E34', 'dark': '#6F381F'}
ROSE = {'light': '#FFA6CC', 'base': '#E0609C', 'dark': '#9A3570'}
AZURE = {'light': '#7CC8F2', 'base': '#3C8CCB', 'dark': '#275688'}
LIME = {'light': '#B9E86A', 'base': '#68B53E', 'dark': '#38752F'}
FLAME = {'light': '#FFC65A', 'base': '#F58A25', 'dark': '#B34E17'}
AQUA = {'light': '#8CF0DC', 'base': '#36BBAA', 'dark': '#1F7774'}
LILAC = {'light': '#E6CCFA', 'base': '#B48ADB', 'dark': '#7A559F'}
PLUM = {'light': '#C070C0', 'base': '#8A3F90', 'dark': '#562560'}
CHESTNUT = {'light': '#B0704A', 'base': '#7C4429', 'dark': '#4E2919'}
PLATINUM = {'light': '#FFFBE8', 'base': '#E6DCBC', 'dark': '#AA9C7E'}

GOBLIN_GREEN = {'light': '#B4D862', 'base': '#82B040', 'shade': '#5C8434', 'dark': '#3B5A28', 'lips': '#3B5A28'}
GOBLIN_OLIVE = {'light': '#A9AC62', 'base': '#7F8445', 'shade': '#5D6235', 'dark': '#3E4227', 'lips': '#3E4227'}
GOBLIN_OCHRE = {'light': '#F0C666', 'base': '#CC9A40', 'shade': '#9C6F2E', 'dark': '#694720', 'lips': '#694720'}
GOBLIN_JADE = {'light': '#86D0A0', 'base': '#54A07C', 'shade': '#3A7660', 'dark': '#275046', 'lips': '#275046'}

ORC_GREEN = {'light': '#A3B58A', 'base': '#7A9068', 'shade': '#586C4D', 'dark': '#3A4A36', 'lips': '#55403C'}
ORC_GREY = {'light': '#A9B4AC', 'base': '#7F8D88', 'shade': '#5D6A69', 'dark': '#3E484B', 'lips': '#54444A'}
ORC_MOSS = {'light': '#94A066', 'base': '#6C7A48', 'shade': '#4E5A37', 'dark': '#343E28', 'lips': '#4E3A30'}
ORC_DUSK = {'light': '#8FA79A', 'base': '#5F7D73', 'shade': '#456059', 'dark': '#2E4341', 'lips': '#4A3A44'}

CROW = {'light': '#6E7296', 'base': '#3E4058', 'shade': '#30314A', 'dark': '#262638'}
BLUEJAY = {'light': '#6FA8E0', 'base': '#3A69AE', 'shade': '#2C5190', 'dark': '#213A66'}
UMBER = {'light': '#B98A5C', 'base': '#855A38', 'shade': '#694429', 'dark': '#4A2F1E'}
SNOW = {'light': '#FFFFFF', 'base': '#DADFE8', 'shade': '#B2BACA', 'dark': '#858FA5'}
ASH = {'light': '#B0B4C0', 'base': '#7D8292', 'shade': '#626677', 'dark': '#454959'}
RUSSET = {'light': '#D88A58', 'base': '#A4532F', 'shade': '#824025', 'dark': '#582A1B'}
HORN = {'light': '#F2E2BC', 'base': '#CDB487', 'dark': '#8A6F4C'}
BEAK_DARK = {'light': '#8E93A8', 'base': '#5B5F75', 'dark': '#3A3C4E'}
BEAK_GOLD = {'light': '#FFDC7C', 'base': '#E5A236', 'dark': '#A3651F'}

SCALE_RED = {'light': '#F0785A', 'base': '#BE3B30', 'shade': '#912A2A', 'dark': '#601C22', 'belly': '#EBB982'}
SCALE_GOLD = {'light': '#FFE48A', 'base': '#DDA338', 'shade': '#AF7728', 'dark': '#754A1C', 'belly': '#FBEBBE'}
SCALE_BLUE = {'light': '#7CC0F0', 'base': '#3A7CC2', 'shade': '#2B5C98', 'dark': '#1E3E6A', 'belly': '#C4DCEA'}
SCALE_GREEN = {'light': '#9CD870', 'base': '#4C9A4A', 'shade': '#37763E', 'dark': '#23502F', 'belly': '#DCDC98'}
SCALE_WHITE = {'light': '#FFFFFF', 'base': '#D5DFE8', 'shade': '#A9B9CB', 'dark': '#74869E', 'belly': '#F4EEE2'}
SCALE_BLACK = {'light': '#7C7E96', 'base': '#474858', 'shade': '#363644', 'dark': '#262630', 'belly': '#9A8E90'}

TOOTH = '#FFF6DC'
TOOTH_DARK = '#CDBB92'


# ---------- Common ----------

def stroke(d, color, *lines):
    for line in lines:
        (d.point if len(line) == 2 else d.line)(line, fill=color)


def part(image, *shapes):
    """One outlined layer made of (color, points) polygons; a shape with 2 points is a line."""
    def draw(d):
        for color, points in shapes:
            (d.line if len(points) == 2 else d.polygon)(points, fill=color)

    layer(image, draw)


def mirror(points):
    return [(LAST - x, y) for x, y in points]


def skin_v(image, skin, top=32, half=6, depth=6):
    """Open collar."""
    part(image, (skin['base'], [(22 - half, top), (21 + half, top), (22, top + depth), (21, top + depth)]))


def collar(image, cloth, top=31):
    part(image, (cloth['light'], [(12, top), (21, top + 6), (21, top + 10), (10, top + 4)]),
         (cloth['dark'], mirror([(12, top), (21, top + 6), (21, top + 10), (10, top + 4)])))


def ring(d, x, y):
    """Small golden earring."""
    d.rectangle((x, y, x + 1, y + 2), fill=GOLD['base'])
    d.point((x, y), fill=GOLD['light'])
    d.point((x + 1, y + 2), fill=GOLD['dark'])


# ---------- Gnome: a small round face, a big nose, round ears ----------

def gnome_head(image, skin, ears=True):
    def lobes(d):
        for x, a, b in ((7, skin['base'], skin['shade']), (30, skin['shade'], skin['dark'])):
            d.ellipse((x, 16, x + 6, 24), fill=a)
            d.ellipse((x + 2, 18, x + 4, 22), fill=b)

    def face(d):
        d.polygon([(13, 14), (16, 11), (27, 11), (30, 14), (30, 25), (27, 29), (24, 31), (19, 31), (16, 29), (13, 25)], fill=skin['base'])
        d.polygon([(30, 15), (30, 25), (27, 29), (24, 31), (24, 29), (28, 24), (28, 14)], fill=skin['shade'])
        d.rectangle((16, 13, 21, 14), fill=skin['light'])

    if ears:
        layer(image, lobes)
    layer(image, face)


def gnome_nose(d, skin, blush):
    d.ellipse((18, 19, 25, 26), fill=skin['shade'])
    d.ellipse((18, 19, 24, 25), fill=blush)
    d.rectangle((20, 20, 21, 21), fill=skin['light'])
    d.line((19, 26, 24, 26), fill=skin['dark'])
    d.line((25, 22, 25, 25), fill=skin['dark'])


def gnome_eyes(d, iris, brow, lashes=False):
    for x in (15, 26):
        d.rectangle((x, 17, x + 2, 19), fill='#F6EFE2')
        d.rectangle((x + 1, 17, x + 1, 19), fill=iris)
        d.point((x + 1, 18), fill=OUTLINE)
        d.line((x, 16, x + 2, 16), fill=OUTLINE)
        if lashes:
            d.point((14 if x < 22 else 29, 16), fill=OUTLINE)
        if brow:
            d.line((x - 1, 14, x + 2, 14) if x < 22 else (x, 14, x + 3, 14), fill=brow)


def gnome_glasses(d, near, far):
    """Thin round rims around the eyes."""
    for x, tone in ((13, near), (24, far)):
        stroke(d, tone, (x + 1, 15, x + 5, 15), (x + 1, 21, x + 5, 21), (x, 16, x, 20), (x + 6, 16, x + 6, 20))
    stroke(d, near, (20, 17, 23, 17))


def gnome_male_1():
    """A lime tuft of hair and a curled moustache."""
    image = new(SIZE)
    shoulders(image, RUST, 34, 16)
    neck(image, PALE, 5)
    collar(image, LINEN, 33)
    gnome_head(image, PALE)
    part(image, (LIME['base'], [(12, 16), (11, 11), (13, 7), (12, 3), (17, 5), (20, 1), (23, 4), (28, 1), (28, 5), (33, 5), (31, 9), (32, 13),
                                (31, 16), (29, 12), (24, 13), (20, 11), (15, 13)]),
         (LIME['dark'], [(28, 5), (33, 5), (31, 9), (32, 13), (31, 16), (29, 12), (26, 8)]),
         (LIME['light'], [(14, 10), (17, 6)]), (LIME['light'], [(18, 8), (20, 3)]), (LIME['dark'], [(22, 11), (24, 6)]))
    d = pen(image)
    gnome_eyes(d, '#4C8FC0', None)
    stroke(d, LIME['dark'], (14, 14, 17, 15), (26, 15, 29, 14))
    whisker = [(21, 26), (17, 26), (13, 29), (10, 27), (9, 24), (8, 28), (11, 32), (16, 31), (21, 28)]
    part(image, (LIME['base'], whisker), (LIME['dark'], mirror(whisker)), (LIME['light'], [(12, 30), (17, 28)]))
    gnome_nose(d, PALE, '#EE9A7C')
    return image


def gnome_male_2():
    """Old and bald, a blue cloud of a beard and round glasses."""
    image = new(SIZE)
    shoulders(image, VIOLET, 34, 17)
    neck(image, TAN, 5)
    gnome_head(image, TAN)
    part(image, (TAN['base'], [(13, 20), (13, 11), (16, 7), (20, 5), (24, 5), (28, 8), (30, 12), (30, 20)]),
         (TAN['shade'], [(26, 7), (28, 8), (30, 12), (30, 20), (28, 20), (28, 12)]), ('#FAD0A0', [(17, 8), (21, 8), (20, 9), (17, 9)]))
    tuft = [(13, 19), (9, 18), (6, 14), (9, 13), (9, 10), (14, 12)]
    part(image, (AZURE['base'], tuft), (AZURE['dark'], mirror(tuft)))
    part(image, (AZURE['base'], [(12, 21), (15, 25), (21, 26), (28, 25), (31, 21), (34, 26), (32, 30), (33, 35), (28, 37), (25, 42), (21, 40),
                                 (17, 42), (15, 38), (10, 36), (11, 31), (9, 26)]),
         (AZURE['dark'], [(31, 21), (34, 26), (32, 30), (33, 35), (28, 37), (25, 42), (24, 38), (29, 31)]),
         (AZURE['light'], [(12, 25), (13, 30)]), (AZURE['light'], [(13, 33), (16, 36)]), (AZURE['light'], [(18, 31), (18, 36)]),
         (AZURE['dark'], [(22, 32), (22, 38)]), (AZURE['dark'], [(16, 29), (16, 33)]))
    d = pen(image)
    gnome_eyes(d, '#5A3418', None)
    gnome_glasses(d, GOLD['base'], GOLD['dark'])
    stroke(d, AZURE['light'], (13, 12, 17, 12))
    stroke(d, AZURE['base'], (26, 12, 30, 12))
    gnome_nose(d, TAN, '#D9805A')
    d.line((20, 29, 23, 29), fill='#5A2A28')
    return image


def gnome_male_3():
    """Young and dark, hair like a flame, a wide grin."""
    image = new(SIZE)
    shoulders(image, TEAL, 34, 16)
    neck(image, DEEP, 5)
    skin_v(image, DEEP, 34, 5, 5)
    gnome_head(image, DEEP)
    part(image, (FLAME['base'], [(13, 18), (10, 13), (12, 8), (16, 6), (19, 0), (22, 3), (25, 0), (26, 5), (31, 8), (33, 13), (30, 18), (30, 13),
                                 (26, 11), (23, 13), (20, 11), (17, 13), (14, 13)]),
         (FLAME['dark'], [(26, 5), (31, 8), (33, 13), (30, 18), (30, 13), (27, 10)]),
         (FLAME['light'], [(18, 9), (19, 3), (21, 6), (20, 10)]), (FLAME['light'], [(13, 12), (14, 9)]),
         (FLAME['dark'], [(23, 10), (24, 4)]))
    d = pen(image)
    gnome_eyes(d, '#4E9A55', FLAME['dark'])
    gnome_nose(d, DEEP, '#A5623F')
    d.rectangle((18, 28, 25, 28), fill=TOOTH)
    stroke(d, DEEP['dark'], (17, 27, 17, 27), (26, 27, 26, 27), (19, 29, 24, 29))
    ring(d, 9, 24)
    return image


def gnome_female_1():
    """Two pink puffs of hair and freckles."""
    image = new(SIZE)

    def puffs(d):
        for x, tone in ((1, ROSE['base']), (30, ROSE['dark'])):
            d.ellipse((x, 2, x + 12, 14), fill=tone)
        d.arc((3, 4, 11, 12), 170, 270, fill=ROSE['light'])
        d.arc((32, 4, 40, 12), 170, 270, fill=ROSE['base'])

    layer(image, puffs)
    shoulders(image, MOSS, 34, 15)
    neck(image, PALE, 4)
    skin_v(image, PALE, 34, 5, 4)
    gnome_head(image, PALE)
    part(image, (ROSE['base'], [(12, 18), (12, 11), (16, 6), (27, 6), (31, 11), (31, 18), (29, 14), (25, 11), (21, 13), (16, 13), (14, 15)]),
         (ROSE['dark'], [(27, 6), (31, 11), (31, 18), (29, 14), (26, 10)]), (ROSE['light'], [(14, 11), (18, 8)]),
         (ROSE['light'], [(17, 11), (20, 9)]))
    d = pen(image)
    for x in (12, 29):
        d.rectangle((x, 7, x + 2, 9), fill=GOLD['base'])
    gnome_eyes(d, '#7A55B0', ROSE['dark'], True)
    gnome_nose(d, PALE, '#F2A08A')
    stroke(d, PALE['shade'], (15, 22), (16, 24), (14, 23), (28, 22), (27, 24))
    mouth(d, PALE['lips'], PALE['lips'], y=28)
    return image


def gnome_female_2():
    """Dark skin, a thick turquoise bob with a clip."""
    image = new(SIZE)
    part(image, (AQUA['dark'], [(8, 14), (14, 5), (29, 5), (35, 14), (37, 28), (31, 32), (12, 32), (6, 28)]))
    shoulders(image, WINE, 34, 15)
    neck(image, DEEP, 4)
    gnome_head(image, DEEP, ears=False)
    part(image, (AQUA['base'], [(8, 30), (5, 27), (7, 13), (12, 6), (19, 3), (27, 4), (33, 8), (36, 15), (38, 27), (35, 30), (31, 29), (31, 17),
                                (29, 14), (14, 14), (12, 17), (12, 29)]),
         (AQUA['dark'], [(27, 4), (33, 8), (36, 15), (38, 27), (35, 30), (33, 29), (33, 16), (29, 9)]),
         (AQUA['light'], [(9, 15), (13, 9)]), (AQUA['light'], [(9, 18), (8, 26)]), (AQUA['light'], [(16, 9), (22, 6)]),
         (AQUA['dark'], [(18, 13), (19, 10)]), (AQUA['dark'], [(24, 13), (24, 10)]))
    d = pen(image)
    gnome_eyes(d, '#D08A2C', None, True)
    gnome_nose(d, DEEP, '#A9603F')
    mouth(d, '#B04A48', '#C9625A', y=28)
    for x, y in ((29, 7), (31, 9), (29, 11), (27, 9)):
        d.rectangle((x, y, x + 1, y + 1), fill='#F6EFE2')
    d.rectangle((29, 9, 30, 10), fill=GOLD['base'])
    ring(d, 11, 31)
    ring(d, 31, 31)
    return image


def gnome_female_3():
    """Elderly, a tall lilac swirl of hair and small glasses."""
    image = new(SIZE)

    def swirl(d):
        d.ellipse((12, 6, 33, 19), fill=LILAC['dark'])
        d.ellipse((11, 6, 30, 18), fill=LILAC['base'])
        d.ellipse((14, 1, 29, 11), fill=LILAC['dark'])
        d.ellipse((14, 1, 27, 10), fill=LILAC['base'])
        stroke(d, LILAC['light'], (13, 10, 17, 8), (17, 3, 21, 2), (16, 5, 17, 4))
        stroke(d, LILAC['dark'], (15, 10, 22, 11), (22, 5, 24, 6), (20, 6, 21, 5))

    shoulders(image, SLATE, 34, 15)
    neck(image, PALE, 4)
    part(image, (LINEN['base'], [(13, 33), (30, 33), (32, 37), (22, 40), (21, 40), (11, 37)]), (LINEN['light'], [(13, 35), (20, 37)]),
         (LINEN['dark'], [(24, 38), (31, 36)]))
    gnome_head(image, PALE)
    layer(image, swirl)
    part(image, (LILAC['base'], [(12, 18), (12, 12), (17, 9), (22, 11), (27, 9), (31, 12), (31, 18), (29, 13), (22, 12), (14, 13)]),
         (LILAC['light'], [(14, 12), (17, 10)]))
    d = pen(image)
    gnome_eyes(d, '#4C8FC0', None, True)
    gnome_glasses(d, IRON['light'], IRON['base'])
    gnome_nose(d, PALE, '#EFA088')
    stroke(d, PALE['shade'], (15, 23, 16, 24), (28, 23, 27, 24), (16, 26, 17, 27), (27, 26, 26, 27))
    mouth(d, PALE['lips'], y=28)
    ring(d, 9, 25)
    ring(d, 33, 25)
    return image


# ---------- Goblin: a wide head, huge ears, big eyes, sharp teeth ----------

def goblin_ears(image, skin, rise=0, torn=False):
    left = [(12, 15), (6, 11 - rise), (0, 9 - rise), (2, 15), (6, 20), (12, 24)]
    inner = [(11, 17), (6, 14 - rise), (3, 12 - rise), (5, 16), (11, 21)]
    right = [(32, 15), (36, 12), (37, 15), (39, 12), (41, 14), (37, 20), (31, 24)] if torn else mirror(left)
    part(image, (skin['base'], left), (skin['dark'], inner), (skin['light'], [(1, 9 - rise), (7, 12 - rise)]))
    part(image, (skin['shade'], right), (skin['dark'], [(32, 17), (37, 15), (36, 18), (32, 21)] if torn else mirror(inner)))


def goblin_head(image, skin, wide=True):
    if wide:
        points = [(9, 16), (12, 11), (17, 8), (26, 8), (31, 11), (34, 16), (34, 23), (31, 28), (25, 31), (18, 31), (12, 28), (9, 23)]
        shade = [(31, 11), (34, 16), (34, 23), (31, 28), (25, 31), (24, 29), (31, 23), (31, 15)]
    else:
        points = [(10, 16), (13, 11), (17, 9), (26, 9), (30, 11), (33, 16), (33, 22), (28, 28), (23, 31), (20, 31), (15, 28), (10, 22)]
        shade = [(30, 11), (33, 16), (33, 22), (28, 28), (23, 31), (23, 29), (30, 22), (30, 15)]
    part(image, (skin['base'], points), (skin['shade'], shade), (skin['light'], [(15, 12), (20, 10), (21, 12), (15, 14)]),
         (skin['light'], [(12, 23), (14, 24)]))


def goblin_eyes(d, white, iris, brow, lashes=False, count=2):
    for x in (13, 26)[:count]:
        d.rectangle((x, 17, x + 4, 20), fill=OUTLINE)
        d.rectangle((x, 18, x + 4, 20), fill=white)
        d.line((x + 1, 21, x + 3, 21), fill=white)
        d.rectangle((x + 1, 18, x + 3, 20), fill=iris)
        d.line((x + 2, 18, x + 2, 20), fill=OUTLINE)
        d.point((x + 1, 18), fill='#FFFFFF')
        if lashes:
            stroke(d, OUTLINE, (x - 1, 16) if x < 22 else (x + 5, 16), (x - 1, 17) if x < 22 else (x + 5, 17))
    if brow:
        stroke(d, brow, (12, 14, 17, 16), (26, 16, 31, 14))


def goblin_nose(d, skin, long=True):
    d.polygon([(20, 18), (23, 18), (25, 24), (22, 26 if long else 25), (18, 24)], fill=skin['base'])
    d.line((20, 18, 19, 23), fill=skin['light'])
    d.line((21, 19, 20, 23), fill=skin['light'])
    d.line((23, 19, 25, 24), fill=skin['shade'])
    d.line((19, 25, 24, 25), fill=skin['dark'])
    if long:
        d.line((21, 26, 23, 26), fill=skin['dark'])


def goblin_grin(d, skin, up=(15, 27), down=(18, 24), y=28, half=7):
    d.line((22 - half, y, 21 + half, y), fill=OUTLINE)
    stroke(d, OUTLINE, (21 - half, y - 1), (22 + half, y - 1))
    for x in up:
        d.line((x, y - 2, x, y - 1), fill=TOOTH)
        d.point((x + 1, y - 1), fill=TOOTH)
    for x in down:
        d.line((x, y + 1, x + 1, y + 1), fill=TOOTH)


def goblin_male_1():
    """Bright green, bald, one ear torn, a ring in the other."""
    image = new(SIZE)
    goblin_ears(image, GOBLIN_GREEN, torn=True)
    shoulders(image, LEATHER, 34, 17)
    neck(image, GOBLIN_GREEN, 5)
    skin_v(image, GOBLIN_GREEN, 34, 6, 5)
    goblin_head(image, GOBLIN_GREEN)
    d = pen(image)
    goblin_eyes(d, '#FFF2B0', '#E8A020', GOBLIN_GREEN['dark'])
    goblin_nose(d, GOBLIN_GREEN)
    goblin_grin(d, GOBLIN_GREEN)
    stroke(d, GOBLIN_GREEN['shade'], (23, 9), (26, 11), (25, 9), (28, 12))
    ring(d, 4, 18)
    return image


def goblin_male_2():
    """Ochre skin, a black topknot, a patch on the eye."""
    image = new(SIZE)
    part(image, (RAVEN['base'], [(19, 9), (18, 4), (21, 1), (26, 0), (32, 2), (36, 7), (36, 12), (33, 8), (31, 11), (29, 6), (25, 9)]),
         (RAVEN['light'], [(21, 3), (26, 1)]), (RAVEN['light'], [(22, 5), (27, 3)]), (RAVEN['dark'], [(30, 4), (34, 8)]))
    goblin_ears(image, GOBLIN_OCHRE, 3)
    shoulders(image, SLATE, 34, 17)
    neck(image, GOBLIN_OCHRE, 5)
    collar(image, SLATE, 33)
    goblin_head(image, GOBLIN_OCHRE)
    d = pen(image)
    d.rectangle((18, 7, 25, 9), fill=RAVEN['base'])
    d.line((18, 8, 25, 8), fill=WINE['light'])
    goblin_eyes(d, '#FFF6DC', '#C23A2E', RAVEN['dark'], count=1)
    stroke(d, OUTLINE, (15, 10, 33, 20))
    d.rectangle((25, 16, 30, 21), fill=OUTLINE)
    stroke(d, '#5A4650', (26, 17, 28, 17))
    goblin_nose(d, GOBLIN_OCHRE)
    goblin_grin(d, GOBLIN_OCHRE, up=(17, 25), down=(15, 20, 27))
    return image


def goblin_male_3():
    """Old and olive, white tufts, bushy brows, a wart."""
    image = new(SIZE)
    goblin_ears(image, GOBLIN_OLIVE, -3)
    shoulders(image, WINE, 34, 16)
    neck(image, GOBLIN_OLIVE, 5)
    goblin_head(image, GOBLIN_OLIVE)
    tuft = [(9, 17), (6, 14), (8, 12), (6, 8), (11, 8), (14, 5), (14, 11), (11, 13)]
    part(image, (SILVER['light'], tuft), (SILVER['base'], [(8, 14), (11, 9)]))
    part(image, (SILVER['base'], mirror(tuft)), (SILVER['dark'], mirror([(8, 14), (11, 9)])))
    beard = [(17, 30), (26, 30), (25, 35), (22, 41), (20, 37)]
    part(image, (SILVER['base'], beard), (SILVER['light'], [(19, 31), (21, 36)]), (SILVER['dark'], [(25, 31), (22, 39)]))
    d = pen(image)
    goblin_eyes(d, '#F3E9C0', '#7FA0A8', None)
    brow = [(11, 14), (12, 13), (18, 16), (18, 17), (12, 16), (10, 17)]
    both(d, brow, SILVER['light'], SILVER['base'])
    goblin_nose(d, GOBLIN_OLIVE)
    d.point((20, 21), fill=GOBLIN_OLIVE['dark'])
    goblin_grin(d, GOBLIN_OLIVE, up=(16,), down=(25,))
    stroke(d, GOBLIN_OLIVE['shade'], (18, 11, 25, 11), (19, 13, 24, 13), (12, 25, 13, 27), (30, 25, 29, 27))
    return image


def goblin_female_1():
    """Green, two red tails of hair that stick up."""
    image = new(SIZE)
    tail = [(17, 10), (12, 8), (9, 9), (8, 6), (3, 6), (6, 3), (4, 0), (9, 1), (12, 0), (13, 3), (18, 6)]
    part(image, (WINE['base'], tail), (WINE['light'], [(7, 3), (12, 5)]))
    part(image, (WINE['dark'], mirror(tail)), (WINE['base'], mirror([(7, 3), (12, 5)])))
    for x, tone in ((13, GOLD['light']), (28, GOLD['base'])):
        pen(image).rectangle((x, 5, x + 2, 8), fill=tone)
    goblin_ears(image, GOBLIN_GREEN)
    shoulders(image, LINEN, 34, 15)
    neck(image, GOBLIN_GREEN, 4)
    skin_v(image, GOBLIN_GREEN, 34, 6, 4)
    goblin_head(image, GOBLIN_GREEN, False)
    part(image, (WINE['base'], [(12, 15), (13, 10), (17, 6), (26, 6), (30, 10), (31, 15), (27, 12), (22, 10), (18, 13), (15, 12)]),
         (WINE['light'], [(15, 10), (19, 7)]), (WINE['dark'], [(27, 8), (30, 13)]), (WINE['dark'], [(21, 9), (21, 6)]))
    d = pen(image)
    goblin_eyes(d, '#FFF6DC', '#E07A28', None, True)
    stroke(d, WINE['dark'], (13, 15, 17, 15), (26, 15, 30, 15))
    goblin_nose(d, GOBLIN_GREEN, False)
    goblin_grin(d, GOBLIN_GREEN, up=(17, 25), down=(), y=28, half=5)
    stroke(d, GOBLIN_GREEN['shade'], (15, 24), (17, 25), (27, 24), (29, 24))
    ring(d, 5, 19)
    ring(d, 37, 19)
    return image


def goblin_female_2():
    """Ochre skin, a spotted headscarf and a black fringe."""
    image = new(SIZE)
    goblin_ears(image, GOBLIN_OCHRE, -2)
    part(image, (RAVEN['base'], [(10, 16), (33, 16), (35, 31), (28, 34), (15, 34), (8, 31)]), (RAVEN['light'], [(10, 25), (10, 30)]),
         (RAVEN['dark'], [(33, 24), (35, 31), (28, 34), (22, 34)]))
    shoulders(image, MOSS, 34, 15)
    neck(image, GOBLIN_OCHRE, 4)
    goblin_head(image, GOBLIN_OCHRE, False)
    part(image, (RAVEN['base'], [(10, 18), (12, 11), (30, 11), (33, 18), (28, 15), (25, 16), (22, 14), (18, 16), (14, 15)]),
         (RAVEN['light'], [(14, 14), (17, 13)]))
    part(image, (TEAL['base'], [(9, 14), (11, 8), (16, 4), (27, 4), (32, 8), (34, 14), (28, 11), (15, 11)]),
         (TEAL['light'], [(12, 10), (17, 5), (20, 5), (13, 11)]), (TEAL['dark'], [(27, 4), (32, 8), (34, 14), (30, 11)]))
    part(image, (TEAL['base'], [(32, 9), (36, 5), (39, 7), (36, 10), (39, 13), (35, 14)]), (TEAL['dark'], [(34, 10), (37, 12)]))
    d = pen(image)
    for x, y in ((18, 8), (22, 6), (25, 9), (14, 10), (29, 8)):
        d.point((x, y), fill='#F6EFE2')
    goblin_eyes(d, '#FFF6DC', '#6FAE3C', None, True)
    goblin_nose(d, GOBLIN_OCHRE, False)
    goblin_grin(d, GOBLIN_OCHRE, up=(26,), down=(18,), half=5)
    d.point((28, 24), fill=GOBLIN_OCHRE['dark'])
    return image


def goblin_female_3():
    """Jade skin, a plum mohawk, a ring in the nose and a scar."""
    image = new(SIZE)
    goblin_ears(image, GOBLIN_JADE, 4)
    shoulders(image, LEATHER, 34, 16)
    neck(image, GOBLIN_JADE, 4)
    part(image, (FUR['base'], [(8, 37), (14, 33), (29, 33), (35, 37), (30, 40), (22, 41), (13, 40)]), (FUR['light'], [(14, 35), (15, 38)]),
         (FUR['light'], [(20, 36), (20, 39)]), (FUR['dark'], [(17, 35), (17, 39)]), (FUR['dark'], [(25, 36), (25, 39)]),
         (FUR['dark'], [(30, 35), (30, 38)]))
    goblin_head(image, GOBLIN_JADE, False)
    part(image, (PLUM['base'], [(17, 14), (16, 7), (13, 3), (18, 3), (19, 0), (23, 2), (27, 0), (27, 4), (31, 5), (27, 9), (26, 13), (22, 16)]),
         (PLUM['dark'], [(27, 4), (31, 5), (27, 9), (26, 13), (22, 16), (24, 8)]), (PLUM['light'], [(17, 5), (19, 11)]),
         (PLUM['light'], [(20, 3), (21, 8)]))
    d = pen(image)
    goblin_eyes(d, '#FFF2B0', '#D8B020', GOBLIN_JADE['dark'], True)
    goblin_nose(d, GOBLIN_JADE, False)
    stroke(d, GOLD['base'], (20, 26, 23, 26), (21, 27, 22, 27))
    goblin_grin(d, GOBLIN_JADE, up=(17, 25), down=(), y=29, half=4)
    stroke(d, GOBLIN_JADE['light'], (29, 22, 27, 27))
    return image


# ---------- Orc: a broad jaw, a heavy brow, lower tusks ----------

def orc_head(image, skin, man=True):
    ear = [(12, 17), (7, 13), (8, 20), (12, 23)]
    part(image, (skin['base'], ear), (skin['dark'], [(9, 16), (11, 20)]))
    part(image, (skin['shade'], mirror(ear)), (skin['dark'], mirror([(9, 16), (11, 20)])))
    if man:
        points = [(12, 9), (16, 6), (27, 6), (31, 9), (31, 19), (33, 25), (31, 30), (26, 33), (17, 33), (12, 30), (10, 25), (12, 19)]
        shade = [(31, 9), (31, 19), (33, 25), (31, 30), (26, 33), (25, 31), (30, 26), (28, 19), (29, 9)]
    else:
        points = [(12, 10), (16, 7), (27, 7), (31, 10), (31, 20), (31, 25), (28, 29), (24, 32), (19, 32), (15, 29), (12, 25), (12, 20)]
        shade = [(31, 10), (31, 25), (28, 29), (24, 32), (24, 30), (29, 25), (28, 19), (29, 10)]
    part(image, (skin['base'], points), (skin['shade'], shade), (skin['light'], [(16, 9), (21, 9), (21, 11), (15, 11)]),
         (skin['light'], [(14, 23), (16, 24)]))


def orc_face(d, skin, iris, brow, man=True, tusks=(4, 4), lashes=False, chin=True):
    # The shadow of the brow, then the eyes deep under it.
    y = 16 if man else 17
    if man:
        d.rectangle((14, y - 1, 29, y), fill=skin['shade'])
        d.line((14, y - 2, 28, y - 2), fill=skin['light'])
    for x in (15, 25):
        d.rectangle((x, y + 1, x + 3, y + 3), fill=skin['shade'] if man else skin['base'])
        d.line((x, y + 1, x + 3, y + 1), fill=OUTLINE)
        d.line((x, y + 2, x + 3, y + 2), fill='#F6E8B8')
        d.point((x + 2 if x < 22 else x + 1, y + 2), fill=iris)
        if not man:
            d.line((x + 1, y + 3, x + 2, y + 3), fill='#F6E8B8')
            d.point((x + 2 if x < 22 else x + 1, y + 3), fill=OUTLINE)
    if lashes:
        stroke(d, OUTLINE, (14, y), (29, y))
    if brow:
        stroke(d, brow, (14, y - 1, 18, y), (25, y, 29, y - 1))
    # A flat broad nose.
    d.line((21, y + 2, 21, 22), fill=skin['light'])
    d.rectangle((19, 22, 24, 24), fill=skin['base'])
    d.line((19, 22, 21, 22), fill=skin['light'])
    d.line((24, 22, 24, 24), fill=skin['shade'])
    stroke(d, skin['dark'], (19, 24, 20, 24), (23, 24, 24, 24), (21, 25, 22, 25))
    # The mouth and the tusks that grow up out of it.
    d.line((16, 28, 27, 28), fill=OUTLINE)
    d.line((18, 29, 25, 29), fill=skin['lips'])
    if chin:
        d.line((18, 31, 24, 31), fill=skin['shade'])
    for x, height in ((16, tusks[0]), (26, tusks[1])):
        if height:
            d.rectangle((x - 1, 28 - height, x + 2, 28), fill=skin['dark'])
            d.rectangle((x, 29 - height, x + 1, 28), fill=TOOTH)
            d.line((x + 1, 30 - height, x + 1, 28), fill=TOOTH_DARK)


def orc_male_1():
    """Bald with a black topknot and an old scar."""
    image = new(SIZE)
    part(image, (RAVEN['base'], [(18, 8), (17, 3), (20, 0), (27, 1), (33, 6), (34, 14), (31, 11), (28, 6), (25, 8)]),
         (RAVEN['light'], [(20, 2), (24, 2)]), (RAVEN['dark'], [(29, 5), (32, 9)]))
    shoulders(image, LEATHER, 31, 21)
    neck(image, ORC_GREEN, 8)
    part(image, (FUR['base'], [(2, 39), (8, 33), (14, 33), (22, 40), (30, 33), (36, 33), (41, 39), (38, 43), (5, 43)]),
         *[(FUR['dark'], [(x, 37), (x + 1, 41)]) for x in (7, 12, 31, 36)], *[(FUR['light'], [(x, 36), (x, 39)]) for x in (9, 14, 29)])
    orc_head(image, ORC_GREEN)
    d = pen(image)
    d.rectangle((18, 5, 25, 7), fill=RAVEN['base'])
    d.line((18, 6, 25, 6), fill=GOLD['base'])
    orc_face(d, ORC_GREEN, '#B03A28', None)
    stroke(d, '#C9D2B0', (28, 11, 26, 15), (26, 20, 25, 23))
    return image


def orc_male_2():
    """Grey skin, a thick braided beard, a golden ring on the tusk."""
    image = new(SIZE)
    part(image, (CHESTNUT['dark'], [(9, 11), (14, 3), (29, 3), (34, 11), (36, 32), (30, 36), (13, 36), (7, 32)]))
    shoulders(image, WINE, 32, 21)
    neck(image, ORC_GREY, 8)
    orc_head(image, ORC_GREY)
    part(image, (CHESTNUT['base'], [(11, 15), (10, 9), (15, 3), (28, 3), (33, 9), (32, 15), (29, 9), (22, 7), (14, 9)]),
         (CHESTNUT['dark'], [(28, 3), (33, 9), (32, 15), (29, 9)]), (CHESTNUT['light'], [(13, 8), (17, 5)]),
         (CHESTNUT['light'], [(18, 6), (22, 4)]))
    part(image, (CHESTNUT['base'], [(10, 23), (13, 28), (17, 30), (26, 30), (30, 28), (33, 23), (33, 31), (27, 36), (16, 36), (10, 31)]),
         (CHESTNUT['dark'], [(33, 23), (33, 31), (27, 36), (24, 36), (30, 29)]), (CHESTNUT['light'], [(12, 28), (15, 33)]),
         (CHESTNUT['light'], [(18, 32), (18, 35)]))
    for x, tone, line in ((17, 'base', 'light'), (26, 'dark', 'base')):
        part(image, (CHESTNUT[tone], [(x - 2, 35), (x + 2, 35), (x + 1, 42), (x - 1, 42)]), (CHESTNUT[line], [(x - 1, 36), (x, 37)]))
        pen(image).rectangle((x - 2, 39, x + 2, 40), fill=GOLD['base'])
    d = pen(image)
    orc_face(d, ORC_GREY, '#D8902C', CHESTNUT['dark'], tusks=(5, 5), chin=False)
    d.rectangle((26, 26, 27, 26), fill=GOLD['base'])
    return image


def orc_male_3():
    """An old one: grey mane, a broken tusk, painted stripes."""
    image = new(SIZE)
    part(image, (SILVER['dark'], [(8, 12), (14, 4), (29, 4), (35, 12), (38, 30), (32, 37), (11, 37), (5, 30)]))
    shoulders(image, SLATE, 32, 21)
    neck(image, ORC_MOSS, 8)
    collar(image, SLATE, 33)
    orc_head(image, ORC_MOSS)
    part(image, (SILVER['base'], [(11, 32), (6, 32), (4, 26), (7, 12), (12, 5), (19, 2), (22, 7), (15, 10), (12, 16), (10, 24)]),
         (SILVER['light'], [(8, 14), (13, 7)]), (SILVER['light'], [(7, 18), (6, 27)]), (SILVER['dark'], [(10, 15), (8, 28)]))
    part(image, (SILVER['base'], mirror([(11, 32), (6, 32), (4, 26), (7, 12), (12, 5), (19, 2), (22, 7), (15, 10), (12, 16), (10, 24)])),
         (SILVER['dark'], mirror([(6, 32), (4, 26), (7, 12), (12, 5), (9, 14), (8, 32)])))
    d = pen(image)
    orc_face(d, ORC_MOSS, '#7FA0A8', SILVER['base'], tusks=(4, 2))
    stroke(d, ORC_MOSS['shade'], (17, 12, 26, 12), (18, 10, 25, 10))
    stroke(d, '#C8503C', (13, 22, 13, 26), (15, 22, 15, 24), (28, 22, 28, 24), (30, 22, 30, 26))
    return image


def orc_female_1():
    """Green, two heavy black braids with golden rings."""
    image = new(SIZE)
    part(image, (RAVEN['dark'], [(10, 11), (15, 4), (28, 4), (33, 11), (34, 25), (9, 25)]))
    shoulders(image, RUST, 32, 19)
    neck(image, ORC_GREEN, 6)
    skin_v(image, ORC_GREEN, 33, 7, 5)
    orc_head(image, ORC_GREEN, False)
    part(image, (RAVEN['base'], [(11, 19), (10, 11), (15, 4), (21, 2), (28, 4), (33, 11), (32, 19), (30, 13), (22, 7), (21, 7), (13, 13)]),
         (RAVEN['dark'], [(28, 4), (33, 11), (32, 19), (30, 13), (26, 8)]), (RAVEN['light'], [(12, 11), (16, 6)]),
         (RAVEN['light'], [(15, 9), (19, 5)]))

    def braid(x, tone, line):
        def draw(d):
            for y in (22, 26, 30, 34):
                d.ellipse((x - 2, y, x + 3, y + 5), fill=RAVEN[tone])
                d.line((x - 1, y + 1, x, y + 2), fill=RAVEN[line])
            d.rectangle((x - 2, 38, x + 3, 39), fill=GOLD['base'])
            d.polygon([(x - 2, 40), (x + 3, 40), (x + 1, 43), (x, 43)], fill=RAVEN[tone])

        layer(image, draw)

    braid(7, 'base', 'light')
    braid(35, 'dark', 'base')
    d = pen(image)
    orc_face(d, ORC_GREEN, '#D8902C', RAVEN['dark'], False, (3, 3), True)
    return image


def orc_female_2():
    """Grey skin, white hair shaved on one side, a stripe of paint over the eyes."""
    image = new(SIZE)
    shoulders(image, MOSS, 32, 19)
    neck(image, ORC_DUSK, 6)
    orc_head(image, ORC_DUSK, False)
    d = pen(image)
    d.rectangle((13, 17, 30, 21), fill='#8E2F34')
    orc_face(d, ORC_DUSK, '#4C8FC0', None, False, (3, 3), True)
    stroke(d, SILVER['base'], (14, 15, 18, 15), (25, 15, 29, 15))
    stroke(d, ORC_DUSK['dark'], (12, 12), (14, 10), (13, 14), (15, 12), (16, 9), (17, 11))
    part(image, (SILVER['light'], [(17, 10), (16, 5), (20, 2), (28, 2), (34, 7), (37, 15), (37, 28), (34, 33), (32, 29), (32, 17), (28, 11), (22, 9)]),
         (SILVER['base'], [(28, 2), (34, 7), (37, 15), (37, 28), (34, 33), (34, 17), (30, 9)]),
         (SILVER['dark'], [(24, 8), (30, 13)]), (SILVER['base'], [(20, 6), (26, 6)]), (SILVER['dark'], [(35, 17), (35, 29)]))
    ring(d, 8, 20)
    ring(d, 8, 16)
    return image


def orc_female_3():
    """Moss skin, dark red locks with beads, a bone necklace."""
    image = new(SIZE)
    part(image, (WINE['dark'], [(9, 12), (14, 4), (29, 4), (34, 12), (35, 28), (8, 28)]))
    shoulders(image, LINEN, 32, 19)
    neck(image, ORC_MOSS, 6)
    skin_v(image, ORC_MOSS, 33, 8, 5)
    orc_head(image, ORC_MOSS, False)

    def locks(d):
        for i, (x, end) in enumerate(((10, 24), (4, 31), (7, 35), (31, 24), (37, 31), (34, 35))):
            left = x < 20
            top = x + 4 if left else x - 2
            d.polygon([(top, 9), (top + 2, 9), (x + 2, 17), (x + 2, end), (x, end), (x, 15)], fill=WINE['base' if left else 'dark'])
            d.line((x if left else x + 1, 16, x if left else x + 1, end), fill=WINE['light' if left else 'base'])
            d.line((x + 2, 17, x + 2, end), fill=WINE['dark'] if left else '#3E1220')
            d.rectangle((x, end - 4, x + 2, end - 3), fill=(TOOTH, GOLD['base'], AQUA['base'])[i % 3])

    layer(image, locks)
    part(image, (WINE['base'], [(11, 14), (11, 9), (16, 3), (27, 3), (32, 9), (32, 14), (27, 10), (16, 10)]),
         (WINE['dark'], [(27, 3), (32, 9), (32, 14), (27, 10)]), (WINE['light'], [(14, 8), (17, 5)]), (WINE['light'], [(19, 8), (20, 4)]),
         (WINE['dark'], [(23, 9), (23, 5)]))
    d = pen(image)
    orc_face(d, ORC_MOSS, '#5FA04A', WINE['dark'], False, (4, 4), True)
    for x, y in ((15, 34), (18, 36), (21, 37), (24, 36), (27, 34)):
        d.rectangle((x, y, x + 1, y + 2), fill=TOOTH)
        d.point((x + 1, y + 2), fill=TOOTH_DARK)
    return image


# ---------- Elf: a narrow face, long ears, calm eyes ----------

def elf_ears(image, skin, spread=0):
    ear = [(14, 23), (11, 21), (7, 14), (3 - spread, 8 + spread), (10, 12), (14, 17)]
    fold = [(12, 19), (7 - spread // 2, 12 + spread // 2)]
    part(image, (skin['base'], ear), (skin['shade'], fold), (skin['light'], [(5, 10 + spread), (10, 13)]))
    part(image, (skin['shade'], mirror(ear)), (skin['dark'], mirror(fold)))


def elf_head(image, skin, man=True):
    chin = 31 if man else 30
    points = [(14, 10), (29, 10), (29, 21), (27, 26), (24, chin), (19, chin), (16, 26), (14, 21)]
    if man:
        points = [(14, 10), (29, 10), (29, 22), (28, 27), (24, chin), (19, chin), (15, 27), (14, 22)]
    part(image, (skin['base'], points), (skin['shade'], [(29, 11), points[2], points[3], points[4], (24, chin - 2), (27, 22), (27, 12)]),
         (skin['light'], [(17, 12), (22, 12)]), (skin['light'], [(17, 13), (21, 13)]))
    d = pen(image)
    d.line((15, 23, 17, 23), fill=skin['light'])
    d.line((16, 25, 16, 26), fill=skin['shade'])


def elf_face(d, skin, iris, brow, man=True):
    """Almond eyes: the outer corner is higher."""
    for x, inner, outer in ((16, 18, 15), (25, 25, 28)):
        d.line((x, 19, x + 2, 19), fill='#F6EFE2')
        d.line((x, 20, x + 2, 20), fill='#F6EFE2')
        d.line((x + 1, 19, x + 1, 20), fill=iris)
        d.point((x + 1, 20), fill=OUTLINE)
        d.line((x, 18, x + 2, 18), fill=OUTLINE)
        d.point((outer, 17 if not man else 18), fill=OUTLINE)
        d.point((outer, 20), fill=skin['shade'])
    stroke(d, brow, (15, 15, 18, 16), (25, 16, 28, 15))
    d.line((21, 18, 21, 23), fill=skin['light'])
    d.line((22, 20, 22, 23), fill=skin['shade'])
    d.line((21, 24, 22, 24), fill=skin['dark'])
    if man:
        d.line((20, 27, 23, 27), fill=skin['lips'])
        d.line((21, 29, 22, 29), fill=skin['shade'])
    else:
        mouth(d, skin['lips'], skin['lips'], y=26)


def elf_male_1():
    """Straight golden hair down to the chest."""
    image = new(SIZE)
    part(image, (STRAW['dark'], [(11, 10), (16, 4), (27, 4), (32, 10), (33, 38), (10, 38)]))
    shoulders(image, MOSS, 33, 18)
    neck(image, PALE, 5)
    collar(image, MOSS, 32)
    elf_head(image, PALE)
    lock = [(21, 7), (17, 10), (14, 17), (13, 26), (14, 38), (9, 41), (8, 36), (10, 24), (10, 12), (14, 5), (21, 3)]
    part(image, (STRAW['base'], lock), (STRAW['light'], [(12, 12), (16, 6)]), (STRAW['light'], [(11, 18), (10, 36)]),
         (STRAW['dark'], [(13, 28), (12, 37)]))
    part(image, (STRAW['base'], mirror(lock)), (STRAW['dark'], mirror([(8, 36), (10, 24), (10, 12), (14, 5), (12, 14), (11, 39), (9, 41)])),
         (STRAW['light'], [(23, 5), (28, 9)]))
    elf_ears(image, PALE)
    elf_face(pen(image), PALE, '#4E9A55', STRAW['dark'])
    return image


def elf_male_2():
    """Dark skin, silver hair pulled back, wise wrinkles."""
    image = new(SIZE)
    part(image, (SILVER['dark'], [(17, 6), (26, 6), (33, 14), (35, 30), (37, 41), (30, 41), (28, 20)]), (SILVER['base'], [(34, 26), (35, 38)]))
    elf_ears(image, DEEP, 2)
    shoulders(image, WINE, 33, 18)
    neck(image, DEEP, 5)
    part(image, (WINE['light'], [(13, 30), (17, 32), (21, 38), (17, 40), (12, 35)]), (WINE['dark'], mirror([(13, 30), (17, 32), (21, 38), (17, 40), (12, 35)])))
    elf_head(image, DEEP)
    part(image, (SILVER['base'], [(13, 18), (12, 10), (16, 4), (22, 2), (28, 4), (31, 10), (30, 18), (28, 12), (24, 9), (19, 9), (15, 12)]),
         (SILVER['dark'], [(28, 4), (31, 10), (30, 18), (28, 12), (25, 7)]), (SILVER['light'], [(14, 10), (18, 5)]),
         (SILVER['light'], [(18, 8), (21, 4)]), (SILVER['dark'], [(22, 8), (24, 4)]))
    d = pen(image)
    elf_face(d, DEEP, '#D0A040', SILVER['base'])
    stroke(d, DEEP['shade'], (18, 13, 24, 13), (15, 22, 16, 22), (27, 22, 28, 22), (18, 25, 17, 27), (25, 25, 26, 27))
    ring(d, 11, 22)
    return image


def elf_male_3():
    """Chestnut hair, a leather headband, a short beard."""
    image = new(SIZE)
    part(image, (CHESTNUT['dark'], [(10, 11), (15, 4), (28, 4), (33, 11), (34, 32), (9, 32)]))
    shoulders(image, SLATE, 33, 18)
    neck(image, TAN, 5)
    skin_v(image, TAN, 33, 6, 6)
    elf_head(image, TAN)
    d = pen(image)
    both(d, [(14, 23), (16, 26), (19, 28), (21, 28), (21, 31), (19, 31), (15, 28)], CHESTNUT['base'], CHESTNUT['dark'])
    lock = [(21, 9), (16, 10), (14, 16), (13, 22), (14, 29), (11, 34), (9, 29), (8, 22), (10, 11), (15, 4), (21, 3)]
    part(image, (CHESTNUT['base'], lock), (CHESTNUT['light'], [(12, 11), (16, 6)]), (CHESTNUT['light'], [(10, 18), (10, 27)]))
    part(image, (CHESTNUT['base'], mirror(lock)), (CHESTNUT['dark'], mirror([(8, 22), (10, 11), (15, 4), (13, 13), (11, 34), (9, 29)])))
    part(image, (LINEN['base'], [(11, 11), (32, 11), (32, 13), (11, 13)]), (LINEN['light'], [(12, 11), (22, 11)]))
    elf_ears(image, TAN)
    d = pen(image)
    elf_face(d, TAN, '#4C8FC0', CHESTNUT['dark'])
    d.rectangle((21, 11, 22, 13), fill=TEAL['light'])
    return image


def elf_female_1():
    """Long black hair and a thin silver band with a green stone."""
    image = new(SIZE)
    part(image, (RAVEN['dark'], [(11, 10), (16, 3), (27, 3), (32, 10), (35, 39), (8, 39)]))
    shoulders(image, TEAL, 34, 16)
    neck(image, PALE, 4)
    skin_v(image, PALE, 34, 6, 4)
    elf_head(image, PALE, False)
    lock = [(21, 6), (17, 10), (14, 16), (12, 22), (13, 30), (12, 40), (7, 42), (6, 36), (9, 24), (10, 11), (15, 4), (21, 2)]
    part(image, (RAVEN['base'], lock), (RAVEN['light'], [(12, 11), (16, 6)]), (RAVEN['light'], [(10, 20), (8, 34)]),
         (RAVEN['dark'], [(12, 28), (11, 38)]))
    part(image, (RAVEN['base'], mirror(lock)), (RAVEN['dark'], mirror([(6, 36), (9, 24), (10, 11), (15, 4), (12, 14), (10, 26), (8, 41)])))
    elf_ears(image, PALE)
    d = pen(image)
    stroke(d, IRON['light'], (14, 12, 18, 11), (19, 11, 21, 13))
    stroke(d, IRON['base'], (22, 13, 24, 11), (25, 11, 29, 12))
    d.rectangle((21, 13, 22, 14), fill=LIME['base'])
    elf_face(d, PALE, '#3E8E6A', RAVEN['dark'], False)
    return image


def elf_female_2():
    """Dark skin, platinum hair in a braided crown."""
    image = new(SIZE)
    elf_ears(image, DEEP, 1)
    shoulders(image, LILAC, 34, 16)
    neck(image, DEEP, 4)
    skin_v(image, DEEP, 34, 8, 5)
    elf_head(image, DEEP, False)
    part(image, (PLATINUM['base'], [(13, 20), (12, 12), (16, 7), (27, 7), (31, 12), (30, 20), (28, 14), (22, 10), (15, 14)]),
         (PLATINUM['dark'], [(27, 8), (31, 12), (30, 20), (28, 14)]), (PLATINUM['light'], [(15, 12), (19, 9)]))

    def crown(d):
        for i, (x, y) in enumerate(((10, 7), (13, 4), (17, 2), (21, 1), (25, 2), (29, 4), (32, 7))):
            d.ellipse((x - 1, y, x + 3, y + 4), fill=PLATINUM['base'] if i < 5 else PLATINUM['dark'])
            d.line((x, y + 1, x + 1, y + 1), fill=PLATINUM['light'] if i < 5 else PLATINUM['base'])
            d.line((x + 2, y + 3, x + 3, y + 2), fill=PLATINUM['dark'] if i < 5 else '#7C705A')

    layer(image, crown)
    d = pen(image)
    elf_face(d, DEEP, '#9A7BE0', PLATINUM['dark'], False)
    ring(d, 11, 22)
    ring(d, 31, 22)
    stroke(d, GOLD['base'], (16, 35, 20, 38), (23, 38, 27, 35))
    d.rectangle((21, 38, 22, 40), fill=AQUA['base'])
    return image


def elf_female_3():
    """Tanned, a copper side braid, painted leaves on the cheek."""
    image = new(SIZE)
    part(image, (GINGER['dark'], [(11, 10), (16, 4), (27, 4), (32, 10), (32, 28), (12, 28)]))
    shoulders(image, LEATHER, 34, 16)
    neck(image, TAN, 4)
    collar(image, LINEN, 33)
    elf_head(image, TAN, False)
    part(image, (GINGER['base'], [(11, 21), (10, 11), (15, 4), (22, 2), (29, 4), (33, 11), (32, 22), (29, 22), (29, 15), (26, 9), (22, 13), (17, 15),
                                  (14, 16), (13, 22)]),
         (GINGER['dark'], [(29, 4), (33, 11), (32, 22), (30, 21), (30, 12), (26, 6)]), (GINGER['light'], [(12, 12), (17, 6)]),
         (GINGER['light'], [(15, 13), (22, 7)]), (GINGER['dark'], [(18, 13), (25, 8)]))
    elf_ears(image, TAN, 2)

    def braid(d):
        for i, y in enumerate((24, 28, 32, 36)):
            x = 30 - i % 2
            d.ellipse((x, y, x + 6, y + 5), fill=GINGER['base'])
            d.line((x + 1, y + 1, x + 3, y + 2), fill=GINGER['light'])
            d.line((x + 2, y + 5, x + 6, y + 3), fill=GINGER['dark'])
        d.rectangle((30, 40, 34, 41), fill=AQUA['base'])
        d.line((30, 42, 34, 43), fill=GINGER['base'])

    layer(image, braid)
    d = pen(image)
    elf_face(d, TAN, '#4C8FC0', GINGER['dark'], False)
    stroke(d, MOSS['base'], (16, 22, 18, 24), (16, 24), (18, 22))
    return image


# ---------- Tengu: a crow head turned to the left ----------

def tengu_body(image, feather, cloth, slim=False):
    half = 17 if slim else 20
    shoulders(image, cloth, 34, half)
    x0, x1 = (15, 32) if slim else (13, 35)
    part(image, (feather['base'], [(17, 20), (32, 20), (x1, 32), (x1 + 1, 35), (x1 - 3, 35), (x1 - 4, 39), (x1 - 8, 36), (22, 41), (19, 36), (x0, 38), (x0, 34)]),
         (feather['dark'], [(32, 20), (x1, 32), (x1 + 1, 35), (x1 - 3, 35), (x1 - 4, 39), (x1 - 7, 34), (28, 24)]),
         (feather['light'], [(x0 + 2, 34), (x0 + 3, 31)]), (feather['light'], [(20, 37), (20, 33)]),
         (feather['light'], [(25, 34), (25, 31)]), (feather['shade'], [(22, 36), (23, 32)]))


def tengu_head(image, feather, face=None):
    part(image, (feather['base'], [(13, 14), (15, 9), (19, 6), (26, 6), (31, 9), (34, 15), (34, 22), (31, 27), (26, 30), (18, 29), (14, 25), (12, 20)]),
         (feather['shade'], [(31, 9), (34, 15), (34, 22), (31, 27), (26, 30), (25, 27), (30, 21), (29, 12)]),
         (feather['light'], [(17, 9), (20, 7), (24, 7), (22, 9), (18, 11)]))
    d = pen(image)
    # Small feathers of the cheek.
    stroke(d, feather['dark'], (27, 21, 28, 22), (30, 18, 31, 19), (24, 26, 25, 27), (28, 25, 29, 25))
    stroke(d, feather['light'], (26, 11, 27, 12), (25, 23, 26, 24), (21, 25, 22, 26))
    if face:
        d.polygon([(16, 13), (23, 12), (27, 15), (27, 19), (22, 22), (16, 21)], fill=face)


def tengu_beak(image, tone, long=0, hook=True):
    tip = 3 - long
    part(image, (tone['dark'], [(17, 23), (tip + 5, 25), (tip + 7, 27), (17, 28)]), (tone['base'], [(tip + 7, 26), (16, 26)]))
    part(image, (tone['base'], [(18, 15), (13, 15), (tip + 4, 18), (tip, 23), (tip, 28 if hook else 25), (tip + 3, 25), (18, 24)]),
         (tone['light'], [(17, 16), (13, 16), (tip + 5, 19), (tip + 2, 22), (12, 19)]),
         (tone['dark'], [(tip + 4, 24), (17, 23)]))
    d = pen(image)
    d.line((12, 19, 14, 19), fill=OUTLINE)


def tengu_eye(d, iris, lid):
    d.rectangle((20, 15, 25, 18), fill=OUTLINE)
    d.rectangle((21, 14, 24, 19), fill=OUTLINE)
    d.rectangle((21, 15, 24, 18), fill=iris)
    d.rectangle((22, 16, 23, 17), fill=OUTLINE)
    d.point((22, 16), fill='#FFFFFF')
    d.line((20, 13, 25, 13), fill=lid)


def tengu_male_1():
    """Black as a crow, a ruffled crest and a scarred beak."""
    image = new(SIZE)
    part(image, (CROW['base'], [(18, 9), (17, 3), (21, 5), (23, 0), (26, 4), (31, 1), (31, 6), (37, 6), (34, 10), (38, 13), (32, 16)]),
         (CROW['dark'], [(31, 6), (37, 6), (34, 10), (38, 13), (32, 16)]), (CROW['light'], [(23, 2), (24, 6)]), (CROW['light'], [(30, 3), (29, 7)]))
    tengu_body(image, CROW, LEATHER)
    tengu_head(image, CROW)
    tengu_beak(image, BEAK_DARK)
    d = pen(image)
    tengu_eye(d, '#F0A828', CROW['light'])
    stroke(d, OUTLINE, (9, 18, 11, 21))
    return image


def tengu_male_2():
    """Brown with a pale face, a bone beak and a red neckerchief."""
    image = new(SIZE)
    part(image, (UMBER['shade'], [(24, 8), (31, 6), (39, 8), (35, 11), (40, 15), (35, 17), (38, 22), (32, 22)]), (UMBER['light'], [(30, 9), (35, 9)]),
         (UMBER['light'], [(32, 14), (36, 15)]))
    tengu_body(image, UMBER, MOSS)
    part(image, (WINE['base'], [(12, 33), (18, 31), (30, 31), (36, 33), (34, 38), (24, 40), (14, 38)]), (WINE['light'], [(15, 34), (22, 36)]),
         (WINE['dark'], [(18, 38), (32, 36)]))
    tengu_head(image, UMBER, HORN['light'])
    tengu_beak(image, HORN)
    d = pen(image)
    tengu_eye(d, '#D85A2C', UMBER['dark'])
    stroke(d, UMBER['dark'], (19, 9, 20, 10), (23, 9, 24, 10))
    return image


def tengu_male_3():
    """Old and ash-grey, a tuft of feathers under the beak, a dim eye."""
    image = new(SIZE)
    part(image, (SILVER['base'], [(24, 8), (30, 4), (33, 8), (38, 10), (36, 14), (40, 19), (35, 20), (37, 26), (32, 25)]),
         (SILVER['light'], [(29, 7), (32, 10)]), (SILVER['dark'], [(34, 13), (37, 18)]))
    tengu_body(image, ASH, SLATE)
    tengu_head(image, ASH)
    part(image, (SILVER['base'], [(10, 26), (20, 25), (21, 31), (18, 33), (17, 39), (14, 34), (12, 36), (12, 30)]),
         (SILVER['light'], [(13, 28), (14, 32)]), (SILVER['dark'], [(18, 28), (17, 35)]))
    tengu_beak(image, BEAK_DARK, 1)
    d = pen(image)
    tengu_eye(d, '#C8D6DC', SILVER['light'])
    d.rectangle((18, 12, 25, 13), fill=SILVER['light'])
    stroke(d, SILVER['light'], (26, 14, 28, 15))
    stroke(d, ASH['dark'], (26, 19, 28, 20), (25, 21, 27, 22))
    return image


def tengu_female_1():
    """Blue, a neat pointed crest and a silver ring in the beak."""
    image = new(SIZE)
    part(image, (BLUEJAY['base'], [(18, 9), (22, 4), (28, 1), (37, 0), (32, 4), (40, 4), (35, 8), (40, 10), (34, 14)]), (BLUEJAY['light'], [(23, 5), (32, 1)]),
         (BLUEJAY['dark'], [(30, 7), (37, 5)]))
    tengu_body(image, BLUEJAY, LINEN, True)
    tengu_head(image, BLUEJAY, SNOW['base'])
    tengu_beak(image, BEAK_DARK, -2, False)
    d = pen(image)
    tengu_eye(d, '#FFE08A', OUTLINE)
    stroke(d, OUTLINE, (26, 14, 27, 13))
    stroke(d, SNOW['base'], (20, 27, 23, 28), (24, 28, 27, 27))
    stroke(d, IRON['light'], (11, 20), (10, 21), (12, 21), (11, 22))
    return image


def tengu_female_2():
    """White, long crest feathers with lilac tips, a string of beads."""
    image = new(SIZE)

    for tip, low, tone in (((41, 14), 15, 'shade'), ((40, 7), 12, 'base'), ((35, 1), 10, 'base')):
        x, y = tip
        part(image, (SNOW[tone], [(22, 8), (x - 4, y), tip, (x - 2, y + 4), (32, low)]), (LILAC['base'], [(x - 5, y), tip, (x - 2, y + 4)]),
             (SNOW['dark'], [(28, low - 1), (x - 5, y + 2)]))
    tengu_body(image, SNOW, PLUM, True)
    tengu_head(image, SNOW)
    tengu_beak(image, BEAK_DARK, -2, False)
    d = pen(image)
    tengu_eye(d, '#6FB8E8', SNOW['dark'])
    stroke(d, OUTLINE, (26, 14, 27, 13))
    for i, (x, y) in enumerate(((16, 31), (18, 33), (21, 34), (24, 34), (27, 33), (30, 31))):
        d.rectangle((x, y, x + 1, y + 1), fill=(AQUA['base'], GOLD['base'])[i % 2])
        d.point((x, y), fill='#FFFFFF')
    return image


def tengu_female_3():
    """Russet, feathers combed back and tied with a teal ribbon."""
    image = new(SIZE)
    part(image, (RUSSET['base'], [(26, 7), (33, 8), (39, 14), (41, 23), (39, 31), (36, 25), (33, 22), (31, 14)]), (RUSSET['light'], [(33, 10), (38, 16)]),
         (RUSSET['dark'], [(36, 17), (39, 27)]))
    tengu_body(image, RUSSET, SLATE, True)
    tengu_head(image, RUSSET, RUSSET['dark'])
    part(image, (TEAL['base'], [(30, 7), (33, 9), (35, 16), (32, 16)]), (TEAL['light'], [(31, 9), (33, 14)]))
    tengu_beak(image, BEAK_GOLD, -1, False)
    d = pen(image)
    tengu_eye(d, '#9BD05A', GOLD['light'])
    stroke(d, OUTLINE, (26, 14, 27, 13))
    stroke(d, RUSSET['light'], (21, 10, 23, 9), (18, 12, 19, 11))
    stroke(d, GOLD['base'], (17, 34, 22, 36), (23, 36, 29, 33))
    d.rectangle((21, 36, 23, 38), fill=GOLD['light'])
    return image


# ---------- Dragonborn: a scaled snout turned to the left, horns ----------

def dragon_body(image, scale, cloth, slim=False):
    shoulders(image, cloth, 34, 17 if slim else 20)
    x = 1 if slim else 0
    part(image, (scale['base'], [(17 + x, 22), (33 - x, 18), (35 - 2 * x, 30), (37 - 2 * x, 37), (26, 40), (15 + x, 37)]),
         (scale['dark'], [(33 - x, 18), (35 - 2 * x, 30), (37 - 2 * x, 37), (31, 38), (30, 28)]),
         (scale['belly'], [(17 + x, 27), (23, 27), (24, 40), (15 + x, 37)]))
    d = pen(image)
    for y in (30, 33, 36):
        d.line((17 + x, y, 23, y), fill=scale['shade'])
    stroke(d, scale['light'], (26, 31, 27, 32), (26, 35, 27, 36), (29, 33, 30, 34))


def dragon_head(image, scale, slim=False):
    """The lower jaw goes first, then the skull with the snout."""
    drop = 0 if slim else 1
    part(image, (scale['shade'], [(6, 25), (20, 24), (29, 22), (28, 28), (22, 30 + drop), (10, 29 + drop), (6, 28)]),
         (scale['belly'], [(8, 28), (20, 28), (21, 29 + drop), (10, 29 + drop)]))
    part(image, (scale['base'], [(4, 19), (7, 17), (13, 16), (17, 11), (21, 8), (28, 8), (32, 11), (34, 17), (33, 24), (29, 27), (23, 26), (18, 25),
                                 (6, 26), (3, 24), (3, 21)]),
         (scale['shade'], [(32, 11), (34, 17), (33, 24), (29, 27), (23, 26), (27, 22), (30, 17), (29, 9)]),
         (scale['light'], [(5, 19), (8, 18), (14, 17), (18, 12), (22, 9), (24, 10), (19, 14), (15, 19), (7, 20)]))
    d = pen(image)
    # The nostril and the line of the mouth.
    d.rectangle((5, 21, 6, 21), fill=OUTLINE)
    stroke(d, OUTLINE, (4, 25, 18, 25), (18, 25, 23, 23))
    # Scales of the cheek and of the snout.
    stroke(d, scale['dark'], (26, 20, 27, 21), (29, 18, 30, 19), (29, 23, 30, 24), (25, 13, 26, 14), (28, 13, 29, 14))
    stroke(d, scale['light'], (24, 19), (27, 17), (27, 24), (24, 11))
    stroke(d, scale['shade'], (10, 21, 11, 22), (13, 21, 14, 22), (8, 23), (12, 24), (16, 22, 17, 23))


def dragon_teeth(d, *places):
    for x in places:
        d.line((x, 26, x + 1, 26), fill=TOOTH)
        d.point((x, 27), fill=TOOTH)


def dragon_eye(d, scale, iris, lash=False):
    d.polygon([(17, 14), (24, 14), (24, 17), (19, 18)], fill=OUTLINE)
    d.rectangle((19, 16, 22, 17), fill=iris)
    d.line((20, 15, 20, 17), fill=OUTLINE)
    d.point((21, 16), fill='#FFFFFF')
    d.line((16, 14, 23, 12), fill=scale['light'])
    d.line((17, 14, 24, 13), fill=scale['dark'])
    if lash:
        stroke(d, OUTLINE, (25, 14), (26, 13))


def dragon_male_1():
    """Red, long horns swept back, a scar on the snout."""
    image = new(SIZE)
    part(image, (HORN['dark'], [(26, 10), (31, 5), (38, 3), (42, 4), (37, 7), (33, 12)]))
    dragon_body(image, SCALE_RED, LEATHER)
    dragon_head(image, SCALE_RED)
    part(image, (HORN['base'], [(23, 11), (25, 5), (31, 1), (38, 0), (33, 4), (30, 11)]), (HORN['light'], [(25, 8), (31, 2)]),
         (HORN['dark'], [(28, 10), (32, 4)]), (HORN['dark'], [(25, 7), (28, 8)]))
    part(image, (SCALE_RED['shade'], [(31, 18), (38, 17), (35, 21), (39, 24), (34, 25), (35, 29), (30, 26)]), (SCALE_RED['light'], [(33, 19), (36, 18)]))
    d = pen(image)
    dragon_eye(d, SCALE_RED, '#FFD040')
    dragon_teeth(d, 6, 10, 15)
    stroke(d, '#F6B89A', (11, 18, 13, 23))
    return image


def dragon_male_2():
    """Black, heavy horns curled like those of a ram."""
    image = new(SIZE)
    dragon_body(image, SCALE_BLACK, WINE)
    dragon_head(image, SCALE_BLACK)

    def horn(d):
        d.ellipse((24, 4, 40, 23), fill=HORN['base'])
        d.arc((25, 5, 39, 22), 160, 290, fill=HORN['light'])
        d.arc((24, 4, 40, 23), 300, 90, fill=HORN['dark'])
        d.arc((25, 5, 39, 22), 300, 90, fill=HORN['dark'])
        d.ellipse((29, 10, 35, 18), fill=OUTLINE)
        d.ellipse((30, 11, 34, 17), fill=SCALE_BLACK['shade'])
        d.polygon([(24, 14), (29, 14), (30, 17), (29, 24), (24, 24)], fill=SCALE_BLACK['base'])
        stroke(d, HORN['dark'], (27, 7, 30, 10), (32, 4, 32, 9), (37, 8, 34, 11), (39, 14, 36, 14), (37, 20, 34, 17))
        d.polygon([(28, 19), (33, 18), (33, 22), (27, 24)], fill=HORN['base'])

    layer(image, horn)
    d = pen(image)
    dragon_eye(d, SCALE_BLACK, '#E8503C')
    dragon_teeth(d, 5, 9, 13)
    d.polygon([(4, 18), (5, 15), (7, 17)], fill=HORN['base'])
    return image


def dragon_male_3():
    """Old and golden, a beard of spikes and long whiskers."""
    image = new(SIZE)
    part(image, (HORN['dark'], [(29, 10), (33, 8), (37, 4), (39, 0), (41, 5), (38, 11), (33, 14)]))
    dragon_body(image, SCALE_GOLD, TEAL)
    dragon_head(image, SCALE_GOLD)
    part(image, (HORN['base'], [(23, 11), (24, 8), (29, 6), (32, 0), (34, 5), (32, 10), (28, 13)]), (HORN['light'], [(25, 9), (30, 6)]),
         (HORN['dark'], [(29, 12), (33, 5)]))
    for x, end in ((9, 35), (14, 38), (19, 36)):
        part(image, (SCALE_GOLD['belly'], [(x - 1, 29), (x + 3, 29), (x + 1, end)]), (SCALE_GOLD['shade'], [(x + 2, 30), (x + 1, end)]))
    part(image, (SCALE_GOLD['belly'], [(30, 18), (39, 15), (35, 20), (41, 22), (35, 24), (38, 29), (30, 26)]), (SCALE_GOLD['shade'], [(32, 21), (37, 22)]))
    d = pen(image)
    dragon_eye(d, SCALE_GOLD, '#5FB0A0')
    d.rectangle((16, 12, 24, 13), fill=SCALE_GOLD['belly'])
    dragon_teeth(d, 7, 14)
    stroke(d, SCALE_GOLD['belly'], (5, 23, 2, 27), (2, 28, 2, 33), (3, 34))
    return image


def dragon_female_1():
    """Blue, thin horns that lie along the neck, golden rings on them."""
    image = new(SIZE)
    dragon_body(image, SCALE_BLUE, LINEN, True)
    dragon_head(image, SCALE_BLUE, True)
    part(image, (HORN['base'], [(24, 11), (27, 7), (33, 7), (38, 12), (40, 21), (39, 29), (36, 20), (33, 14), (29, 12)]),
         (HORN['light'], [(27, 9), (33, 9)]), (HORN['light'], [(35, 11), (38, 18)]), (HORN['dark'], [(37, 20), (38, 26)]))
    part(image, (SCALE_BLUE['shade'], [(30, 19), (36, 22), (33, 24), (35, 28), (29, 26)]), (SCALE_BLUE['light'], [(31, 21), (34, 22)]))
    d = pen(image)
    stroke(d, GOLD['base'], (32, 8, 30, 12), (33, 8, 31, 12), (39, 15, 35, 18), (39, 16, 36, 19))
    dragon_eye(d, SCALE_BLUE, '#FFE08A', True)
    dragon_teeth(d, 7)
    return image


def dragon_female_2():
    """White, a row of small crystal spikes and a pendant."""
    image = new(SIZE)
    for x, y, tip in ((18, 10, (17, 3)), (22, 8, (23, 0)), (27, 8, (31, 0)), (31, 11, (38, 4)), (33, 16, (41, 12)), (33, 21, (40, 21))):
        part(image, (AZURE['light'], [(x - 1, y + 2), tip, (x + 3, y + 3)]), (AZURE['base'], [(x + 2, y + 2), tip]))
    dragon_body(image, SCALE_WHITE, SLATE, True)
    dragon_head(image, SCALE_WHITE, True)
    d = pen(image)
    dragon_eye(d, SCALE_WHITE, '#4CA8E8', True)
    dragon_teeth(d, 7)
    stroke(d, GOLD['base'], (16, 35, 21, 38), (22, 38, 34, 34))
    d.rectangle((20, 38, 22, 41), fill=OUTLINE)
    d.rectangle((20, 38, 22, 40), fill=WINE['light'])
    return image


def dragon_female_3():
    """Green, a webbed fin instead of horns, a pierced brow."""
    image = new(SIZE)
    part(image, (LIME['light'], [(19, 11), (18, 3), (22, 5), (26, 0), (28, 4), (35, 1), (35, 7), (41, 9), (38, 13), (42, 19), (37, 20), (39, 27), (31, 24)]),
         (FLAME['base'], [(22, 9), (22, 7), (26, 3), (28, 6), (33, 4), (34, 9), (38, 10), (36, 14), (39, 18), (35, 19), (36, 23), (31, 22)]),
         *[(SCALE_GREEN['dark'], [(27, 15), tip]) for tip in ((18, 3), (26, 0), (35, 1), (41, 9), (42, 19), (39, 27))])
    dragon_body(image, SCALE_GREEN, RUST, True)
    dragon_head(image, SCALE_GREEN, True)
    d = pen(image)
    dragon_eye(d, SCALE_GREEN, '#FF9A3C', True)
    dragon_teeth(d, 7)
    stroke(d, GOLD['light'], (23, 11), (25, 11), (7, 20), (7, 22))
    stroke(d, GOLD['base'], (24, 12), (24, 10), (8, 21))
    stroke(d, SCALE_GREEN['dark'], (25, 16, 28, 15), (26, 18, 29, 21))
    return image


# ---------- Dwarf: a broad low head, a wide nose, thick brows, heavy shoulders ----------

def dwarf_head(image, skin, man=True):
    ear = [(12, 17), (9, 16), (8, 19), (9, 23), (12, 24)]
    part(image, (skin['base'], ear), (skin['shade'], [(10, 18), (10, 21)]))
    part(image, (skin['shade'], mirror(ear)), (skin['dark'], mirror([(10, 18), (10, 21)])))
    if man:
        points = [(11, 13), (15, 9), (28, 9), (32, 13), (32, 25), (28, 30), (15, 30), (11, 25)]
        shade = [(32, 13), (32, 25), (28, 30), (24, 30), (29, 24), (29, 12)]
    else:
        points = [(11, 14), (15, 10), (28, 10), (32, 14), (32, 24), (28, 29), (24, 31), (19, 31), (15, 29), (11, 24)]
        shade = [(32, 14), (32, 24), (28, 29), (24, 31), (24, 29), (29, 24), (29, 13)]
    part(image, (skin['base'], points), (skin['shade'], shade), (skin['light'], [(15, 12), (21, 12), (21, 13), (14, 13)]))


def dwarf_face(d, skin, iris, brow, blush, lashes=False):
    for x in (14, 26):
        d.rectangle((x, 18, x + 3, 19), fill='#F6EFE2')
        inner = x + 2 if x < 22 else x + 1
        d.line((inner, 18, inner, 19), fill=iris)
        d.point((inner, 19), fill=OUTLINE)
        d.line((x, 17, x + 3, 17), fill=OUTLINE)
        if lashes:
            d.point((x - 1 if x < 22 else x + 4, 17), fill=OUTLINE)
    if lashes:
        stroke(d, brow, (13, 15, 17, 15), (26, 15, 30, 15))
    else:
        d.polygon([(12, 14), (18, 15), (18, 16), (12, 16)], fill=brow)
        d.polygon([(31, 14), (25, 15), (25, 16), (31, 16)], fill=brow)
    # A wide nose with round nostrils.
    d.rectangle((20, 17, 23, 21), fill=skin['base'])
    d.line((20, 17, 20, 21), fill=skin['light'])
    d.rectangle((18, 21, 25, 23), fill=blush)
    d.rectangle((19, 20, 24, 20), fill=blush)
    d.rectangle((19, 21, 20, 21), fill=skin['light'])
    d.line((25, 21, 25, 23), fill=skin['shade'])
    d.line((19, 24, 24, 24), fill=skin['dark'])


def dwarf_moustache(image, hair):
    half = [(22, 25), (18, 25), (13, 28), (10, 32), (15, 32), (20, 29), (22, 28)]
    part(image, (hair['base'], half), (hair['dark'], mirror(half)), (hair['light'], [(14, 29), (18, 26)]))


def dwarf_male_1():
    """A red beard in two braids with golden rings."""
    image = new(SIZE)
    shoulders(image, SLATE, 32, 21)
    dwarf_head(image, PALE)
    part(image, (GINGER['base'], [(10, 18), (9, 11), (13, 6), (19, 4), (27, 4), (32, 7), (34, 12), (33, 18), (31, 12), (24, 10), (17, 11), (12, 13)]),
         (GINGER['dark'], [(27, 4), (32, 7), (34, 12), (33, 18), (31, 12), (27, 9)]), (GINGER['light'], [(12, 10), (17, 6)]),
         (GINGER['light'], [(17, 9), (22, 6)]))
    part(image, (GINGER['base'], [(10, 21), (13, 26), (30, 26), (33, 21), (35, 29), (32, 36), (26, 39), (17, 39), (11, 36), (8, 29)]),
         (GINGER['dark'], [(33, 21), (35, 29), (32, 36), (26, 39), (23, 39), (30, 31)]), (GINGER['light'], [(11, 27), (12, 33)]),
         (GINGER['dark'], [(22, 31), (22, 37)]))
    for x, tone, line in ((16, 'base', 'light'), (27, 'dark', 'base')):
        part(image, (GINGER[tone], [(x - 3, 34), (x + 3, 34), (x + 2, 43), (x - 2, 43)]), (GINGER[line], [(x - 1, 35), (x, 37)]))
        pen(image).rectangle((x - 3, 38, x + 3, 40), fill=GOLD['base'])
        pen(image).line((x - 3, 38, x, 38), fill=GOLD['light'])
    dwarf_moustache(image, GINGER)
    dwarf_face(pen(image), PALE, '#4C8FC0', GINGER['dark'], '#E08E70')
    return image


def dwarf_male_2():
    """Dark skin, bald, a square black beard and an iron earring."""
    image = new(SIZE)
    shoulders(image, WINE, 32, 21)
    dwarf_head(image, DEEP)
    part(image, (DEEP['base'], [(11, 15), (12, 9), (16, 6), (27, 6), (31, 9), (32, 15)]), (DEEP['shade'], [(27, 6), (31, 9), (32, 15), (29, 15), (28, 9)]),
         (DEEP['light'], [(15, 8), (21, 8), (20, 10), (14, 10)]))
    pen(image).rectangle((14, 14, 29, 16), fill=DEEP['base'])
    part(image, (RAVEN['base'], [(10, 19), (13, 25), (30, 25), (33, 19), (34, 40), (30, 42), (13, 42), (9, 40)]),
         (RAVEN['dark'], [(33, 19), (34, 40), (30, 42), (26, 42), (30, 30)]), (RAVEN['light'], [(12, 28), (12, 38)]),
         (RAVEN['light'], [(16, 34), (16, 39)]), (RAVEN['dark'], [(20, 33), (20, 40)]), (RAVEN['dark'], [(25, 33), (25, 39)]))
    dwarf_moustache(image, RAVEN)
    d = pen(image)
    dwarf_face(d, DEEP, '#D0A040', RAVEN['dark'], '#A5623F')
    stroke(d, IRON['light'], (8, 24, 8, 26))
    stroke(d, IRON['base'], (9, 26, 10, 26), (10, 24, 10, 25))
    return image


def dwarf_male_3():
    """An old one: a white beard down to the belt and a leather cap."""
    image = new(SIZE)
    shoulders(image, MOSS, 32, 21)
    dwarf_head(image, TAN)
    part(image, (LEATHER['base'], [(9, 16), (10, 9), (15, 4), (21, 2), (28, 4), (33, 9), (34, 16), (28, 13), (15, 13)]),
         (LEATHER['dark'], [(28, 4), (33, 9), (34, 16), (29, 13), (27, 8)]), (LEATHER['light'], [(12, 10), (17, 5)]),
         (LEATHER['dark'], [(21, 4), (21, 11)]))
    part(image, (GOLD['base'], [(9, 13), (15, 11), (28, 11), (34, 13), (34, 15), (28, 13), (15, 13), (9, 15)]), (GOLD['light'], [(11, 13), (16, 11)]))
    part(image, (SILVER['light'], [(10, 19), (13, 25), (30, 25), (33, 19), (35, 30), (32, 38), (26, 43), (17, 43), (11, 38), (8, 30)]),
         (SILVER['base'], [(33, 19), (35, 30), (32, 38), (26, 43), (22, 43), (29, 32)]), (SILVER['dark'], [(16, 34), (18, 41)]),
         (SILVER['dark'], [(22, 32), (22, 41)]), (SILVER['dark'], [(28, 33), (26, 40)]))
    half = [(22, 25), (18, 25), (13, 28), (9, 33), (15, 33), (20, 29), (22, 28)]
    part(image, (SILVER['light'], half), (SILVER['base'], mirror(half)))
    d = pen(image)
    dwarf_face(d, TAN, '#6A8F9A', SILVER['light'], '#D27C58')
    stroke(d, TAN['shade'], (13, 21, 15, 21), (28, 21, 30, 21))
    return image


def dwarf_female_1():
    """Two thick golden braids and freckles."""
    image = new(SIZE)
    part(image, (STRAW['dark'], [(9, 13), (14, 5), (29, 5), (34, 13), (35, 27), (8, 27)]))
    shoulders(image, TEAL, 33, 20)
    neck(image, PALE, 6)
    skin_v(image, PALE, 33, 7, 5)
    dwarf_head(image, PALE, False)
    part(image, (STRAW['base'], [(10, 20), (9, 12), (14, 5), (21, 3), (29, 5), (34, 12), (33, 20), (31, 14), (22, 8), (21, 8), (12, 14)]),
         (STRAW['dark'], [(29, 5), (34, 12), (33, 20), (31, 14), (26, 9)]), (STRAW['light'], [(11, 12), (16, 6)]), (STRAW['light'], [(15, 10), (19, 6)]))

    def braid(x, tone, line):
        def draw(d):
            for y in (21, 26, 31):
                d.ellipse((x - 3, y, x + 3, y + 6), fill=STRAW[tone])
                d.line((x - 2, y + 2, x, y + 3), fill=STRAW[line])
            d.rectangle((x - 3, 37, x + 3, 38), fill=WINE['base'])
            d.polygon([(x - 3, 39), (x + 3, 39), (x + 1, 43), (x - 1, 43)], fill=STRAW[tone])

        layer(image, draw)

    braid(6, 'base', 'light')
    braid(37, 'dark', 'base')
    d = pen(image)
    dwarf_face(d, PALE, '#4E9A55', STRAW['dark'], '#EE9C80', True)
    stroke(d, PALE['shade'], (14, 22), (16, 21), (15, 24), (28, 22), (29, 24), (30, 21))
    mouth(d, PALE['lips'], PALE['lips'], y=27)
    return image


def dwarf_female_2():
    """Dark skin, a chestnut crown of braids, a golden necklace."""
    image = new(SIZE)
    shoulders(image, VIOLET, 33, 20)
    neck(image, DEEP, 6)
    skin_v(image, DEEP, 33, 8, 5)
    dwarf_head(image, DEEP, False)
    part(image, (CHESTNUT['base'], [(10, 20), (10, 12), (15, 8), (28, 8), (33, 12), (33, 20), (30, 14), (25, 12), (18, 12), (13, 14)]),
         (CHESTNUT['dark'], [(28, 8), (33, 12), (33, 20), (30, 14), (27, 11)]), (CHESTNUT['light'], [(12, 13), (16, 9)]))

    def crown(d):
        for i, (x, y) in enumerate(((8, 7), (12, 4), (17, 2), (22, 2), (27, 4), (30, 7))):
            d.ellipse((x, y, x + 6, y + 6), fill=CHESTNUT['base' if i < 4 else 'dark'])
            d.line((x + 2, y + 1, x + 4, y + 3), fill=CHESTNUT['light' if i < 4 else 'base'])

    layer(image, crown)
    d = pen(image)
    dwarf_face(d, DEEP, '#D08A2C', CHESTNUT['dark'], '#A9603F', True)
    mouth(d, '#B04A48', '#C9625A', y=27)
    ring(d, 8, 25)
    ring(d, 34, 25)
    for x, y in ((15, 34), (18, 36), (21, 37), (24, 36), (27, 34)):
        d.rectangle((x, y, x + 1, y + 1), fill=GOLD['base'])
        d.point((x, y), fill=GOLD['light'])
    return image


def dwarf_female_3():
    """Short grey hair, a scar on the cheek, a fur collar."""
    image = new(SIZE)
    part(image, (SILVER['dark'], [(8, 14), (14, 6), (29, 6), (35, 14), (36, 27), (30, 29), (13, 29), (7, 27)]))
    shoulders(image, RUST, 33, 21)
    neck(image, TAN, 6)
    part(image, (FUR['base'], [(3, 39), (9, 33), (14, 32), (22, 37), (29, 32), (34, 33), (40, 39), (36, 42), (22, 43), (7, 42)]),
         *[(FUR['dark'], [(x, 36), (x + 1, 40)]) for x in (8, 14, 27, 34)], *[(FUR['light'], [(x, 35), (x, 38)]) for x in (11, 17, 30)])
    dwarf_head(image, TAN, False)
    part(image, (SILVER['base'], [(12, 27), (7, 28), (7, 14), (12, 6), (20, 3), (29, 5), (35, 12), (36, 28), (31, 27), (32, 16), (27, 11), (18, 14), (12, 18)]),
         (SILVER['dark'], [(29, 5), (35, 12), (36, 28), (33, 28), (33, 15), (28, 10)]), (SILVER['light'], [(10, 13), (16, 7)]),
         (SILVER['light'], [(9, 17), (9, 25)]), (SILVER['light'], [(17, 11), (24, 7)]))
    d = pen(image)
    dwarf_face(d, TAN, '#4C8FC0', SILVER['dark'], '#D98A62', True)
    stroke(d, '#F2C9A0', (29, 21, 27, 26))
    stroke(d, TAN['shade'], (14, 21, 16, 21), (17, 25, 16, 27))
    mouth(d, TAN['lips'], y=27)
    return image


RACES = {
    'Gnome': (gnome_male_1, gnome_male_2, gnome_male_3, gnome_female_1, gnome_female_2, gnome_female_3),
    'Goblin': (goblin_male_1, goblin_male_2, goblin_male_3, goblin_female_1, goblin_female_2, goblin_female_3),
    'Orc': (orc_male_1, orc_male_2, orc_male_3, orc_female_1, orc_female_2, orc_female_3),
    'Elf': (elf_male_1, elf_male_2, elf_male_3, elf_female_1, elf_female_2, elf_female_3),
    'Tengu': (tengu_male_1, tengu_male_2, tengu_male_3, tengu_female_1, tengu_female_2, tengu_female_3),
    'Dwarf': (dwarf_male_1, dwarf_male_2, dwarf_male_3, dwarf_female_1, dwarf_female_2, dwarf_female_3),
    'Dragonborn': (dragon_male_1, dragon_male_2, dragon_male_3, dragon_female_1, dragon_female_2, dragon_female_3),
}
NAMES = ('Male_1', 'Male_2', 'Male_3', 'Female_1', 'Female_2', 'Female_3')


def main():
    for race, makers in RACES.items():
        folder = GAME / 'Portraits/Roguelike' / race
        folder.mkdir(parents=True, exist_ok=True)
        for name, make in zip(NAMES, makers):
            make().save(folder / (name + '.png'))


if __name__ == '__main__':
    main()
