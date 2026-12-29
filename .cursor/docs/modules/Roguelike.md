# Модуль Roguelike

**Последнее обновление:** 2026-12-29

Заготовка запуска нового прототипа. Геймплея нет, концепт не зафиксирован. Ветка: `ROGUELIKE_PROJECT_MAIN`. Дизайн и аналитика: `.claude/roguelike`.

## Где что лежит

| Что | Путь |
|---|---|
| Стартовая сцена | `Assets/Scenes/Roguelike/MainScene.unity` (камера, свет, `RoguelikeInitializer`) |
| Сцена главного меню | `Assets/Scenes/Roguelike/MainMenuScene.unity` (камера, свет) |
| Игровая сцена | `Assets/Scenes/Roguelike/GameplayScene.unity` (камера, свет) |
| Код | `Assets/Modules/Roguelike/Scripts/Implementation` |
| Дефы | `Assets/Modules/Roguelike/Resources/Definitions/Roguelike` |
| Окна | `Assets/Modules/Windows/Scripts/Implementation/Roguelike` |
| Префабы окон | `Assets/Modules/Windows/Resources/Prefabs/Views/Roguelike` |
| DI | `Assets/Zenject/Scripts/Roguelike/Installers/ProjectInstaller.cs` |

`Assets/Zenject/Resources/ProjectContext.prefab` в этой ветке ссылается на `Zenject.Scripts.Roguelike.Installers.ProjectInstaller`. Поэтому сцены Space, Приключений и Match-3 в этой ветке не запускаются: их сервисы не зарегистрированы.

## Запуск

`RoguelikeInitializer.Start()` открывает `RoguelikeLoadView` и выполняет задачи по порядку:

1. `RoguelikeDefinitionsInitTask` — загрузка каталога дефов.
2. `RoguelikeStateInitTask` — загрузка или создание профиля.
3. `RoguelikeLoadSceneTask` — `MainMenuScene` заменяет стартовую сцену под загрузчиком.
4. `RoguelikeCameraInitTask` — перенос `CameraSettings` на `Camera.main` сцены меню.
5. `PauseTask` — 0,25 с с полной полосой.
6. `RoguelikeOpenViewTask` — `MainMenuView` под загрузчиком. В окне одна кнопка «Играть».
7. `CloseViewTask` — закрытие загрузчика. Он закрывается, только когда загружены и сцена, и окно.

Смена сцены уничтожает `RoguelikeInitializer` посреди очереди. Очередь продолжается: корутину держит `CoroutineHolder` из `ProjectContext`. Поэтому `Dispose` у `InitializeTasker` нельзя вызывать в `OnDestroy`.

Ошибка задачи останавливает очередь. Коды: `RoguelikeInitErrorCodes`.

## Переход в игру

Кнопка «Играть» вызывает `RoguelikeGameplayLauncher.Launch`. Под `RoguelikeLoadView` он загружает `GameplayScene`, настраивает камеру, открывает `GameplayView`, закрывает `MainMenuView`, последним закрывает загрузчик. Повторное нажатие во время загрузки игнорируется. Если сцена не загрузилась, загрузчик закрывается и игрок остаётся в меню.

`GameplayScene` — игровое поле кор-геймплея (лабиринт, игровые зоны). `GameplayView` — его управление (движение, повороты). Сейчас оба пустые: визуала, логики и механик нет, выхода в меню тоже нет.

## Логи

`Modules.Debug.Scripts.Logger.Logger` зарегистрирован первым в `ProjectInstaller`. Он собирает сообщения Unity и пишет их в `persistentDataPath/Logs/<UTC-дата>.log`, хранятся последние 5 файлов. Файл пишется только при штатном завершении (`Dispose`): после падения или выгрузки приложения лога сессии не будет.

## Экран

Только портрет, без поворота. Опорное разрешение `WindowsManager.prefab` — 1080×2160 (`Expand`). Эти настройки и `ProjectSettings` общие со Space, а там нужна горизонталь: при слиянии веток их не переносить. Решение и причины: `.claude/roguelike/design/screen-orientation.md`.

`RoguelikeLoadView` растянут якорями. Фон выходит за safe area на 512 единиц с каждой стороны, полоса стоит внизу с отступом 64.

