"""Saves the sprites of the UI kit and builds the overview and the mockups from them.

Run: python make_kit.py
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

import kit_art as art

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
GAME = ROOT / 'Assets/Modules/Roguelike/Resources'
SHOT = HERE / 'combat-background.png'

# A stand-in from Windows for the pictures only. It must not go into the game.
FONT = 'C:/Windows/Fonts/bahnschrift.ttf'
SCALE = 4
INK = art.INK
CREAM = art.CREAM
INK_SOFT = '#573A28'

SPRITES = {name: make() for name, (make, _) in art.SPRITES.items()}
BORDERS = {name: border for name, (_, border) in art.SPRITES.items()}


def font(size, is_bold=True):
    result = ImageFont.truetype(FONT, size)
    result.set_variation_by_name('Bold Condensed' if is_bold else 'SemiBold Condensed')
    return result


class Screen:
    """Works in pixels of the art. The text is drawn over the enlarged picture, as a vector font does in Unity."""

    def __init__(self, width, height, color='#000000'):
        self.width, self.height = width, height
        self.image = art.new(width, height, color)
        self.texts = []
        self.photos = []
        self.touches = []

    def sprite(self, name, x, y):
        self.draw(SPRITES[name], x, y)

    def draw(self, image, x, y, scale=1):
        if scale != 1:
            image = image.resize((image.width * scale, image.height * scale), Image.NEAREST)
        self.image.alpha_composite(image, (int(x), int(y)))

    def game(self, path, x, y, is_dim=False):
        """Picture from the game. It is put into the middle of a square of 32 pixels."""
        image = Image.open(GAME / path).convert('RGBA')
        if is_dim:
            image.putalpha(image.getchannel('A').point(lambda a: int(a * 0.4)))
        self.draw(image, x + (32 - image.width) // 2, y + (32 - image.height) // 2)

    def slice(self, name, x, y, w, h):
        self.draw(art.nine(SPRITES[name], BORDERS[name], int(w), int(h)), x, y)

    def tile(self, name):
        tile = SPRITES[name]
        for y in range(0, self.height, tile.height):
            for x in range(0, self.width, tile.width):
                self.image.paste(tile, (x, y))

    def button(self, name, x, y, w, h, label=None, size=44, color=INK, is_touch=True):
        self.slice(name, x, y, w, h)
        if is_touch:
            self.touches.append((label or name, w * SCALE, h * SCALE))
        if label:
            shift = 1 if 'Pressed' in name else -1
            self.text(label, x + w / 2, y + h / 2 + shift, size, color, 'mm')

    def bar(self, fill, x, y, w, part, label=None, size=36):
        self.slice('Elements/BarFrame', x, y, w, 14)
        width = round((w - 4) * part)
        if width:
            self.draw(SPRITES[fill].resize((width, 10), Image.NEAREST), x + 2, y + 2)
        if label:
            self.text(label, x + w / 2, y + 7, size, '#FFFFFF', 'mm', stroke=4)

    def text(self, value, x, y, size, color=INK, anchor='la', stroke=0, is_bold=True):
        self.texts.append((value, x, y, size, color, anchor, stroke, is_bold))

    def render(self, size=None):
        out = self.image.resize((self.width * SCALE, self.height * SCALE), Image.NEAREST)
        for photo, x, y, w, h in self.photos:
            out.paste(photo.resize((w * SCALE, h * SCALE), Image.LANCZOS), (x * SCALE, y * SCALE))
        d = ImageDraw.Draw(out)
        for value, x, y, text_size, color, anchor, stroke, is_bold in self.texts:
            d.text((x * SCALE, y * SCALE), value, font=font(text_size, is_bold), fill=color, anchor=anchor,
                   stroke_width=stroke, stroke_fill=art.OUTLINE)
        out = out.convert('RGB')
        return out.resize(size, Image.LANCZOS) if size else out


def save_sprites():
    for name, image in SPRITES.items():
        path = HERE / 'sprites' / (name + '.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        image.save(path)


def main_menu():
    s = Screen(270, 540)
    s.tile('Panels/WoodTile')
    for i, (icon, value) in enumerate((('SmallGold', '1 240'), ('SmallMaterial', '56'), ('SmallGem', '50'))):
        x = 8 + i * 86
        s.slice('Panels/DarkPanel', x, 9, 82, 20)
        s.sprite('Icons/' + icon, x + 4, 11)
        s.text(value, x + 25, 19, 44, CREAM, 'lm')

    # Chosen mercenary.
    s.slice('Panels/PaperPanel', 5, 36, 260, 132)
    s.slice('Elements/Cell', 15, 47, 58, 58)
    s.sprite('Icons/PortraitPlaceholder', 20, 55)
    s.text('Олаф', 82, 45, 64)
    s.text('Воин, уровень 3', 82, 62, 44, INK_SOFT)
    s.bar('Elements/BarHealth', 82, 76, 172, 1, '42/42')
    s.bar('Elements/BarExperience', 82, 92, 172, 55 / 75, 'Опыт 55/75')
    s.button('Buttons/PaperNormal', 15, 114, 38, 40)
    s.sprite('Icons/SmallLeft', 26, 124)
    s.button('Buttons/PaperNormal', 56, 114, 158, 40, 'Снаряжение', 52)
    s.button('Buttons/PaperNormal', 217, 114, 38, 40)
    s.sprite('Icons/SmallRight', 228, 124)

    buildings = (('Stash', 'Склад'), ('Merchant', 'Торговец'), ('Forge', 'Кузница'),
                 ('Altar', 'Алтарь'), ('Barracks', 'Казарма'), ('Fallen', 'Погибшие'))
    for i, (icon, label) in enumerate(buildings):
        x, y = 5 + i % 3 * 88, 176 + i // 3 * 78
        s.button('Buttons/PaperNormal', x, y, 84, 74)
        s.draw(SPRITES['Icons/' + icon], x + 26, y + 9)
        s.text(label, x + 42, y + 55, 46, INK, 'mm')

    s.slice('Panels/PaperPanel', 5, 336, 260, 84)
    s.sprite('Icons/SmallQuest', 15, 346)
    s.text('Задания дня', 36, 354, 48, INK, 'lm')
    s.text('Убить 15 крыс', 16, 370, 40, INK_SOFT)
    s.bar('Elements/BarExperience', 16, 389, 160, 9 / 15, '9/15')
    s.sprite('Icons/SmallGold', 190, 388)
    s.text('+50', 210, 396, 44, INK, 'lm')

    s.button('Buttons/MainNormal', 5, 440, 260, 66, 'В подземелье', 72, CREAM)
    return s


def combat(width=270):
    """The width is 270 on a 1:2 screen and 304 on 9:16, where the canvas is wider. The height is the same."""
    s = Screen(width, 540)
    window = round(width / 0.9)
    shot = Image.open(SHOT).convert('RGBA')
    s.image.paste(shot.resize((width, window), Image.NEAREST), (0, 0))

    # Place, level and gold cover the old text of the screenshot.
    s.slice('Panels/DarkPanel', 5, 4, 118, 42)
    s.text('Уровень 1', 12, 13, 44, CREAM, 'lm')
    s.sprite('Icons/SmallGold', 74, 6)
    s.text('13', 92, 14, 44, CREAM, 'lm')
    s.bar('Elements/BarExperience', 11, 26, 106, 0.4, 'Герой 5 ур.', 34)
    map_size = 70 * width // 270
    map_x = width - map_size - 3
    small_map = Image.open(SHOT).convert('RGBA').crop((800, 30, 1050, 280))
    s.slice('Panels/DarkPanel', map_x, 3, map_size, map_size)
    s.photos.append((small_map, map_x + 3, 6, map_size - 6, map_size - 6))

    # Controls stand on the bottom, so on every phone they are at the same place under the thumb.
    left, inner = 5, width - 10
    bottom = 540 - 4
    row_h, gap = 36, 2
    rows = [bottom - row_h * (4 - i) - gap * (3 - i) for i in range(4)]
    top = rows[0] - 44
    s.image.paste(art.new(width, 540 - window, '#14121A'), (0, window))
    ImageDraw.Draw(s.image).line((0, window, width, window), fill=art.IRON['dark'])

    # Hero.
    column = 118 if width == 270 else 138
    s.sprite('Icons/SmallHealth', left, top + 3)
    s.bar('Elements/BarHealth', left + 18, top + 4, column - 23, 27 / 42, '27/42', 40)
    for i, (status, turns) in enumerate((('Burning', 3), ('Guard', None), ('StunImmunity', 2))):
        x = column + 5 + i * 34
        s.slice('Elements/Cell', x, top + 4, 33, 36)
        s.game(f'Statuses/Roguelike/{status}.png', x, top + 5)
        s.touches.append((status, 33 * SCALE, 36 * SCALE))
        if turns:
            s.text(str(turns), x + 31, top + 39, 40, '#FFFFFF', 'rb', stroke=5)
    s.button('Buttons/StoneNormal', width - left - 38, top + 2, 38, 40)
    s.game('Icons/Roguelike/Wait.png', width - left - 35, top + 4)

    # Target.
    s.sprite('Icons/SmallTarget', left, top + 25)
    s.bar('Elements/BarHealth', left + 18, top + 26, column - 46, 8 / 10, 'Слизь 8/10', 36)
    s.text('65%', column, top + 33, 44, art.GOLD['light'], 'rm')

    def square(x, y, path, count=None, turns=None):
        s.button('Buttons/StoneDisabled' if turns else 'Buttons/StoneNormal', x, y, 38, row_h)
        s.game(path, x + 3, y + 1, is_dim=bool(turns))
        if count:
            s.text(str(count), x + 35, y + 34, 40, '#FFFFFF', 'rb', stroke=5)
        if turns:
            s.text(str(turns), x + 19, y + 17, 84, '#FFFFFF', 'mm', stroke=6)

    square(left, rows[0], 'Skills/Roguelike/PiercingShot.png', turns=4)
    square(left + 41, rows[0], 'Skills/Roguelike/Volley.png')
    square(left, rows[1], 'Items/Roguelike/Bow.png', count=6)
    square(width - left - 38, rows[1], 'Icons/Roguelike/Backpack.png')
    third = (inner - gap * 2) // 3
    for row, icons in ((2, ('TurnLeft', 'StepForward', 'TurnRight')), (3, ('StepLeft', 'StepBack', 'StepRight'))):
        for i, icon in enumerate(icons):
            x = left + i * (third + gap) if i < 2 else width - left - third
            s.button('Buttons/StoneNormal', x, rows[row], third, row_h)
            s.game(f'Icons/Roguelike/{icon}.png', x + (third - 32) // 2, rows[row] + 1)
    s.free_space = top - window
    if s.free_space >= 16:
        s.text('Ты промахнулся.', left + 1, window + s.free_space / 2 + 1, 40, '#C9BFA9', 'lm', is_bold=False)
    return s


def overview():
    s = Screen(420, 474)
    s.tile('Panels/WoodTile')

    def caption(text, x, y):
        s.text(text, x, y, 40, CREAM)

    caption('Кнопки: обычная, нажатая, недоступная', 8, 6)
    for row, (name, label, color) in enumerate((('Main', 'Главная', CREAM), ('Paper', 'Обычная', INK), ('Stone', 'В бою', CREAM))):
        for column, state in enumerate(('Normal', 'Pressed', 'Disabled')):
            sprite = f'Buttons/{name}{state}' if f'Buttons/{name}{state}' in SPRITES else 'Buttons/PaperDisabled'
            text_color = color if state != 'Disabled' else {'Main': '#B9AA92', 'Paper': '#3D3430', 'Stone': '#77788A'}[name]
            s.button(sprite, 8 + column * 80, 20 + row * 42, 76, 38, label, 44, text_color)

    caption('Окно', 256, 6)
    s.slice('Panels/PaperPanel', 256, 34, 156, 168)
    s.slice('Panels/TitlePlate', 262, 18, 134, 30)
    s.text('Громила', 329, 31, 56, INK, 'mm')
    s.sprite('Buttons/CloseNormal', 387, 20)
    s.slice('Elements/Cell', 304, 52, 60, 50)
    s.game('Enemies/Roguelike/Brute.png', 318, 61)
    s.bar('Elements/BarHealth', 268, 106, 132, 14 / 18, '14/18')
    for i, status in enumerate(('Burning', 'StunImmunity', 'Strike')):
        s.slice('Elements/Cell', 273 + i * 42, 125, 38, 38)
        s.game(f'Statuses/Roguelike/{status}.png', 276 + i * 42, 128)
    s.text('Защита 8.  Урон 1+d4.', 334, 172, 38, INK_SOFT, 'ma')
    s.text('Шанс попасть 65%.', 334, 183, 38, INK_SOFT, 'ma')

    caption('Вкладки и поле', 8, 150)
    s.slice('Panels/PaperPanel', 8, 186, 236, 46)
    s.button('Buttons/TabActive', 14, 164, 80, 26, 'Купить', 42)
    s.button('Buttons/TabInactive', 96, 164, 80, 26, 'Продать', 42, INK)
    s.slice('Panels/PaperPanel', 8, 186, 236, 46)
    s.image.paste(art.new(78, 5, art.PAPER['base']), (15, 185))
    s.slice('Elements/Field', 20, 197, 150, 24)
    s.text('Имя: Олаф', 27, 209, 44, INK, 'lm')

    caption('Ячейки: пустая, вещь, выбрана, закрыта', 8, 240)
    for i in range(4):
        s.slice('Elements/CellLocked' if i == 3 else 'Elements/Cell', 8 + i * 42, 254, 38, 38)
    s.game('Items/Roguelike/Sword.png', 53, 257)
    s.game('Items/Roguelike/HealingPotion.png', 95, 257)
    s.slice('Elements/CellSelection', 92, 254, 38, 38)
    s.text('2', 127, 290, 40, '#FFFFFF', 'rb', stroke=5)

    caption('Полоски', 256, 210)
    s.bar('Elements/BarHealth', 256, 224, 156, 0.64, '27/42')
    s.bar('Elements/BarExperience', 256, 241, 156, 0.73, 'Опыт 55/75')
    s.bar('Elements/BarLoading', 256, 258, 156, 0.4)
    caption('Закрыть', 256, 276)
    s.sprite('Buttons/CloseNormal', 310, 272)
    s.sprite('Buttons/ClosePressed', 342, 272)

    caption('Иконки 32×32', 8, 304)
    for i, name in enumerate(('Stash', 'Merchant', 'Forge', 'Altar', 'Barracks', 'Fallen')):
        s.slice('Buttons/PaperNormal' if i % 2 == 0 else 'Buttons/StoneNormal', 8 + i * 42, 318, 40, 40)
        s.sprite('Icons/' + name, 12 + i * 42, 321)
    caption('Иконки 16×16', 268, 304)
    for i, name in enumerate(('Gold', 'Material', 'Gem', 'Health', 'Target', 'Defense', 'Quest', 'Left', 'Right')):
        s.sprite('Icons/Small' + name, 268 + i % 5 * 24, 320 + i // 5 * 20)
    caption('Портрет-заглушка', 8, 368)
    s.slice('Elements/Cell', 8, 382, 58, 58)
    s.sprite('Icons/PortraitPlaceholder', 13, 390)
    caption('Цвета', 100, 368)
    colors = (art.PAPER['base'], art.WOOD['base'], art.STONE['base'], art.RED['base'], art.GOLD['base'], CREAM, INK)
    for i, color in enumerate(colors):
        ImageDraw.Draw(s.image).rectangle((100 + i * 44, 382, 138 + i * 44, 420), fill=color, outline=art.OUTLINE)
        s.text(color, 119 + i * 44, 426, 32, CREAM, 'ma')
    s.text('Шрифт на картинке временный', 8, 456, 40, CREAM, 'lm')
    return s


def luminance(color):
    parts = [int(color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    parts = [p / 12.92 if p <= 0.03928 else ((p + 0.055) / 1.055) ** 2.4 for p in parts]
    return 0.2126 * parts[0] + 0.7152 * parts[1] + 0.0722 * parts[2]


def contrast(a, b):
    high, low = sorted((luminance(a), luminance(b)), reverse=True)
    return (high + 0.05) / (low + 0.05)


def main():
    save_sprites()
    overview().render().save(HERE / 'overview.png')
    menu, square, narrow = main_menu(), combat(), combat(304)
    menu.render().save(HERE / 'mockup-main-menu.png')
    square.render().save(HERE / 'mockup-combat.png')
    narrow.render((1080, 1920)).save(HERE / 'mockup-combat-1080x1920.png')

    print('Free pixels between the 3D window and the controls: 1:2 =', square.free_space, ' 9:16 =', narrow.free_space)
    print('Smallest buttons, units:', sorted({(min(w, h), name) for name, w, h in menu.touches + square.touches})[:5])
    for name, a, b in (('ink on paper', INK, art.PAPER['base']), ('soft ink on paper', INK_SOFT, art.PAPER['base']),
                       ('cream on red', CREAM, art.RED['base']), ('cream on stone', CREAM, art.STONE['base']),
                       ('cream on wood', CREAM, art.WOOD['base']), ('red button on wood', art.RED['base'], art.WOOD['base'])):
        print(f'Contrast {name}: {contrast(a, b):.1f}')


if __name__ == '__main__':
    main()
