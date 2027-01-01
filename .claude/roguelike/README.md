# Roguelike

Документация прототипа roguelike: концепт, дизайн, аналитика рынка и планы разработки.

- Ветка: `ROGUELIKE_PROJECT_MAIN` (создана от `SPACE_PROJECT_MAIN`).
- Стадия: есть играбельный прототип, шаги 1–8 [первой сборки](design/first-build.md) сделаны. Проверен в редакторе и ботом, на телефоне и на живых игроках — нет. Основной референс — Gloomgrave, адаптация под телефоны с вертикальным экраном. Цели заданий описаны в [quests.md](design/quests.md), в игре ещё нет.

## Документы

- [game-guide.html](game-guide.html) — справочник по тому, что уже есть в игре: правила, классы, вещи, враги. Для чтения и печати, числа на 2027-01-01.
- [design/first-build.md](design/first-build.md) — первая играбельная сборка: состав, дефы, стартовые числа, порядок работ.
- [design/raid-preparation.md](design/raid-preparation.md) — следующий шаг прототипа: дефы класса, расы и предметов, персонаж в профиле, подготовка вылазки, вещи в руках.
- [design/concept.md](design/concept.md) — синопсис и идеи: наёмники, вылазки, правила выхода, гибели и возврата предметов.
- [design/references.md](design/references.md) — основной референс со скриншотами и что в нём придётся адаптировать.
- [design/movement.md](design/movement.md) — движение по клеткам с поворотом на 90°.
- [design/combat.md](design/combat.md) — бой: попадание по d20, характеристики, дальние атаки, здоровье, черновик первых врагов.
- [design/enemies.md](design/enemies.md) — враги: состояния, обнаружение, настройки поведения в дефах.
- [design/statuses.md](design/statuses.md) — статусы: длительность, сила, эффекты начала и окончания, ограничения.
- [design/progression.md](design/progression.md) — прокачка наёмника: награды за уровень, настройка по классам.
- [design/quests.md](design/quests.md) — задания вылазки: две первые цели, четыре рейда, квестовые комнаты и наградный сундук. В игре ещё нет.
- [design/level-generation.md](design/level-generation.md) — генерация уровней из комнат-шаблонов, окружение.
- [design/items.md](design/items.md) — предметы: особенности, опознание, проклятия, черновик инвентаря.
- [design/base.md](design/base.md) — база Игрока: общий инвентарь и улучшения.
- [design/hiring.md](design/hiring.md) — найм из кандидатов и платное создание своего наёмника.
- [design/new-content.md](design/new-content.md) — новые классы, расы, умения, статусы, перки и вещи: числа и допущения.
- [design/races.md](design/races.md) — расы, слоты оснащения и общие особенности.
- [design/visual-style.md](design/visual-style.md) — визуальный стиль: пиксельное 3D, спрайты, повёрнутые к игроку.
- [design/screen-orientation.md](design/screen-orientation.md) — решение о вертикальной ориентации.
- [ui-mockups/ui-mockup-prompt.md](ui-mockups/ui-mockup-prompt.md) — промт для макетов интерфейса и снимки текущих экранов.
- [ui-mockups/raid-hud-changes.md](ui-mockups/raid-hud-changes.md) — перенос уровня, опыта и хода на экране вылазки, сделано. Отчёт со снимками: [raid-hud-report.html](ui-mockups/raid-hud-report.html).
- [tech/raid-architecture.md](tech/raid-architecture.md) — техническое устройство вылазки: логика без ECS, состояние, порядок хода, сохранение, построение 3D-уровня и первый шаг прототипа.
- [qa/bugs.md](qa/bugs.md) — список найденных ошибок и что уже проверено.

Новые документы добавляй в эту папку и указывай здесь ссылку с кратким описанием.
