# Модуль Roguelike

**Последнее обновление:** 2026-12-29

Прототип. Есть запуск, генерация уровня, его сохранение и показ в 3D. Ходьбы и механик нет. Ветка: `ROGUELIKE_PROJECT_MAIN`. Дизайн и аналитика: `.claude/roguelike`.

## Где что лежит

| Что | Путь |
|---|---|
| Стартовая сцена | `Assets/Scenes/Roguelike/MainScene.unity` (камера, свет, `RoguelikeInitializer`) |
| Сцена главного меню | `Assets/Scenes/Roguelike/MainMenuScene.unity` (камера, свет) |
| Игровая сцена | `Assets/Scenes/Roguelike/GameplayScene.unity` (камера, свет) |
| Код | `Assets/Modules/Roguelike/Scripts/Implementation` |
| Шейдер уровня | `Assets/Modules/Roguelike/Art/Shaders` |
| Временные текстуры стилей, общий материал `Level.mat` | `Assets/Modules/Roguelike/Resources/Styles/Roguelike` |
| Тесты (EditMode) | `Assets/Modules/Roguelike/Scripts/Editor/Tests` |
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

Кнопка «Играть» вызывает `RoguelikeGameplayLauncher.Launch`. Под `RoguelikeLoadView` он выполняет:

1. `RoguelikeRaidInitTask` — если в профиле нет вылазки, создаёт её. Стоит первым: при ошибке игрок остаётся в меню.
2. Загрузка `GameplayScene` и настройка камеры.
3. `RoguelikeShowLevelTask` — строит уровень из профиля.
4. Открывает `GameplayView`, закрывает `MainMenuView`, последним закрывает загрузчик.

Повторное нажатие во время загрузки игнорируется.

`GameplayScene` — игровое поле кор-геймплея (лабиринт, игровые зоны). `GameplayView` — его управление (движение, повороты). Окно пока пустое, выхода в меню нет.

## Вылазка

`RoguelikeRaidStarter` создаёт вылазку: собирает `Level_01` по новому сиду и сразу пишет карту в профиль через `StartRoguelikeRaidStateAction`. Если вылазка уже есть, генератор не вызывается. Если генератор не собрал уровень или файл не записался, вылазка не создаётся и игрок остаётся в меню.

В профиле лежит вся карта (`RoguelikeLevelState`: ряды, комнаты, соединения), а не только сид. Поэтому правка дефа комнаты не меняет начатый уровень. `RoguelikeLevelStateMapper` переводит `RoguelikeLevel` в состояние и обратно, а `IsUsable` проверяет сохранённую карту: есть вход, комнаты лежат внутри неё. Вылазка с негодной картой не заменяется новой, игрок остаётся в меню.

Стиль в профиль не пишется: в нём есть `LevelId`, а вид берётся из дефа уровня при каждом показе. Закончить вылазку в игре пока нельзя, только читом.

## Уровень на сцене

Код в `Scripts/Implementation/LevelScene`. `RoguelikeLevelPresenter.TryShow()` строит уровень только из профиля, для новой и для загруженной вылазки одинаково, и ставит камеру на `<`.

- `RoguelikeLevelGeometry` — размеры: клетка 2, высота 2, глаза на высоте 1. Ряды карты идут вниз, то есть в сторону `-z`.
- `RoguelikeLevelMeshBuilder` — пол, потолок и стены по матрице, только видимые грани. Скрытая стена неотличима от обычной. `<` — шахта вверх, `>` — колодец с бортиком. Символы содержимого рисуются как пол, если стиль не задал им свой вид.
- `RoguelikeDoorFinder` — двери. У комнат вплотную два прохода подряд, но дверь одна. Двери — отдельные объекты и пока только картинка.
- `RoguelikeLevelRoot` — объект на сцене: по мешу на комнату и на коридор. Меши и материалы (по одному на текстуру) создаются в игре и удаляются вместе с ним.
- `RoguelikeLevelStyleLoader` — загружает текстуры и префабы стиля и проверяет их. `RoguelikeLevelStyle` — готовый результат. Поля дефа — в разделе «Стили».
- `RoguelikeLevelLighting` передаёт темноту и свет стиля шейдеру `Roguelike/Level`. Источников света Unity нет: темнота растёт с расстоянием ступенями, до 4 пятен света — у `<` и `>`. Число пятен задано и в коде, и в шейдере. Пятно освещает только свою комнату и обрывается посередине прохода, где стоит дверь. Проект в линейном цветовом пространстве, а глобальные цвета шейдера Unity сама не переводит: передавать `color.linear`.
- `RoguelikeCameraFrame` — держит 3D-окно с пропорцией 0,9 у верха safe area. Место под ним чёрное, для кнопок.