## Дефы

`RoguelikeDefinitionsManager.IsReady` требует годный `CameraSettings`. Это сингл-деф с полями `FieldOfView`, `NearClipPlane`, `FarClipPlane`. Положения камеры в нём нет, пока не выбран её тип.

### Комнаты

`RoguelikeRoomDef` — шаблон комнаты. Из комнат собирает уровень `RoguelikeLevelGenerator`, в игре он пока не вызывается. Один JSON в `Definitions/Roguelike/Rooms` — одна комната, id — имя файла.

| Поле | Обязательное | Что это |
|---|---|---|
| `Rows` | Да | Матрица: одна строка на ряд, один символ на клетку. Символы — `RoguelikeRoomSymbols` |
| `Type` | Да | `Normal`, `Start`, `Final`, `Treasure`, `Trader`, `Corridor` |
| `Weight` | Нет, 1 | Частота выбора |
| `IsTransformLocked` | Нет, `false` | Запрет поворота и отражения |

Символ врага, предмета, ловушки или NPC — только возможное место. Под ним, как и под `<` и `>`, всегда пол: `RoguelikeRoomSymbols.IsFloor`. Комнаты не влияют на `IsReady`. Файл, который не удалось разобрать, пропускается с предупреждением и попадает в `RoguelikeDefinitionsManager.LoadIssues`.

Проверки комнат — `RoguelikeRoomsValidation`:

- тип задан, матрица прямоугольная, от 3×3 до 15×15, символы известны;
- `Weight` больше нуля;
- проходы есть, стоят на краю и не в углу; кроме них на краю только стены и пустота;
- пол, проходы и скрытые стены не граничат с пустотой;
- весь пол связан с учётом скрытых стен, каждый проход ведёт на пол;
- проходы `+`, точки `<` и `>` лежат в одной области с проходом, без скрытых стен между ними;
- в `Start` одна `<` и нет `e`, в `Final` одна `>`, в других типах этих точек нет;
- в `Corridor` ровно два прохода `+`, остальные могут быть только `?`;
- в каталоге есть хотя бы по одной комнате `Start`, `Final` и `Normal`.

### Уровни

`RoguelikeLevelDef` — настройки генерации уровня. Один JSON в `Definitions/Roguelike/Levels` — один уровень, id — имя файла. Все поля обязательны: запись без любого из них не загружается и попадает в `LoadIssues`. На `IsReady` уровни не влияют.

| Поле | Что это |
|---|---|
| `RoomCount` | Все комнаты вместе со стартом и комнатами со спуском, но без комнат-коридоров |
| `FinalRoomCount` | Комнаты со спуском. Все ведут на один и тот же следующий уровень |
| `MaxRoomCopies` | Предел одинаковых обычных комнат, комнат со спуском и коридоров |
| `CorridorRoomChance` | Шанс в процентах поставить между комнатами комнату-коридор вместо пустого коридора |
| `Rooms` | Id разрешённых комнат. Сокровищница и торговец возможны, только если они в списке, не больше одной каждой |

Сида в дефе нет: его передают в конструктор `RoguelikeLevelRequest`. Какой деф на какой глубине, пока нигде не задано.

Проверки уровней — `RoguelikeLevelsValidation`: все id из `Rooms` существуют, повторов нет, есть хотя бы по одной комнате `Start`, `Final` и `Normal`. Пределы чисел она не проверяет: при неверных числах конструктор `RoguelikeLevelRequest` бросает `ArgumentOutOfRangeException`.

## Профиль

`RoguelikeStateManager` наследует общий `StateManager<RoguelikeProfile>`. Файл: `persistentDataPath/Roguelike/profile.json`. В профиле одно поле, `PlayerId`.

`PlayerId` выдаёт `EnsureRoguelikePlayerIdStateAction`, а не `CreateNewState`: базовая загрузка создаёт новый стейт дважды, и случайный id в памяти разошёлся бы с записанным. Прогресс игрока меняют только стейт-экшены. Файл пишется после каждых 10 успешных экшенов и при выходе, экшен может потребовать запись сразу.

## Окно читов

`Tools/Roguelike/Cheats`, код в `Assets/Modules/Roguelike/Scripts/Editor/Cheats`. Устроено как `Tools/Space`: фильтр, `Reload`, секции-foldout.

