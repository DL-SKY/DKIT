"""Draws the sprites of the UI kit in their native size. One pixel of the art is 4 units of the 1080x2160 canvas.

Run: python make_kit.py
"""
import random
from PIL import Image, ImageDraw

CLEAR = (0, 0, 0, 0)
OUTLINE = '#1A1216'
PAPER = {'light': '#EBCB9B', 'base': '#D9B286', 'shade': '#C39A6C', 'dark': '#94683F', 'spot': '#CFA679'}
WOOD = {'light': '#4C372F', 'base': '#3A2925', 'dark': '#2A1D1B', 'line': '#211615'}
STONE = {'light': '#565A72', 'base': '#383B4D', 'shade': '#2B2D3B', 'dark': '#1E1F29'}
RED = {'light': '#C94A3C', 'base': '#9C2B25', 'shade': '#7E201D', 'dark': '#541413'}
GREY_PAPER = {'light': '#9C9087', 'base': '#877B72', 'shade': '#766A62', 'dark': '#564C47'}
GREY_RED = {'light': '#6E5A55', 'base': '#594845', 'shade': '#4C3D3B', 'dark': '#352A29'}
GREY_STONE = {'light': '#34353D', 'base': '#292A31', 'shade': '#232429', 'dark': '#1A1B1F'}
GOLD = {'light': '#FFE08A', 'base': '#E8AE45', 'dark': '#A66B22'}
IRON = {'light': '#D6DCE6', 'base': '#98A2B3', 'shade': '#6A7385', 'dark': '#454B5A'}
BROWN = {'light': '#B9783F', 'base': '#8E562C', 'dark': '#5E361C'}
PURPLE = {'light': '#D6A8FF', 'base': '#9A55DB', 'dark': '#5E2C94'}
CREAM = '#F4E2BD'
INK = '#2A1A14'


def new(w, h=None, color=CLEAR):
    return Image.new('RGBA', (w, h or w), color)


def pen(image):
    return ImageDraw.Draw(image)


def cut_corners(image, size=2):
    """Steps instead of right angles."""
    w, h = image.size
    for y in range(size):
        for x in range(size - y):
            for px, py in ((x, y), (w - 1 - x, y), (x, h - 1 - y), (w - 1 - x, h - 1 - y)):
                image.putpixel((px, py), CLEAR)