Если стиль уровня не найден или сломан, `RoguelikeLevelPresenter` пишет ошибку и показывает уровень в стиле `Dungeon`.

## Логи

`Modules.Debug.Scripts.Logger.Logger` зарегистрирован первым в `ProjectInstaller`. Он собирает сообщения Unity и пишет их в `persistentDataPath/Logs/<UTC-дата>.log`, хранятся последние 5 файлов. Файл пишется только при штатном завершении (`Dispose`): после падения или выгрузки приложения лога сессии не будет.

## Экран

Только портрет, без поворота. Опорное разрешение `WindowsManager.prefab` — 1080×2160 (`Expand`). Эти настройки и `ProjectSettings` общие со Space, а там нужна горизонталь: при слиянии веток их не переносить. Решение и причины: `.claude/roguelike/design/screen-orientation.md`.

`RoguelikeLoadView` растянут якорями. Фон выходит за safe area на 512 единиц с каждой стороны, полоса стоит внизу с отступом 64.

## Дефы

`RoguelikeDefinitionsManager.IsReady` требует годный `CameraSettings`. Это сингл-деф с полями `FieldOfView`, `NearClipPlane`, `FarClipPlane`. Положения камеры в нём нет, пока не выбран её тип.

### Комнаты

`RoguelikeRoomDef` — шаблон комнаты. Из комнат собирает уровень `RoguelikeLevelGenerator`. Один JSON в `Definitions/Roguelike/Rooms` — одна комната, id — имя файла.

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
| `Style` | Id стиля из `Definitions/Roguelike/Styles`. На генерацию не влияет |
| `RoomCount` | Все комнаты вместе со стартом и комнатами со спуском, но без комнат-коридоров |
| `FinalRoomCount` | Комнаты со спуском. Все ведут на один и тот же следующий уровень |
| `MaxRoomCopies` | Предел одинаковых обычных комнат, комнат со спуском и коридоров |
| `CorridorRoomChance` | Шанс в процентах поставить между комнатами комнату-коридор вместо пустого коридора |
| `Rooms` | Id разрешённых комнат. Сокровищница и торговец возможны, только если они в списке, не больше одной каждой |

Сида в дефе нет: его передают в конструктор `RoguelikeLevelRequest`. Какой деф на какой глубине, пока нигде не задано.

Проверки уровней — `RoguelikeLevelsValidation`: стиль существует, все id из `Rooms` существуют, повторов нет, есть хотя бы по одной комнате `Start`, `Final` и `Normal`. Пределы чисел она не проверяет: при неверных числах конструктор `RoguelikeLevelRequest` бросает `ArgumentOutOfRangeException`.

### Стили

`RoguelikeLevelStyleDef` — как выглядит уровень. Один JSON в `Definitions/Roguelike/Styles` — один стиль, id — имя файла, на него ссылается `Style` уровня. Сейчас есть один, `Dungeon`. Он же запасной, поэтому удалять его нельзя. Поля `Cells` и `Light` обязательны. На `IsReady` стили не влияют.

`Cells` — вид клеток: ключ — символ карты из `RoguelikeRoomSymbols`, значение — `RoguelikeStyleCellDef`. Пути — от папки `Resources`, без расширения.