- `Profile` — путь к файлу, кнопка папки, `PlayerId`. В Play читает `RoguelikeStateManager`, вне Play — файл.
- `Definitions` — кнопки **Open room editor** и **Open level editor**, кнопка **Test definitions** (работает без Play) и, в Play, загруженные дефы.

Новая секция: наследник `CheatSectionBase` плюс строка в `RoguelikeCheatSectionsProvider`. Проверки дефов лежат в `RoguelikeDefinitionsValidation`. Это отчёт, запуск он не блокирует.

## Редактор комнат

`Tools/Roguelike/Rooms`, код в `Assets/Modules/Roguelike/Scripts/Editor/Rooms`. Создаёт, копирует, переименовывает и удаляет комнаты, рисует матрицу по сетке, меняет размер и свойства.

- `RoguelikeRoomsEditorWindow` — окно. Левая кнопка мыши рисует, правая берёт символ с клетки.
- `RoguelikeRoomDocument` — рабочая копия комнаты. Через неё работает Undo, несохранённые правки переживают перекомпиляцию.
- `RoguelikeRoomFiles` — чтение и запись JSON, общая часть с уровнями в `RoguelikeDefinitionFiles`. Необязательные поля со значением по умолчанию в файл не пишутся.
- `RoguelikeRoomSymbolStyles` — цвета и подписи символов. Новый символ добавлять и сюда, и в `RoguelikeRoomSymbols`.
- Повороты и отражения считает `RoguelikeRoomTransforms`. Он лежит в игровом коде, чтобы им пользовался и генератор.

Замечания `RoguelikeRoomsValidation` видны сразу, но сохранить комнату с ними можно. Удаление переносит файл в корзину системы.

## Генератор уровней

Код в `Assets/Modules/Roguelike/Scripts/Implementation/Generation`. В игре пока не вызывается и в DI не зарегистрирован.

- `RoguelikeLevelGenerator` — обычный класс, получает `RoguelikeDefinitionsManager` и `RoguelikeLevelChecker` через конструктор. Те же комнаты и тот же запрос дают тот же уровень.
- `RoguelikeLevelRequest` — что собрать: сид и деф уровня, `new RoguelikeLevelRequest(seed, level)`.
- Комната `Corridor` стоит вплотную к обеим соседним и всегда сквозная. Она есть в `RoguelikeLevel.Rooms`, без неё считает `MainRoomCount`. Соседство комнат через такие коридоры определяет `RoguelikeRoomLinks`.
- `RoguelikeLevel` — готовая матрица, список комнат с местом и вариантом поворота, список соединений. В матрице остаются только соединённые проходы, все они `+`; неиспользованные `?` становятся стенами. Символы врагов, предметов, ловушек и NPC сохраняются: содержимое выбирает будущий отдельный шаг.
- `RoguelikeLevelDraft` — уровень в процессе сборки, следит, чтобы ничего не пересеклось. `RoguelikeCorridorRoute` — коридор шириной 1, длиной до 6, не больше одного поворота.
- `RoguelikeLevelChecker` — проверка готового уровня по матрице.
- `RoguelikeRandom` — свой генератор случайных чисел, чтобы результат не зависел от платформы.

До 20 попыток. Уровень с кольцом принимается сразу, без кольца — если за все попытки лучшего нет. Если не собрался ни один, берётся запасная схема из трёх комнат с одним спуском (`IsFallback`). `Level` может быть `null`, если не удалась и она.

Генератор рассчитан на комнаты, которые проходят **Test definitions**. Комнату с непрямоугольной матрицей он пропускает.

`Tools/Roguelike/Level` (`Scripts/Editor/Levels`) показывает уровень по сиду и прогоняет 500 уровней со статистикой.

- Кнопка **Apply settings** переносит в окно настройки дефа, выбранного в списке. Сам выбор в списке ничего не меняет.
- Настройки можно менять в окне, карта сразу их учитывает. В файл они попадают только по кнопке **Save to …**.
- **Create** и **Copy** создают новый деф. Переименовать или удалить его можно в окне Project.

## Чего пока нет

Локализации, хинтов, ввода и мира ECS.