def outline(image, color=OUTLINE):
    """Dark line around the picture, the same as on the items of the game."""
    w, h = image.size
    source = image.copy()
    rgb = Image.new('RGBA', (1, 1), color).getpixel((0, 0))
    for y in range(h):
        for x in range(w):
            if source.getpixel((x, y))[3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and source.getpixel((nx, ny))[3]:
                    image.putpixel((x, y), rgb)
                    break
    return image


def nine(image, border, w, h):
    """Nine-slice with tiled edges and middle: Image Type 'Tiled' in Unity."""
    iw, ih = image.size
    out = new(w, h)
    mid_w, mid_h = iw - border * 2, ih - border * 2
    for y in range(border, h - border, mid_h):
        for x in range(border, w - border, mid_w):
            out.paste(image.crop((border, border, iw - border, ih - border)), (x, y))
    for x in range(border, w - border, mid_w):
        out.paste(image.crop((border, 0, iw - border, border)), (x, 0))
        out.paste(image.crop((border, ih - border, iw - border, ih)), (x, h - border))
    for y in range(border, h - border, mid_h):
        out.paste(image.crop((0, border, border, ih - border)), (0, y))
        out.paste(image.crop((iw - border, border, iw, ih - border)), (w - border, y))
    for box, at in (((0, 0, border, border), (0, 0)), ((iw - border, 0, iw, border), (w - border, 0)),
                    ((0, ih - border, border, ih), (0, h - border)),
                    ((iw - border, ih - border, iw, ih), (w - border, h - border))):
        out.paste(image.crop(box), at)
    return out


def rivet(d, x, y, dark, light):
    d.rectangle((x, y, x + 1, y + 1), fill=dark)
    d.point((x, y), fill=light)


# ---------- Panels ----------

def paper_panel():
    """The middle and the edges repeat every 64 pixels: a shorter step looks like a postage stamp."""
    size = 96
    last = size - 1
    image = new(size)
    d = pen(image)
    d.rectangle((0, 0, last, last), fill=OUTLINE)
    d.rectangle((1, 1, last - 1, last - 1), fill=PAPER['dark'])
    d.rectangle((2, 2, last - 2, last - 2), fill=PAPER['shade'])
    d.rectangle((4, 4, last - 4, last - 4), fill=PAPER['base'])
    d.line((2, 2, last - 2, 2), fill=PAPER['light'])
    d.line((2, 2, 2, last - 2), fill=PAPER['light'])
    rnd = random.Random(4)
    specks = [(rnd.randrange(64), rnd.randrange(64), rnd.choice((1, 2, 3, 4))) for _ in range(26)]
    for ty in (0, 64):
        for tx in (0, 64):
            for sx, sy, length in specks:
                for i in range(length):
                    x, y = tx + (sx + i) % 64, ty + sy
                    if 5 <= x <= last - 5 and 5 <= y <= last - 5:
                        d.point((x, y), fill=PAPER['spot'])
    # Worn places, different on every side.
    for side, places in enumerate((((22, 3), (61, 5)), ((35, 4),), ((29, 6), (70, 2)), ((52, 3),))):
        for start, length in places:
            for i in range(start, start + length):
                for depth, color in ((1, OUTLINE), (2, PAPER['dark'])):
                    d.point(((i, depth), (last - depth, i), (i, last - depth), (depth, i))[side], fill=color)
    cut_corners(image, 4)
    dark = Image.new('RGBA', (1, 1), OUTLINE).getpixel((0, 0))
    for x, y in ((3, 1), (2, 2), (1, 3)):
        for px, py in ((x, y), (last - x, y), (x, last - y), (last - x, last - y)):
            image.putpixel((px, py), dark)
    for x, y in ((6, 6), (last - 7, 6), (6, last - 7), (last - 7, last - 7)):
        rivet(d, x, y, PAPER['dark'], BROWN['light'])
    return image


def title_plate():
    image = new(48, 30)
    d = pen(image)
    d.rectangle((0, 0, 47, 29), fill=OUTLINE)
    d.rectangle((1, 1, 46, 28), fill=PAPER['dark'])
    d.rectangle((1, 1, 46, 25), fill=PAPER['base'])
    d.rectangle((1, 22, 46, 25), fill=PAPER['shade'])
    d.line((1, 1, 46, 1), fill=PAPER['light'])
    # Torn sides.
    for y, depth in enumerate((3, 1, 0, 0, 1, 2, 1, 0, 0, 0, 1, 1, 0, 0, 2, 3, 2, 0, 0, 1, 0, 0, 0, 1, 1, 0, 0, 1, 2, 3)):
        for side in (0, 1):
            for x in range(depth):
                image.putpixel((x if side == 0 else 47 - x, y), CLEAR)
            edge = depth if side == 0 else 47 - depth
            d.point((edge, y), fill=OUTLINE)
    for x in (6, 40):
        rivet(d, x, 12, BROWN['dark'], BROWN['light'])
    return image


def dark_panel():
    image = new(32)
    d = pen(image)
    d.rectangle((0, 0, 31, 31), fill=OUTLINE)
    d.rectangle((1, 1, 30, 30), fill=STONE['dark'])
    d.rectangle((1, 1, 30, 30), outline=STONE['shade'])
    cut_corners(image, 2)
    d.point([(1, 1), (30, 1), (1, 30), (30, 30)], fill=OUTLINE)
    return image


def wood_tile():
    """Background of the windows. Planks go across the screen."""
    image = new(64, 64, WOOD['base'])
    d = pen(image)
    rnd = random.Random(11)
    for row in range(4):
        y = row * 16
        d.rectangle((0, y, 63, y + 15), fill=WOOD['base'])
        d.line((0, y, 63, y), fill=WOOD['light'])
        d.line((0, y + 14, 63, y + 14), fill=WOOD['dark'])
        d.line((0, y + 15, 63, y + 15), fill=WOOD['line'])
        for _ in range(5):
            x, gy, length = rnd.randrange(64), y + rnd.randrange(3, 13), rnd.randrange(6, 20)
            for i in range(length):
                d.point(((x + i) % 64, gy), fill=WOOD['dark'])
        joint = (row * 27 + 9) % 64
        d.line((joint, y, joint, y + 15), fill=WOOD['line'])
        d.point([((joint + 3) % 64, y + 4), ((joint + 3) % 64, y + 11)], fill=WOOD['light'])
    return image


# ---------- Buttons ----------

def button(colors, state='normal'):
    image = new(24)
    d = pen(image)
    top = 2 if state == 'pressed' else 0
    lip = 1 if state == 'pressed' else 3
    d.rectangle((0, top, 23, 23), fill=OUTLINE)
    d.rectangle((1, top + 1, 22, 22), fill=colors['dark'])
    face_bottom = 22 - lip
    d.rectangle((1, top + 1, 22, face_bottom), fill=colors['shade' if state == 'pressed' else 'base'])
    if state == 'pressed':
        d.line((1, top + 1, 22, top + 1), fill=colors['dark'])
    else:
        d.line((1, top + 1, 22, top + 1), fill=colors['light'])
        d.line((1, face_bottom, 22, face_bottom), fill=colors['shade'])
    for x in (0, 23):
        d.point([(x, top), (x, top + 1), (x, 22), (x, 23)], fill=CLEAR)
    for x in (1, 22):
        d.point([(x, top), (x, 23)], fill=CLEAR)
        d.point([(x, top + 1), (x, 22)], fill=OUTLINE)
    return image


def seal(state='normal'):
    """Wax seal with a cross: closes a window."""
    image = new(26)
    d = pen(image)
    shift = 1 if state == 'pressed' else 0
    d.ellipse((3, 3 + shift, 22, 22 + shift), fill=RED['dark'])
    for x, y in ((2, 8), (19, 5), (20, 15), (5, 19), (12, 20), (10, 2)):
        d.ellipse((x, y + shift, x + 4, y + 4 + shift), fill=RED['dark'])
    d.ellipse((3, 2 + shift, 21, 20 + shift), fill=RED['base'])
    d.ellipse((6, 5 + shift, 18, 17 + shift), fill=RED['shade'], outline=RED['dark'])
    d.arc((3, 2 + shift, 21, 20 + shift), 190, 280, fill=RED['light'])
    for i in range(7):
        for w in (0, 1):
            d.point((8 + i + w, 8 + i + shift), fill=CREAM)
            d.point((15 - i + w, 8 + i + shift), fill=CREAM)
    return outline(image)


# ---------- Cells, bars, fields ----------

def cell(state='normal'):
    image = new(24)
    d = pen(image)
    dark = state == 'locked'
    d.rectangle((0, 0, 23, 23), fill=OUTLINE)
    d.rectangle((1, 1, 22, 22), fill=STONE['dark'] if dark else STONE['shade'])
    d.line((1, 1, 22, 1), fill=OUTLINE if dark else STONE['dark'])
    d.line((1, 1, 1, 22), fill=OUTLINE if dark else STONE['dark'])
    if not dark:
        d.line((2, 22, 22, 22), fill=STONE['base'])
        d.line((22, 2, 22, 22), fill=STONE['base'])
    cut_corners(image, 1)
    return image


def cell_selection():
    image = new(24)
    d = pen(image)
    d.rectangle((0, 0, 23, 23), outline=GOLD['base'])
    d.rectangle((1, 1, 22, 22), outline=GOLD['light'])
    d.line((1, 22, 22, 22), fill=GOLD['dark'])
    d.line((22, 1, 22, 22), fill=GOLD['dark'])
    cut_corners(image, 1)
    return image


def bar_frame():
    image = new(16, 14)
    d = pen(image)
    d.rectangle((0, 0, 15, 13), fill=OUTLINE)
    d.rectangle((1, 1, 14, 12), fill=IRON['dark'])
    d.rectangle((2, 2, 13, 11), fill='#120D12')
    cut_corners(image, 1)
    return image


def bar_fill(light, base, dark):
    image = new(4, 10)
    d = pen(image)
    d.rectangle((0, 0, 3, 9), fill=base)
    d.rectangle((0, 0, 3, 1), fill=light)
    d.rectangle((0, 7, 3, 9), fill=dark)
    return image


def field():
    image = new(24)
    d = pen(image)
    d.rectangle((0, 0, 23, 23), fill=PAPER['dark'])
    d.rectangle((1, 1, 22, 22), fill=PAPER['light'])
    d.line((1, 1, 22, 1), fill=PAPER['shade'])
    d.line((1, 1, 1, 22), fill=PAPER['shade'])
    cut_corners(image, 1)
    return image


def tab(is_active):
    colors = PAPER if is_active else {'light': PAPER['shade'], 'base': '#A97F57', 'dark': PAPER['dark']}
    image = new(24)
    d = pen(image)
    top = 0 if is_active else 3
    d.rectangle((0, top, 23, 23), fill=OUTLINE)
    d.rectangle((1, top + 1, 22, 23), fill=colors['base'])
    d.line((1, top + 1, 22, top + 1), fill=colors['light'])
    if not is_active:
        d.line((0, 23, 23, 23), fill=OUTLINE)
    d.point([(0, top), (23, top)], fill=CLEAR)
    return image


# ---------- Icons ----------

def icon_stash():
    image = new(32)
    d = pen(image)
    d.rectangle((3, 14, 28, 27), fill=BROWN['base'])
    d.rectangle((3, 24, 28, 27), fill=BROWN['dark'])
    d.polygon([(3, 12), (6, 6), (25, 6), (28, 12)], fill=BROWN['light'])
    d.rectangle((3, 10, 28, 13), fill=BROWN['base'])
    d.line((3, 14, 28, 14), fill=OUTLINE)
    for x in (6, 23):
        d.rectangle((x, 6, x + 2, 27), fill=IRON['base'])
        d.line((x, 6, x, 27), fill=IRON['light'])
    d.line((3, 14, 28, 14), fill=OUTLINE)
    d.rectangle((13, 11, 18, 18), fill=GOLD['base'])
    d.rectangle((13, 11, 18, 12), fill=GOLD['light'])
    d.rectangle((15, 14, 16, 16), fill=OUTLINE)
    return outline(image)


def icon_merchant():
    image = new(32)
    d = pen(image)
    d.ellipse((4, 11, 27, 28), fill=BROWN['base'])
    d.ellipse((6, 12, 20, 24), fill=BROWN['light'])
    d.ellipse((9, 14, 24, 27), fill=BROWN['base'])
    d.polygon([(10, 12), (8, 4), (13, 6), (16, 3), (19, 6), (24, 4), (21, 12)], fill=BROWN['light'])
    d.rectangle((10, 10, 21, 12), fill=GOLD['dark'])
    d.rectangle((10, 10, 21, 10), fill=GOLD['base'])
    d.ellipse((11, 15, 20, 24), fill=GOLD['base'], outline=GOLD['dark'])
    d.rectangle((15, 17, 16, 22), fill=GOLD['light'])
    return outline(image)


def icon_forge():
    image = new(32)
    d = pen(image)
    d.polygon([(2, 9), (10, 7), (29, 7), (29, 12), (22, 14), (20, 18), (11, 18), (9, 14), (4, 12)], fill=IRON['shade'])
    d.rectangle((10, 7, 29, 9), fill=IRON['light'])
    d.polygon([(3, 9), (10, 8), (10, 11), (5, 11)], fill=IRON['base'])
    d.rectangle((12, 18, 19, 21), fill=IRON['dark'])
    d.polygon([(12, 21), (19, 21), (24, 25), (24, 28), (7, 28), (7, 25)], fill=IRON['shade'])
    d.line((9, 24, 22, 24), fill=IRON['base'])
    return outline(image)


def icon_altar():
    image = new(32)
    d = pen(image)
    d.rectangle((5, 25, 26, 28), fill=IRON['dark'])
    d.rectangle((8, 19, 23, 25), fill=IRON['shade'])
    d.rectangle((6, 16, 25, 19), fill=IRON['base'])
    d.line((6, 16, 25, 16), fill=IRON['light'])
    d.polygon([(16, 1), (21, 7), (16, 14), (11, 7)], fill=PURPLE['base'])
    d.polygon([(16, 1), (16, 14), (11, 7)], fill=PURPLE['light'])
    d.polygon([(16, 14), (21, 7), (16, 8)], fill=PURPLE['dark'])
    for x, y in ((6, 6), (26, 4), (25, 11), (7, 12)):
        d.point((x, y), fill=PURPLE['light'])
    return outline(image)


def icon_barracks():
    image = new(32)
    d = pen(image)
    d.polygon([(16, 5), (3, 28), (28, 28)], fill='#B5493A')
    d.polygon([(16, 5), (3, 28), (12, 28)], fill='#D86A50')
    d.polygon([(16, 5), (22, 28), (28, 28)], fill='#7F2C28')
    d.polygon([(16, 12), (11, 28), (20, 28)], fill='#231519')
    d.line((16, 1, 16, 6), fill=BROWN['light'])
    d.polygon([(17, 1), (24, 3), (17, 5)], fill=GOLD['base'])
    return outline(image)


def icon_fallen():
    image = new(32)
    d = pen(image)
    bone, shade = '#EDE6D2', '#B9AD97'
    d.ellipse((4, 3, 27, 22), fill=bone)
    d.rectangle((9, 19, 22, 27), fill=bone)
    d.polygon([(22, 6), (27, 12), (26, 19), (21, 21)], fill=shade)
    d.rectangle((19, 20, 22, 27), fill=shade)
    d.ellipse((7, 10, 13, 17), fill='#231519')
    d.ellipse((17, 10, 23, 17), fill='#231519')
    d.polygon([(15, 17), (13, 20), (17, 20)], fill='#231519')
    for x in (12, 15, 18):
        d.line((x, 23, x, 27), fill='#231519')
    return outline(image)


def small_coin():
    image = new(16)
    d = pen(image)
    d.ellipse((2, 2, 13, 13), fill=GOLD['dark'])
    d.ellipse((2, 1, 13, 12), fill=GOLD['base'])
    d.arc((3, 2, 12, 11), 170, 290, fill=GOLD['light'])
    d.rectangle((7, 4, 8, 9), fill=GOLD['light'])
    return outline(image)


def small_material():
    image = new(16)
    d = pen(image)
    for x, y in ((1, 9), (8, 9), (4, 4)):
        d.polygon([(x + 1, y), (x + 5, y), (x + 6, y + 4), (x, y + 4)], fill=IRON['base'])
        d.line((x + 1, y, x + 5, y), fill=IRON['light'])
        d.line((x, y + 4, x + 6, y + 4), fill=IRON['dark'])
    return outline(image)


def small_gem():
    image = new(16)
    d = pen(image)
    d.polygon([(4, 2), (11, 2), (14, 6), (8, 14), (7, 14), (1, 6)], fill=PURPLE['base'])
    d.polygon([(4, 2), (7, 2), (5, 6), (1, 6)], fill=PURPLE['light'])
    d.polygon([(10, 7), (14, 6), (8, 14)], fill=PURPLE['dark'])
    d.line((2, 6, 13, 6), fill=PURPLE['light'])
    return outline(image)


def small_heart():
    image = new(16)
    d = pen(image)
    d.ellipse((1, 2, 7, 8), fill=RED['light'])
    d.ellipse((8, 2, 14, 8), fill='#D8382F')
    d.polygon([(1, 6), (14, 6), (8, 13), (7, 13)], fill='#D8382F')
    d.polygon([(8, 13), (14, 6), (11, 6)], fill='#8F1F1D')
    d.rectangle((3, 4, 4, 5), fill='#FFC2B0')
    return outline(image)


def small_target():
    image = new(16)
    d = pen(image)
    d.ellipse((3, 3, 12, 12), outline=CREAM)
    for box in ((7, 1, 8, 5), (7, 10, 8, 14), (1, 7, 5, 8), (10, 7, 14, 8)):
        d.rectangle(box, fill=CREAM)
    return outline(image)


def small_shield():
    image = new(16)
    d = pen(image)
    d.polygon([(2, 2), (13, 2), (13, 8), (8, 14), (7, 14), (2, 8)], fill=IRON['base'])
    d.polygon([(2, 2), (7, 2), (7, 14), (2, 8)], fill=IRON['light'])
    d.rectangle((7, 4, 8, 10), fill='#5278B8')
    d.rectangle((5, 6, 10, 7), fill='#5278B8')
    return outline(image)


def small_scroll():
    image = new(16)
    d = pen(image)
    d.rectangle((3, 3, 12, 12), fill=PAPER['light'])
    d.rectangle((1, 1, 13, 3), fill=PAPER['shade'])
    d.rectangle((2, 12, 14, 14), fill=PAPER['shade'])
    for y in (5, 7, 9):
        d.line((5, y, 10, y), fill=BROWN['dark'])
    return outline(image)


def small_arrow(direction):
    image = new(16)
    d = pen(image)
    d.polygon([(4, 7), (4, 8), (11, 14), (11, 1)], fill=BROWN['light'])
    d.polygon([(4, 8), (11, 14), (11, 8)], fill=BROWN['base'])
    outline(image)
    return image if direction == 'left' else image.transpose(Image.FLIP_LEFT_RIGHT)


def portrait_warrior():
    """Placeholder: there are no portraits of the mercenaries in the game yet."""
    image = new(48)
    d = pen(image)
    d.polygon([(5, 47), (8, 38), (18, 34), (30, 34), (40, 38), (43, 47)], fill=IRON['shade'])
    d.ellipse((4, 35, 17, 50), fill=IRON['base'])
    d.ellipse((31, 35, 44, 50), fill=IRON['shade'])
    d.arc((4, 35, 17, 50), 180, 290, fill=IRON['light'])
    d.rectangle((21, 38, 27, 47), fill=RED['base'])
    d.rectangle((13, 14, 35, 35), fill=IRON['base'])
    d.ellipse((13, 5, 35, 26), fill=IRON['base'])
    d.polygon([(13, 30), (17, 37), (31, 37), (35, 30)], fill=IRON['base'])
    d.rectangle((13, 14, 17, 31), fill=IRON['light'])
    d.arc((13, 5, 35, 26), 180, 280, fill=IRON['light'])
    d.rectangle((30, 14, 35, 31), fill=IRON['shade'])
    d.rectangle((16, 19, 32, 22), fill='#120D12')
    d.rectangle((22, 5, 26, 31), fill=IRON['light'])
    d.rectangle((25, 6, 26, 31), fill=IRON['shade'])
    d.rectangle((16, 17, 32, 18), fill=IRON['dark'])
    for x in (18, 20, 28, 30):
        d.line((x, 26, x, 32), fill=IRON['dark'])
    return outline(image)


SPRITES = {
    # name: (picture, border of the nine-slice or 0)
    'Panels/PaperPanel': (paper_panel, 16),
    'Panels/TitlePlate': (title_plate, 12),
    'Panels/DarkPanel': (dark_panel, 6),
    'Panels/WoodTile': (wood_tile, 0),
    'Buttons/MainNormal': (lambda: button(RED), 6),
    'Buttons/MainPressed': (lambda: button(RED, 'pressed'), 6),
    'Buttons/MainDisabled': (lambda: button(GREY_RED), 6),
    'Buttons/PaperNormal': (lambda: button(PAPER), 6),
    'Buttons/PaperPressed': (lambda: button(PAPER, 'pressed'), 6),
    'Buttons/PaperDisabled': (lambda: button(GREY_PAPER), 6),
    'Buttons/StoneNormal': (lambda: button(STONE), 6),
    'Buttons/StonePressed': (lambda: button(STONE, 'pressed'), 6),
    'Buttons/StoneDisabled': (lambda: button(GREY_STONE), 6),
    'Buttons/CloseNormal': (seal, 0),
    'Buttons/ClosePressed': (lambda: seal('pressed'), 0),
    'Buttons/TabActive': (lambda: tab(True), 6),
    'Buttons/TabInactive': (lambda: tab(False), 6),
    'Elements/Cell': (cell, 6),
    'Elements/CellLocked': (lambda: cell('locked'), 6),
    'Elements/CellSelection': (cell_selection, 6),
    'Elements/Field': (field, 6),
    'Elements/BarFrame': (bar_frame, 5),
    'Elements/BarHealth': (lambda: bar_fill('#F0685A', '#C9352E', '#8A1F1E'), 0),
    'Elements/BarExperience': (lambda: bar_fill('#A9D65C', '#6FA53A', '#44702A'), 0),
    'Elements/BarLoading': (lambda: bar_fill(GOLD['light'], GOLD['base'], GOLD['dark']), 0),
    'Icons/Stash': (icon_stash, 0),
    'Icons/Merchant': (icon_merchant, 0),
    'Icons/Forge': (icon_forge, 0),
    'Icons/Altar': (icon_altar, 0),
    'Icons/Barracks': (icon_barracks, 0),
    'Icons/Fallen': (icon_fallen, 0),
    'Icons/SmallGold': (small_coin, 0),
    'Icons/SmallMaterial': (small_material, 0),
    'Icons/SmallGem': (small_gem, 0),
    'Icons/SmallHealth': (small_heart, 0),
    'Icons/SmallTarget': (small_target, 0),
    'Icons/SmallDefense': (small_shield, 0),
    'Icons/SmallQuest': (small_scroll, 0),
    'Icons/SmallLeft': (lambda: small_arrow('left'), 0),
    'Icons/SmallRight': (lambda: small_arrow('right'), 0),
    'Icons/PortraitPlaceholder': (portrait_warrior, 0),
}