| Поле | Что это |
|---|---|
| `Texture` | У `#` — стена, у `+` — дверь, у `<` и `>` — стенки шахты и колодца, у остальных — пол |
| `CeilingTexture` | Потолок над клеткой |
| `Object` | Префаб на полу в центре клетки. У `+`, `<` и `>` заменяет встроенную дверь, шахту или колодец |

- Обязательны `#` с `Texture` (и только с ней) и `.` с `Texture` и `CeilingTexture`.
- Остальные символы можно не указывать: у них вид обычного пола, у `<` и `>` — текстура стены. Без `+` дверей в стиле нет.
- `S`, `?` и пробел указывать нельзя: скрытая стена не должна отличаться от обычной.

`Light` — `RoguelikeStyleLightDef`, обязательны все поля. Расстояния в клетках, цвета вида `#FF9E47`.

| Поле | Что это |
|---|---|
| `BrightDistance`, `DarkDistance` | До первого видно полностью, дальше второго — только темнота |
| `DarknessColor` | Цвет темноты |
| `Steps` | Число ступеней от света к темноте |
| `Dithering`, `DitherPixelSize` | Сила точечного узора между ступенями, от 0 до 1, и размер точки в пикселях экрана |
| `EntranceColor`, `DescentColor` | Свет у `<` и у `>`. Цвет `<` задаёт и свечение шахты |
| `SpotRadius`, `SpotPower` | Радиус и сила этих пятен |

Текстура — горизонтальная полоса квадратных плиток, вариант для клетки выбирается по её месту. У `Dungeon` плитки 48×48: по 4 у стены, пола и потолка, одна у двери. Импорт: фильтр `Point`, без mip и сжатия, `Non-Power of 2` — `None`.

**Test definitions** проверяет стили тем же `RoguelikeLevelStyleLoader`, что и игра: символы, наличие ассетов, ширину полосы, числа и цвета света.

Новый стиль: текстуры в `Resources/Styles/Roguelike/<Стиль>`, JSON в `Definitions/Roguelike/Styles`, затем выбрать его в поле **Style** окна `Tools/Roguelike/Level`.

## Профиль

`RoguelikeStateManager` наследует общий `StateManager<RoguelikeProfile>`. Файл: `persistentDataPath/Roguelike/profile.json`. Поля: `PlayerId` и `Raid` (текущая вылазка, `null` — её нет). Старт и сброс вылазки пишут файл сразу.

Пишет `RoguelikeSaveManager`: сначала `.tmp`, затем прежний файл становится `.bak`, а `.tmp` — основным. Если основной файл не читается, берётся `.tmp` (и сразу становится основным), потом `.bak`; испорченный остаётся рядом как `.corrupt`. Шифрования нет.

`PlayerId` выдаёт `EnsureRoguelikePlayerIdStateAction`, а не `CreateNewState`: базовая загрузка создаёт новый стейт дважды, и случайный id в памяти разошёлся бы с записанным. Прогресс игрока меняют только стейт-экшены. Файл пишется после каждых 10 успешных экшенов и при выходе, экшен может потребовать запись сразу.

## Окно читов

`Tools/Roguelike/Cheats`, код в `Assets/Modules/Roguelike/Scripts/Editor/Cheats`. Устроено как `Tools/Space`: фильтр, `Reload`, секции-foldout.

- `Profile` — путь к файлу, кнопка папки, `PlayerId`. В Play читает `RoguelikeStateManager`, вне Play — файл.
- `Raid` — только в Play: заменить вылазку уровнем с заданными id и сидом, сбросить её, осмотреть уровень по комнатам. Временная замена ходьбе и выходу.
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

Код в `Assets/Modules/Roguelike/Scripts/Implementation/Generation`. В игре его вызывает `RoguelikeRaidStarter`.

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

Локализации, хинтов, ввода, ходьбы и содержимого клеток. ECS не планируется: `.claude/roguelike/tech/raid-architecture.md`.
