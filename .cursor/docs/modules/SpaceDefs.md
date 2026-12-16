# Дефы Space

**Последнее обновление:** 2026-12-15

Справочник каталога подпроекта Space. Это не каталог Приключений и не Match-3: `DefinitionsManager` из [Definitions.md](Definitions.md) эти записи не читает.

Связанные документы:

- [Space.md](Space.md) — куда класть код модуля и что уже собрано
- [план прототипа](../../plans/SPACE/SPACE_рабочий_прототип_план_2026-11-19.md) — очереди и формула времени

## Где лежат записи

Код: `Assets/Modules/Space/Scripts/Implementation/Definitions`.  
JSON: `Assets/Modules/Space/Resources/Definitions/Space`.

| Def | Базовый класс | JSON-папка | Словарь |
|---|---|---|---|
| `SpaceHullDef` | `AbstractDefinition` | `Definitions/Space/Hulls` | `SpaceDefinitionsManager.Hulls` |
| `SpacePerkDef` | `AbstractDefinition` | `Definitions/Space/Perks` | `SpaceDefinitionsManager.Perks`. Пустой каталог допустим и старт Play не останавливает |
| `SpaceSkillDef` | `AbstractDefinition` | `Definitions/Space/Skills` | `SpaceDefinitionsManager.Skills`. Пустой каталог допустим и старт Play не останавливает |
| `SpaceSkillsSettingsDef` | `AbstractDefinition` | `Definitions/Space/SkillsSettings/SkillsSettings` | `SpaceDefinitionsManager.SkillsSettings`. Одна запись, не словарь. Отсутствие записи старт Play не останавливает: базовый уровень тогда 0 |
| `SpaceModuleDef` | `AbstractDefinition` | `Definitions/Space/Modules` | `SpaceDefinitionsManager.Modules` |
| `SpaceAmmoDef` | `AbstractDefinition` | `Definitions/Space/Ammo` | `SpaceDefinitionsManager.Ammo`. Пустой каталог допустим и старт Play не останавливает |
| `SpaceCommandDef` | `AbstractDefinition` | `Definitions/Space/Commands` | `SpaceDefinitionsManager.Commands` |
| `SpaceTimedTargetDef` | `AbstractDefinition` | `Definitions/Space/TimedTargets` | `SpaceDefinitionsManager.TimedTargets`. Временная запись, будет удалена |
| `SpaceSectorDef` | `AbstractDefinition` | `Definitions/Space/Sectors` | `SpaceDefinitionsManager.Sectors` |
| `SpaceNonPlayerCharacterDef` | `AbstractDefinition` | `Definitions/Space/NonPlayerCharacters` | `SpaceDefinitionsManager.NonPlayerCharacters`. Неигровой персонаж для появления в секторе: корпус, модули, дополнительные перки, уровни навыков и отношение |
| `SpaceObjectDef` | `AbstractDefinition` | `Definitions/Space/Objects` | `SpaceDefinitionsManager.Objects` |
| `SpaceCameraSettingsDef` | `AbstractDefinition` | `Definitions/Space/CameraSettings/CameraSettings` | `SpaceDefinitionsManager.CameraSettings`. Одна запись, не словарь |
| `SpaceMarkerSettingsDef` | `AbstractDefinition` | `Definitions/Space/MarkerSettings/MarkerSettings` | `SpaceDefinitionsManager.MarkerSettings`. Одна запись, не словарь. Картинки типов тел, кроме `Ship`, и радиус круга. Корабль картинку отсюда не читает |
| `SpaceLootSettingsDef` | `AbstractDefinition` | `Definitions/Space/LootSettings/LootSettings` | `SpaceDefinitionsManager.LootSettings`. Одна запись, не словарь. Дистанция, с которой команда `loot` открывает трюм остова или контейнера |

`Id` в JSON не пишется. `SpaceDefinitionLoader` ставит его из имени файла (`approach.json` → `approach`). Файл из одних пробелов пропускается. Повторный id пропускается с предупреждением, в словарь остаётся первая запись. Битый JSON из загрузчика не глотается: исключение выходит из `Init` до `IsReady`.

Перечисления пишутся строковым именем (`"Skill"`, `"Production"`). Загрузчик использует `StringEnumConverter`.

## Как каталог попадает в игру

`ProjectInstaller` регистрирует `SpaceDefinitionsManager`. На старте сцены `SpaceDefinitionsInitTask` вызывает `Init()`. Каталог готов, только если сразу выполнены все условия:

- хотя бы один корпус, один модуль и одна команда;
- у каждой цели `BaseTimeMs` не меньше 1;
- среди целей есть все пять значений `SpaceQueueType`;
- среди целей с `Type = Skill` есть хотя бы три разных `BaseTimeMs`;
- `CameraSettings` загружен и пригоден: минимум дистанции больше нуля и меньше максимума, старт наклона внутри диапазона, чувствительность, шаг зума и порог перетаскивания больше нуля;
- у каждого корпуса `CameraDistance` лежит внутри минимума и максимума камеры, `Radius` не меньше нуля, манёвренность больше нуля, `Name`, `Description` и `IconResourcesPath` не пустые, `SizeType` задан, каждый `CommandId` указывает на пригодную команду и не повторяется;
- у каждой команды непустые `Name`, `Description` и `IconResourcesPath`, а в `ObjectTypes` и `Relations` хотя бы по одному неповторяющемуся значению;
- у каждого модуля непустые `Name`, `Description` и `IconResourcesPath`, и те же правила для `CommandIds`;
- `MarkerSettings` загружен, `MenuRadius` больше нуля и покрывает каждое значение `SpaceObjectType`, кроме `Ship`, ровно одной непустой картинкой;
- `LootSettings` загружен и `LootMeters` больше нуля. Ноль, пустое поле, NaN и отрицательное число останавливают старт Play;
- среди модулей есть пригодный двигатель: в `SizeParameters` хотя бы одна строка, размеры не повторяются, в каждой скорость и инерция больше нуля. Строка на каждый `SpaceSizeType` не обязательна;
- хотя бы один объект, и у каждого масштаб больше нуля, а радиус не меньше нуля;
- хотя бы один сектор, и у каждого есть имя сцены, расстановка из известных объектов и хотя бы одна точка спавна;
- хотя бы один неигровой персонаж (`SpaceNonPlayerCharacterDef`), и каждый пригоден: `HullId` указывает на загруженный корпус, каждый непустой модуль существует и входит в тип и размер своего гнезда, каждый дополнительный перк существует, каждый навык существует и его уровень от 0 до числа ступеней. Пустые списки модулей, перков и навыков допустимы. Пустая строка модуля — пустое гнездо. `Relation` в эту проверку не входит.

Иначе задача старта падает с кодом `SpaceInitErrorCodes.DEFINITIONS` (2). В Play окно `Tools/Space`, секция Definitions, показывает словари каталога, в том числе неигровых персонажей, одиночную запись камеры и дистанцию лута. Вне Play эта часть секции пишет, что менеджера нет.

## Проверка дефов кнопкой

Это отчёт, не запрет запуска. Кнопка **Test definitions** стоит вверху секции Definitions окна `Tools/Space` и работает без Play.

Кнопка создаёт новый `SpaceDefinitionsManager` и вызывает его `Init()`. В отчёт попадают только те записи, которые этот менеджер загружает для сборки: корпуса, перки, модули, батарейки, команды, объекты, сектора, неигровые персонажи, временные цели, камера, настройки меток и настройки лута. Батарейки каталог читает, отдельных строк отчёта по ним нет. Список проблем собирает `Assets/Modules/Space/Scripts/Editor/Cheats/SpaceDefinitionsValidation.cs`, метод `Test()`. Условий в JSON нет: каждое требование — отдельная строка в методе `Check*` этого файла. Повторное нажатие читает каталог заново.

Кнопка строже старта Play там, где проверяет файлы и связи, которых `IsReady` не открывает:

- спрайт по непустому `IconResourcesPath` реально грузится из `Resources`;
- префаб корпуса обязателен и грузится; у объекта префаб проверяется, только если путь указан;
- сцена сектора с именем `SceneName` есть в проекте;
- поза расстановки конечная;
- у **каждого** модуля есть непустой `SizeParameters`. Пустой список и отсутствующее поле — одна ошибка. У `shield_s` списка нет, поэтому кнопка его покажет. У `laser_a` есть строка `S`. Старт Play из-за этого не падает: там строки `SizeParameters` обязательны только у двигателя;
- у модуля с типом `Weapon` в каждой строке `SizeParameters` дальность и `ShotsPerSecondMilli` не меньше нуля и не NaN. Ноль допустим. Урон с этой строки снят. Слежение, шанс крита, обойма и перезарядка этой кнопкой пока не проверяются. Старт Play из-за этого не падает;
- у **каждого** корпуса ровно одно гнездо принимает `Engine`, и в его списке нет других типов. Ноль таких гнёзд, второе гнездо с `Engine` и `Engine` рядом с другим типом попадают в отчёт. Старт Play из-за этого не падает;
- у **каждого** корпуса ровно одно гнездо принимает `Shield`, и в его списке нет других типов. Ноль, второе гнездо и `Shield` рядом с другим типом попадают в отчёт. `ShieldExtender` этим гнездом не считается: его можно писать рядом с другими типами и в нескольких гнёздах. Старт Play из-за этого не падает;
- у корпуса в `PerkIds` каждая строка не пустая и указывает на загруженный `SpacePerkDef`. Пустой список и отсутствующее поле ошибкой не являются. Имя, описание и эффекты самого перка эта кнопка пока не проверяет. Старт Play из-за битой ссылки не падает;
- у навыка есть хотя бы один уровень, `TimeMs` не короче 1 мс, теги не пустые и не повторяются. Пустой список тегов допустим. Каждый id перка на уровне не пустой, не повторяется на этом уровне и указывает на загруженный перк. Рестрикшен уровня имеет тип `SpaceSkillLevel`, непустой id существующего навыка и уровень от 0 до числа уровней этого навыка. Имя и описание навыка кнопка не проверяет. Старт Play из-за этого не падает;
- `SkillsSettings` загружен, `InitialLevel` не меньше нуля. Каждая добавка называет существующий навык, прибавляет хотя бы 1 уровень и не повторяет id. Сумма базы и добавки не выше числа уровней навыка. Пустой список добавок допустим.
- у корпуса `HullStrength` больше нуля. Ноль, пустое поле, NaN и бесконечность попадают в отчёт. Старт Play из-за этого не падает.
- у модуля с типом `Shield` поле `ShieldPoints` не меньше нуля и не NaN. Ноль допустим. У остальных типов поле не читается. `RechargeDelayMs` и `RechargePointsPerSecond` кнопка не проверяет. Старт Play из-за этого не падает.
- у корпуса непустой `Wreck` указывает на загруженный объект с типом `Wreck`. Пустая строка и отсутствующее поле ошибкой не являются. Префаб этого объекта проверяется общей строкой объекта: путь пустой — вида нет, путь задан — префаб должен грузиться. Старт Play из-за битой ссылки не падает.

Остальные условия кнопки совпадают с готовностью каталога: пустые имя, описание и иконка, повтор или битая ссылка `CommandIds`, пустые или повторяющиеся `ObjectTypes` и `Relations`, радиус и манёвренность корпуса, дистанция камеры внутри пределов, масштаб и радиус объекта, годность камеры, `LootMeters` больше нуля, одна картинка метки на каждый `SpaceObjectType` кроме `Ship`, `MenuRadius` больше нуля, `BaseTimeMs` не короче 1 мс, все пять видов очередей и три разные длительности навыков, у двигателя в каждой строке `SizeParameters` скорость и инерция больше нуля и размеры не повторяются, у сектора есть хотя бы одна точка спавна и каждая запись расстановки указывает на существующий пригодный объект, у каждого неигрового персонажа есть загруженный корпус, модули входят в гнёзда, дополнительные перки и навыки существуют, уровень навыка лежит от 0 до числа ступеней. Пустой каталог неигровых персонажей тоже останавливает Play.

Установка модуля в ангар эту кнопку не вызывает. Она смотрит `AllowsSlotSize` и тип гнезда. Второй модуль типа `Engine` или `Shield` на тот же корабль она не ставит, даже если в дефе два таких гнезда. `ShieldExtender` можно ставить в каждое гнездо, которое его принимает. Двигатель без строк `SizeParameters` кнопка уже бракует, а `AllowsSlotSize` при совпадении `SizeType` его ещё пропускает.

Полёт по приказу эти записи пока не читает: нет компонента намерения, и корпус стоит. Загрузка сектора и точка корабля читают `SpaceSectorDef`: старт передаёт id сектора в `SpaceSectorLoad`, сцена берётся из `SceneName`. Одна точка спавна используется как есть, несколько выбираются случайно. `SpaceSectorBodies` создаёт сущности расстановки в уже поднятом мире. Камера читает `CameraSettings` и `CameraDistance` корпуса. В секторе стартовая дистанция берётся с корпуса, поворот и наклон — с камеры. На станции дистанция корпуса не применяется, остаются поворот и наклон камеры. Очередь умеет взять цель по id: `TryEnqueue` сверяет, что `SpaceTimedTargetDef.Type` совпадает с очередью. Эта сверка временная: см. раздел ниже.

## Поля

`Id` у коллекций и у одиночной записи камеры — `string`, `[JsonIgnore]`, в JSON нет.

| Def | Поле | Тип | В JSON | Смысл |
|---|---|---|---|---|
| `SpaceSectorDef` | `SceneName` | `string` | `SceneName` | имя сцены в Build Settings, которую грузить для этого сектора |
| `SpaceSectorDef` | `Placements` | `List<SpaceSectorPlacement>` | `Placements` | расстановка тел. Корабль игрока в список не входит |
| `SpaceSectorPlacement` | `ObjectId` | `string` | `ObjectId` | id `SpaceObjectDef` |
| `SpaceSectorPlacement` | `X` | `float` | `X` | метры в сцене сектора, ось вправо |
| `SpaceSectorPlacement` | `Y` | `float` | `Y` | метры в сцене сектора, ось вверх |
| `SpaceSectorPlacement` | `Z` | `float` | `Z` | метры в сцене сектора, ось вперёд |
| `SpaceSectorPlacement` | `Yaw` | `float` | `Yaw` | градусы вокруг вертикали. `0` — нос по +Z. Положительный угол поворачивает нос к +X |
| `SpaceObjectDef` | `ObjectType` | `SpaceObjectType` | `ObjectType` | `PointOfInterest`, `Station`, `Asteroid`, `Spawn`, `Wreck`, `Container`. `Ship` в расстановке не пишется: это тип метки корпуса. `Container` пока только тип и картинка метки, сущности контейнера нет |
| `SpaceObjectDef` | `VisualResourcesPath` | `string` | `VisualResourcesPath` | путь префаба в `Resources`. Пустая строка — сущность без объекта |
| `SpaceObjectDef` | `UniformScale` | `float` | `UniformScale` | единый масштаб префаба. На расстановке не переопределяется |
| `SpaceObjectDef` | `Radius` | `float` | `Radius` | радиус сферы в метрах. Ноль не отталкивает другие тела |
| `SpaceObjectDef` | `CommandIds` | `List<string>` | `CommandIds` | id команд, которые этот объект мог бы принять. Круг метки их не читает |
| `SpaceHullDef` | `Name` | `string` | `Name` | ключ локализации названия. Круг его не читает |
| `SpaceHullDef` | `Description` | `string` | `Description` | ключ локализации описания. Круг его не читает |
| `SpaceHullDef` | `Slots` | `List<SpaceHullSlotDef>` | `Slots` | гнёзда корпуса. У гнезда свой тип и свой типоразмер, не id модуля |
| `SpaceHullSlotDef` | `SlotTypes` | `List<SpaceSlotType>` | `SlotTypes` | какие типы модулей гнездо принимает. Один элемент — гнездо только для него. Несколько — в то же гнездо встаёт любой из списка. Пустой список не принимает ничего. Старая строка `SlotType` читается как список из одного типа. На корпусе ровно одно гнездо только под `Engine` и ровно одно только под `Shield`: это один двигатель и один щит. `ShieldExtender` можно ставить в список рядом с другими типами и повторять в нескольких гнёздах |
| `SpaceHullSlotDef` | `SizeType` | `SpaceSizeType` | `SizeType` | типоразмер гнезда. С ним сравниваются `SizeParameters` модуля |
| `SpaceHullDef` | `CommandIds` | `List<string>` | `CommandIds` | id `SpaceCommandDef`, которые этот корпус игрока умеет отдать. Чужой корпус в круг не подмешивается |
| `SpaceHullDef` | `PerkIds` | `List<string>` | `PerkIds` | необязательный список id `SpacePerkDef`. Пусто — особенностей нет |
| `SpacePerkDef` | `Name` | `string` | `Name` | ключ локализации названия |
| `SpacePerkDef` | `Description` | `string` | `Description` | ключ локализации описания |
| `SpacePerkDef` | `Effects` | `List<SpacePerkEffect>` | `Effects` | изменения характеристик. Несколько записей одной характеристики складываются |
| `SpacePerkEffect` | `Stat` | `SpacePerkStat` | `Stat` | какая база меняется: `EngineSpeed`, `Maneuverability`, `Inertia`, `WeaponDamage`, `WeaponRange`, `WeaponRate`, `Shield`, `ShieldRechargeDelay`, `ShieldRechargeRate`, `HullStrength`, `CargoCells`, `SkillStudySpeed` |
| `SpacePerkEffect` | `DeltaMilli` | `int` | `DeltaMilli` | процентная добавка к 1000, либо штуки, если включён `IsAbsolute`. Смысл числа и формула — в разделе «Перки» |
| `SpacePerkEffect` | `IsAbsolute` | `bool` | `IsAbsolute` | выключено или поле отсутствует — `DeltaMilli` это проценты. Включено — `DeltaMilli` прибавляется к базе как единицы |
| `SpacePerkEffect` | `Tag` | `string` | `Tag` | читается только у `SkillStudySpeed`. Пусто — любой навык. Иначе навык ускоряется, только если этот тег есть в его `Tags` |
| `SpaceSkillDef` | `Name` | `string` | `Name` | ключ локализации названия |
| `SpaceSkillDef` | `Description` | `string` | `Description` | ключ локализации описания |
| `SpaceSkillDef` | `Hidden` | `bool` | `Hidden` | включено — в новый профиль само не попадает |
| `SpaceSkillDef` | `Disabled` | `bool` | `Disabled` | включено — не показывается и не участвует в расчёте. Уже записанная строка профиля остаётся |
| `SpaceSkillDef` | `Tags` | `List<string>` | `Tags` | метки вида навыка. Пустой список допустим |
| `SpaceSkillDef` | `Levels` | `List<SpaceSkillLevelDef>` | `Levels` | ступени с первой. Пустой список не задаёт ни одного изучаемого уровня |
| `SpaceSkillLevelDef` | `TimeMs` | `long` | `TimeMs` | база времени изучения этой ступени, миллисекунды |
| `SpaceSkillLevelDef` | `Restrictions` | `List<Restriction>` | `Restrictions` | что нужно, чтобы учить эту ступень. Пустой список и отсутствующее поле значат «можно» |
| `SpaceSkillLevelDef` | `PerkIds` | `List<string>` | `PerkIds` | перки, которые добавляет эта ступень. Пустой список ступень ничего не даёт |
| `SpaceSkillsSettingsDef` | `InitialLevel` | `int` | `InitialLevel` | базовый изученный уровень нового обычного навыка |
| `SpaceSkillsSettingsDef` | `BonusLevels` | `List<SpaceSkillBonusLevel>` | `BonusLevels` | дополнительные уровни поверх базы для названных навыков |
| `SpaceSkillBonusLevel` | `SkillId` | `string` | `SkillId` | id навыка |
| `SpaceSkillBonusLevel` | `Levels` | `int` | `Levels` | сколько уровней прибавить к `InitialLevel` |
| `SpaceHullDef` | `VisualResourcesPath` | `string` | `VisualResourcesPath` | путь в `Resources` на префаб корпуса. Пустой путь корпус в сцену не ставит |
| `SpaceHullDef` | `Wreck` | `string` | `Wreck` | id объекта с типом `Wreck`. Пустая строка остов не ставит: разрушенный корпус остаётся. Префаб, масштаб и радиус читаются с этого объекта |
| `SpaceHullDef` | `IconResourcesPath` | `string` | `IconResourcesPath` | картинка метки этого корпуса. Путь в `Resources` на спрайт |
| `SpaceHullDef` | `CameraDistance` | `float` | `CameraDistance` | стартовая дистанция камеры в секторе. На станции не применяется |
| `SpaceHullDef` | `Radius` | `float` | `Radius` | радиус сферы корпуса в метрах |
| `SpaceHullDef` | `ManeuverabilityDegreesPerSecond` | `float` | `ManeuverabilityDegreesPerSecond` | насколько быстро нос поворачивается к желаемому рысканию. Форма корпуса, не двигатель |
| `SpaceHullDef` | `HullStrength` | `float` | `HullStrength` | прочность корпуса. Больше нуля. Перки стата `HullStrength` масштабируют это число. В полёт копируется как стартовый пул `SpaceHullPoints`. Текущее значение в профиль не пишется: следующий вход начинает корпус полным |
| `SpaceHullDef` | `CargoCells` | `int` | `CargoCells` | база ячеек трюма. Перки стата `CargoCells` масштабируют её той же формулой. В трюм идёт округление вверх: 8.1 становится 9. В стейте лежат только занятые ячейки |
| `SpaceHullDef` | `DamageModifiers` | `List<SpaceDamageModifier>` | `DamageModifiers` | модификаторы входящего урона слоя корпуса. Нет записи типа — множитель 1. Пустой список допустим |
| `SpaceHullDef` | `SizeType` | `SpaceSizeType` | `SizeType` | типоразмер корпуса: `XXS` люди и боеприпасы, `XS` дроны, `S` лёгкий истребитель, затем `M`, `L`, `XL`, `XXL` |
| `SpaceNonPlayerCharacterDef` | `HullId` | `string` | `HullId` | id корпуса. Должен быть загружен, иначе каталог не готов |
| `SpaceNonPlayerCharacterDef` | `ModuleIds` | `List<string>` | `ModuleIds` | модули по индексу гнезда корпуса. Пустая строка — пустое гнездо. Непустой id должен существовать и входить в тип и размер этого гнезда. Список короче гнёзд оставляет хвост пустым. Запись дальше последнего гнезда каталог бракует |
| `SpaceNonPlayerCharacterDef` | `PerkIds` | `List<string>` | `PerkIds` | дополнительные перки сверх корпуса, модулей и навыков. Пустой список допустим. Каждый id должен указывать на загруженный перк |
| `SpaceNonPlayerCharacterDef` | `Skills` | `List<SpaceNonPlayerCharacterSkill>` | `Skills` | уровни навыков этого персонажа. Пустой список допустим. В профиль игрока не пишутся |
| `SpaceNonPlayerCharacterDef` | `Relation` | `SpaceRelation` | `Relation` | `Ally`, `Neutral` или `Enemy`. Кнопка и старт Play это поле не проверяют |
| `SpaceNonPlayerCharacterSkill` | `SkillId` | `string` | `SkillId` | id навыка |
| `SpaceNonPlayerCharacterSkill` | `Level` | `int` | `Level` | от 0 до числа ступеней включительно. 0 перков навыка не даёт |
| `SpaceModuleDef` | `Name` | `string` | `Name` | ключ локализации названия. Круг его не читает |
| `SpaceModuleDef` | `Description` | `string` | `Description` | ключ локализации описания. Круг его не читает |
| `SpaceModuleDef` | `IconResourcesPath` | `string` | `IconResourcesPath` | картинка модуля. Путь в `Resources` на спрайт. Круг её не читает |
| `SpaceModuleDef` | `CommandIds` | `List<string>` | `CommandIds` | id `SpaceCommandDef`, которые модуль добавляет кругу, когда стоит в гнезде активного корабля |
| `SpaceModuleDef` | `SlotType` | `SpaceSlotType` | `SlotType` | тип самого модуля, один: `Weapon`, `Engine`, `Shield`, `ShieldExtender`, `Mining`, `Launcher`, `Drone`. В гнездо встаёт, если этот тип есть в `SlotTypes` гнезда. `ShieldExtender` не даёт пул щита: он меняет ёмкость, задержку и скорость перками, пока надет |
| `SpaceModuleDef` | `MaxStack` | `int` | `MaxStack` | сколько копий модуля делят одну ячейку трюма. Меньше 1 читается как 1 |
| `SpaceModuleDef` | `ShieldPoints` | `float` | `ShieldPoints` | очки щита одного модуля. Корабль берёт надетый щит, сумму не делает. Ноль допустим. У другого типа поле не читается |
| `SpaceModuleDef` | `RechargeDelayMs` | `long` | `RechargeDelayMs` | миллисекунды после урона по щиту до начала восстановления. Читает щит. Ноль значит, что паузы нет |
| `SpaceModuleDef` | `RechargePointsPerSecond` | `float` | `RechargePointsPerSecond` | очки щита в секунду после задержки. Читает щит. Ноль значит, что само не восстанавливается |
| `SpaceModuleDef` | `PerkIds` | `List<string>` | `PerkIds` | перки, которые модуль даёт, пока надет. Складываются с перками корпуса и изученных уровней навыков |
| `SpaceModuleDef` | `DamageModifiers` | `List<SpaceDamageModifier>` | `DamageModifiers` | модификаторы входящего урона. У щита пустой список допустим и значит, что все типы нейтральны. `Layer` `None` на щите — это слой щита. На другом модуле `None` слой не называет |
| `SpaceModuleDef` | `AmmoType` | `SpaceAmmoType` | `AmmoType` | какой вид батарейки принимает орудие. Сейчас `Energy`. Читает только `Weapon` |
| `SpaceModuleDef` | `AmmoSize` | `SpaceSizeType` | `AmmoSize` | размер каморы. Совпадает с `SizeType` батарейки, не с размером цели |
| `SpaceModuleDef` | `MagazineCount` | `int` | `MagazineCount` | выстрелов до перезарядки. Читает орудие |
| `SpaceModuleDef` | `ReloadMs` | `long` | `ReloadMs` | длительность перезарядки, миллисекунды. Читает орудие |
| `SpaceModuleDef` | `CritChanceMilli` | `int` | `CritChanceMilli` | шанс критического попадания в тысячных. 1000 — это 100%. Читает орудие. Броска ещё нет |
| `SpaceModuleDef` | `SizeType` | `SpaceSizeType` | `SizeType` | типоразмер самой единицы оборудования |
| `SpaceModuleDef` | `SizeParameters` | `List<SpaceModuleSizeParameters>` | `SizeParameters` | параметры по типоразмерам гнезда. Нет строки типоразмера гнезда — модуль в это гнездо не ставится. Пустой список значит, что допустим только гнездо собственного `SizeType` модуля. Двигатель читает скорость и инерцию строки. Орудие читает дальность, скорострельность и слежение строки этого гнезда. Урона в строке нет |
| `SpaceModuleSizeParameters` | `SizeType` | `SpaceSizeType` | `SizeType` | типоразмер гнезда, к которому относится строка. Берётся строка типоразмера надетого гнезда |
| `SpaceModuleSizeParameters` | `MaxSpeedMetersPerSecond` | `float` | `MaxSpeedMetersPerSecond` | потолок скорости этой строки. Читает двигатель |
| `SpaceModuleSizeParameters` | `InertiaSeconds` | `float` | `InertiaSeconds` | постоянная времени разгона и торможения этой строки, в секундах. Больше — медленнее набор и сброс. Читает двигатель |
| `SpaceModuleSizeParameters` | `RangeMeters` | `float` | `RangeMeters` | дальность этой строки, в метрах. Читает орудие. Ноль допустим |
| `SpaceModuleSizeParameters` | `ShotsPerSecondMilli` | `int` | `ShotsPerSecondMilli` | скорострельность в тысячных выстрела за секунду. 1000 — один выстрел, 5500 — 5.5. Лист делит на 1000 и не округляет до целого. Ноль допустим. Читает орудие |
| `SpaceModuleSizeParameters` | `TrackingDegreesPerSecond` | `float` | `TrackingDegreesPerSecond` | скорость слежения этой строки, градусы в секунду. Читает орудие |
| `SpaceDamageModifier` | `Type` | `SpaceDamageType` | `Type` | вид урона: `Electric`, `Thermal`, `Physical` |
| `SpaceDamageModifier` | `DeltaMilli` | `int` | `DeltaMilli` | тысячные к входящему урону этого вида. 0 — множитель 1. Положительное увеличивает урон, отрицательное уменьшает. −1000 останавливает этот вид на слое |
| `SpaceDamageModifier` | `Layer` | `SpaceDefenseLayer` | `Layer` | `Shield` или `Hull`. На корпусе поле не задаёт слой: список корпуса всегда про корпус |
| `SpaceAmmoDef` | `Name` | `string` | `Name` | ключ локализации названия |
| `SpaceAmmoDef` | `Description` | `string` | `Description` | ключ локализации описания |
| `SpaceAmmoDef` | `AmmoType` | `SpaceAmmoType` | `AmmoType` | вид батарейки. Должен совпасть с `AmmoType` орудия |
| `SpaceAmmoDef` | `SizeType` | `SpaceSizeType` | `SizeType` | размер самой батарейки, не размер цели |
| `SpaceAmmoDef` | `MaxStack` | `int` | `MaxStack` | сколько батареек делят одну ячейку трюма. Меньше 1 читается как 1 |
| `SpaceAmmoDef` | `TargetSizeMilli` | `List<SpaceAmmoTargetSize>` | `TargetSizeMilli` | множитель по типоразмеру цели. 1000 — итог после защит без изменения. Нет строки размера — множитель 0 |
| `SpaceAmmoTargetSize` | `SizeType` | `SpaceSizeType` | `SizeType` | типоразмер цели: корабль, дрон и любой другой корпус |
| `SpaceAmmoTargetSize` | `Milli` | `int` | `Milli` | тысячные множителя. 1000 — это ×1, 500 — половина |
| `SpaceDamageAmount` | `Type` | `SpaceDamageType` | `Type` | вид урона батарейки |
| `SpaceDamageAmount` | `Amount` | `float` | `Amount` | величина этого вида до защит и до множителя размера |
| `SpaceCommandDef` | `Name` | `string` | `Name` | ключ локализации подписи кнопки круга |
| `SpaceCommandDef` | `Description` | `string` | `Description` | ключ локализации описания. Круг его не читает |
| `SpaceCommandDef` | `IconResourcesPath` | `string` | `IconResourcesPath` | картинка кнопки круга. Путь в `Resources` на спрайт |
| `SpaceCommandDef` | `PriorityOrder` | `int` | `PriorityOrder` | порядок на круге. Меньше — раньше. При равенстве порядок по id |
| `SpaceCommandDef` | `CommandType` | `SpaceCommandType` | `CommandType` | что делает нажатие: `None`, `Approach`, `Stop`, `HoldPosition`, `HoldOrbit`, `Reload`, `Attack`, `CancelAttack`, `AttackOrbit`, `CancelAll`. Окно по строке id не ветвится |
| `SpaceCommandDef` | `ObjectTypes` | `List<SpaceObjectType>` | `ObjectTypes` | на метках каких типов кнопка видна. Пустой список — нигде |
| `SpaceCommandDef` | `Relations` | `List<SpaceRelation>` | `Relations` | при каком отношении к игроку кнопка видна. Пустой список — нигде |
| `SpaceCommandDef` | `GapMeters` | `float` | `GapMeters` | зазор орбиты в метрах снаружи обеих сфер. Читает только `HoldOrbit`. Нет поля или число меньше нуля — сферы могут соприкоснуться |
| `SpaceTimedTargetDef` | `Type` | `SpaceQueueType` | `Type` | в какую из пяти очередей цель ставится. Поле уйдёт вместе с этой записью |
| `SpaceTimedTargetDef` | `BaseTimeMs` | `long` | `BaseTimeMs` | базовая длительность в миллисекундах, без модификаторов. Потом это поле будет у дефа самой цели |
| `SpaceCameraSettingsDef` | `MinDistance` | `float` | `MinDistance` | ближайший зум |
| `SpaceCameraSettingsDef` | `MaxDistance` | `float` | `MaxDistance` | дальний зум |
| `SpaceCameraSettingsDef` | `DefaultYaw` | `float` | `DefaultYaw` | стартовый поворот в градусах. Ноль — камера сзади корпуса |
| `SpaceCameraSettingsDef` | `DefaultPitch` | `float` | `DefaultPitch` | стартовый наклон в градусах. Положительный — сверху |
| `SpaceCameraSettingsDef` | `MinPitch` | `float` | `MinPitch` | нижний предел наклона. Отрицательный заглядывает под корпус |
| `SpaceCameraSettingsDef` | `MaxPitch` | `float` | `MaxPitch` | верхний предел наклона |
| `SpaceCameraSettingsDef` | `DegreesPerPixel` | `float` | `DegreesPerPixel` | сколько градусов даёт один пиксель перетаскивания |
| `SpaceCameraSettingsDef` | `ScrollStep` | `float` | `ScrollStep` | шаг дистанции на один щелчок колеса |
| `SpaceCameraSettingsDef` | `DragThresholdPixels` | `float` | `DragThresholdPixels` | сдвиг, после которого касание считается поворотом, а не кликом |
| `SpaceMarkerSettingsDef` | `MenuRadius` | `float` | `MenuRadius` | расстояние кнопок круга от центра метки, в пикселях. Больше нуля |
| `SpaceMarkerSettingsDef` | `Icons` | `List<SpaceMarkerTypeIcon>` | `Icons` | по одной записи на каждый `SpaceObjectType`, кроме `Ship` |
| `SpaceMarkerTypeIcon` | `ObjectType` | `SpaceObjectType` | `ObjectType` | тип тела, которому принадлежит картинка |
| `SpaceLootSettingsDef` | `LootMeters` | `float` | `LootMeters` | зазор между сферами, в метрах. Больше нуля. Дальше этой дистанции `loot` сближает до касания, не дальше — пишет в лог запрос открыть трюм |
| `SpaceMarkerTypeIcon` | `IconResourcesPath` | `string` | `IconResourcesPath` | путь спрайта в `Resources` |

Точка появления — место корпуса в уже загруженной сцене сектора. `X`, `Y`, `Z` задают это место в метрах: вправо, вверх и вперёд. `Yaw` только крутит корпус вокруг вертикали, крен и наклон точки не задают. Ноль градусов смотрит носом по +Z. Код ставит поворот как `Quaternion.Euler(0, Yaw, 0)`. Нуля в коде нет: числа берутся из выбранной точки.

Гнёзда и команды на корпусе — разные списки. Гнездо задаёт `SlotTypes` и `SizeType`. Модуль называет свой один `SlotType` и не хранит id гнезда. Команда — это id `SpaceCommandDef`. Круг берёт команды только активного корабля игрока: с его корпуса и с надетых модулей. Тип метки и отношение к игроку — разные оси. `SpaceObjectType`: `PointOfInterest`, `Station`, `Asteroid`, `Spawn`, `Wreck`, `Container`, `Ship`. `SpaceRelation`: `Player`, `Ally`, `Enemy`, `Neutral`. Свой корпус пишет `Ship` и `Player`. Чужой корпус пишет `Ship` и `Neutral`. Тело сектора пишет свой `ObjectType` и `Neutral`.

`BaseTimeMs` временной цели в деф не запекается с бонусами. Её срок считает `SpaceQueueTime`: база умножается на произведение факторов, результат не короче 1 мс. Процент `−25` даёт множитель `0.75`, явный множитель `2` удваивает срок. Изучение навыка эту формулу не вызывает. Его срок считает `SpaceStudyClock`: база ступени делится на скорость `1000 + сумма процентов`.

## Урон и защита

Выстрел в полёте считается. Лист характеристик величины батарейки не складывает: урон читает полёт с `SpaceAmmoDef`. Поля ниже уже лежат в каталоге.

Три вида урона: `Electric`, `Thermal`, `Physical`. Список можно расширить новым значением `SpaceDamageType`. Чужой вид не гасит свой: термическое сопротивление не трогает электрическую величину.

Урон лежит на батарейке `SpaceAmmoDef`, папка `Definitions/Space/Ammo`. Id — имя файла. Один выстрел тратит одну батарейку. Орудие величину урона не хранит.

| Что | Где | Смысл |
|---|---|---|
| Величина вида | `DamageTypes` батарейки | сырой урон этого вида до защит и до размера цели |
| Множитель размера цели | `TargetSizeMilli` батарейки | после защит. `1000` — ×1, `500` — половина. Размер корабля, дрона и любого корпуса, не гнезда и не модуля |
| Размер самой батарейки | `SizeType` батарейки и `AmmoSize` орудия | камора. Должны совпасть, вместе с `AmmoType` |
| Дальность, скорострельность, слежение | строка `SizeParameters` орудия под размер гнезда | `RangeMeters`, `ShotsPerSecondMilli`, `TrackingDegreesPerSecond` |
| Обойма и перезарядка | поля орудия `MagazineCount`, `ReloadMs` | выстрелов до перезарядки и её длительность в миллисекундах |
| Шанс крита | `CritChanceMilli` орудия | `1000` — 100%. Броска нет |
| Защита щита | `DamageModifiers` модулей типа `Shield` | пока у слоя есть очки |
| Защита корпуса | `DamageModifiers` корпуса | когда удар дошёл до корпуса |

`DeltaMilli` в защите — тысячные к входящему урону одного вида. `0` и отсутствующая запись — множитель 1: ни уязвимости, ни сопротивления. `+250` пропускает 1,25. `−500` пропускает половину. `−1000` останавливает этот вид на слое. На корабле один щит, поэтому в слой щита входят модификаторы этого модуля. Три нуля не создают три копии урона: ноль не добавляет величину, он только говорит, что уже существующий кусок проходит как есть.

`Layer` на модификаторе модуля: `Shield` или `Hull`. У щита пустой список допустим. `Layer` `None` или пропущенное поле на щите означает слой щита. На любом другом модуле `None` слой не называет, и запись в расчёт слоя не входит. У корпуса своего `Layer` нет: весь список — слой корпуса. Пустой список корпуса оставляет все виды нейтральными.

Пока очки щита больше нуля, формула читает только щитовые модификаторы. Когда удар переходит на корпус, та же формула читает список корпуса. Множитель размера применяется к сумме уже прошедших кусков и второй раз к снятому щитом урону не применяется. Удар, снявший очки щита, заново ставит задержку `ShieldRechargeDelay`. Повторный удар по ещё живому щиту ставит её сначала. Пустой щит этот удар не сбрасывает: бьётся корпус. После задержки щит растёт линейно на `ShieldRechargeRate` очков в секунду до ёмкости. Оба числа и ёмкость — итог перков корпуса, навыков и надетых модулей на входе в сектор. `ShieldExtender` входит в эту сумму перков и своего пула не даёт. Пауза сектора останавливает таймер и набор.

Для одного вида на текущем слое:

`прошедший = величина × (1000 + сумма DeltaMilli этого вида на слое) / 1000`

Прошедший кусок ниже нуля не уходит. Затем:

`итог = сумма прошедших × Milli размера цели / 1000`

Нет строки `TargetSizeMilli` под размер цели — множитель 0, итог 0. Процентный перк `WeaponDamage`, когда его подключат к батарейке, один раз умножает величины `DamageTypes` до защит. Сейчас лист по этому перку показывает базу 0.

Пример на тестовых дефах. Батарейка `laser_battery`: термический 8, электрический 4, по цели `S` множитель 1000, по `M` — 500. Щит `shield_s`: термический `+250`, электрический `−500`. Корпус `Fighter`: физический `−250`, электрический `+500`, термического нет.

По `Fighter` размера `S`, пока щит жив. Термический кусок `8 × 1,25 = 10`. Электрический `4 × 0,5 = 2`. Сумма 12, множитель 1000, щит теряет 12. Физического в батарейке нет. Те же защиты, записанные нулями, дали бы 12, не 36.

Та же батарейка по цели `M`: после щита те же 12, множитель 500, снимается 6. По размеру `L` строки нет, снимается 0.

Щит уже кончился, удар в корпус `S`. Термический `8 × 1 = 8`. Электрический `4 × 1,5 = 6`. Сумма 14, множитель 1000, корпус теряет 14.

Орудие `laser_a` само батарейки в трюм не кладёт. Оно объявляет камору `Energy` размера `S`, обойму 12, перезарядку 5000 мс и шанс крита 0. Первая обойма и каждая перезарядка забирают батарейки из трюма активного корабля и записывают `ItemId` и `Count` в гнездо. Пустые значения значат, что внутри орудия ничего нет. Остаток пишется при выходе из сектора. Строка гнезда `S`: дальность 200 м, 2000 тысячных выстрела в секунду, слежение 40 °/с.

```json
{
  "AmmoType": "Energy",
  "AmmoSize": "S",
  "MagazineCount": 12,
  "ReloadMs": 5000,
  "CritChanceMilli": 0,
  "SizeParameters": [
    { "SizeType": "S", "RangeMeters": 200, "ShotsPerSecondMilli": 2000, "TrackingDegreesPerSecond": 40 }
  ]
}
```

```json
{
  "AmmoType": "Energy",
  "SizeType": "S",
  "TargetSizeMilli": [
    { "SizeType": "S", "Milli": 1000 },
    { "SizeType": "M", "Milli": 500 }
  ],
  "DamageTypes": [
    { "Type": "Thermal", "Amount": 8 },
    { "Type": "Electric", "Amount": 4 }
  ]
}
```

Кнопка **Test definitions** батарейки загружает и отдельные поля урона, крита, обоймы, перезарядки, слежения и модификаторов пока не бракует. У орудия она по-прежнему проверяет, что дальность и `ShotsPerSecondMilli` в строке размера не меньше нуля. Старт Play из-за пустого каталога батареек не падает.

## Перки

Перк — особенность корпуса. Запись `SpacePerkDef` лежит в `Definitions/Space/Perks`. Id — имя файла, в JSON его нет. `Name` и `Description` — ключи локализации. Список эффектов — `Effects`. Корпус называет надетые перки в необязательном `PerkIds`. Пустой список и отсутствующее поле значат, что особенностей нет. Каталог перков может быть пустым: старт Play из-за этого не падает.

У эффекта два режима, их различает `IsAbsolute`. Поле выключено или его нет в JSON — число это процентная добавка к 1000. Поле включено — то же число прибавляется к базе как единицы.

| `IsAbsolute` | `DeltaMilli` | Смысл |
|---|---|---|
| выключен | `0` | база без изменения, множитель 1 |
| выключен | `500` | +50% |
| выключен | `-100` | −10% |
| выключен | `1000` | +100%, база удваивается |
| включён | `10` | +10 единиц к базе |
| включён | `-2` | −2 единицы от базы |

Считается так:

1. Собрать одну базу характеристики. Откуда она берётся — в таблице ниже.
2. Сложить `DeltaMilli` всех штучных эффектов этой характеристики (`IsAbsolute` включён) со всех перков корпуса, изученных уровней навыков и надетых модулей. Несколько эффектов одной характеристики внутри одного перка тоже складываются.
3. Прибавить эту сумму к базе.
4. Сложить `DeltaMilli` всех процентных эффектов этой характеристики и прибавить сумму к 1000.
5. Итог = (база + штуки) × (1000 + сумма процентов) / 1000.

Проценты одной характеристики не входят в сумму другой. Штуки не входят в процентную сумму.

Пример. База скорости 100. Один перк даёт `EngineSpeed` `500`, другой `EngineSpeed` `-100` и штучные `10`. Сумма процентов 400. 1000 + 400 = 1400. База со штуками 110. Итог 110 × 1.4 = 154.

Формула живёт в `SpacePerkMath`. `CombineAbsolute` возвращает сумму штук. `CombineMilli` возвращает 1000 плюс сумму процентных добавок. `Apply` считает итог по формуле выше. `Scale` кладёт базу, штуки, милли и итог в `SpaceStatScale`. `CeilCells` считает ту же формулу в целых и поднимает дробь вверх. Целое число ячеек не растёт. Отрицательный итог даёт 0 ячеек. При старте `SpaceStateInitTask` гоняет контрольный пример 500, −100 и штучные 10 и ждёт 154, плюс ячейки: 8 без перка остаются 8, 8 и 10% дают 9, штучные 2 дают 10, штучная 1 и 10% дают 10. Падение останавливает старт с кодом `SpaceInitErrorCodes.PERK_SCALE` (8). Строки очереди, когда у них появится база, тоже нужно будет делать целыми. Скорость, инерция и манёвренность остаются дробными.

Сборку по ангару делает `SpaceFittedStats.Build`. Она читает перки корпуса и базы, в профиль и в мир ничего не пишет. На создании корпуса в сектор копируются скорость и инерция в `SpaceMotion`, манёвренность в `SpaceTurnRate`, а также ёмкость щита, задержка, скорость восстановления и прочность корпуса в `SpaceHullPoints`. Дальность и скорострельность орудия по-прежнему берутся из строки `SizeParameters` гнезда. Величины урона лежат на батарейке и на лист пока не переносятся: там у надетого орудия урон остаётся 0. Секция Profile окна `Tools/Space` показывает базу, штуки, милли и итог. База скорострельности на листе — выстрелы в секунду: 2000 тысячных дают базу 2. Штучный перк `WeaponRate` прибавляет целые выстрелы в секунду, не тысячные.

| `SpacePerkStat` | База, к которой применяется множитель |
|---|---|
| `EngineSpeed` | потолок скорости надетого двигателя, строка `SizeParameters` его гнезда |
| `Maneuverability` | `ManeuverabilityDegreesPerSecond` корпуса |
| `Inertia` | `InertiaSeconds` надетого двигателя. Больше секунд — медленнее набор и сброс, положительная добавка корабль делает тяжелее |
| `WeaponDamage` | величины `DamageTypes` батарейки. Лист эту базу пока не читает и показывает 0 |
| `WeaponRange` | `RangeMeters` строки `SizeParameters` гнезда, куда надето орудие |
| `WeaponRate` | `ShotsPerSecondMilli` той же строки, делённое на 1000 без округления до целого выстрела |
| `Shield` | `ShieldPoints` единственного надетого щита. Своего числа щита на корпусе нет. Нет щита — база 0, перки этой тройки не читаются. Отрицательный итог становится 0 |
| `ShieldRechargeDelay` | `RechargeDelayMs` того же щита, миллисекунды. Нет щита — 0 |
| `ShieldRechargeRate` | `RechargePointsPerSecond` того же щита. Нет щита — 0 |
| `HullStrength` | `HullStrength` корпуса |
| `CargoCells` | `CargoCells` корпуса. Итог трюма — целые ячейки, дробь поднимается вверх. 8 ячеек без перка остаются 8. 8 и 10% дают 9. Штучные 2 дают 10. Штучная 1 и 10% дают 10 из 9.9 |
| `SkillStudySpeed` | не характеристика корабля. Процент скорости изучения. Пустой `Tag` — вся очередь навыков, иначе только навык с этим тегом. `IsAbsolute` на этом стате изучение не читает |

Кнопка **Test definitions** смотрит только `PerkIds` корпуса: строка не пустая и `SpacePerkDef` с этим id загружен. Пустое имя, пустое описание и пустой список эффектов самого перка она пока не бракует. Старт Play из-за битой ссылки не падает.

```json
{
  "Name": "perk.engine_speed.name",
  "Description": "perk.engine_speed.description",
  "Effects": [
    { "Stat": "EngineSpeed", "DeltaMilli": 500 },
    { "Stat": "EngineSpeed", "DeltaMilli": 10, "IsAbsolute": true }
  ]
}
```

На корпусе ссылка пишется так: `"PerkIds": ["engine_speed"]`. Файл при этом называется `engine_speed.json`. Тестовый `Fighter` ссылается на `engine_speed` с `DeltaMilli` `100`, это +10% к скорости. Второй тестовый перк `maneuverability` в каталоге есть и на корпус не надет.

## Навыки

Навык — прогресс пилота, не особенность корпуса. Запись `SpaceSkillDef` лежит в `Definitions/Space/Skills`. Id — имя файла. `Name` и `Description` — ключи локализации. `Tags` — метки скорости изучения. Пустой тег бонуса подходит любому навыку. Непустой берётся, только если эта строка есть в `Tags` навыка. `Levels` — изученные ступени. Уровень 0 в деф не пишется. Уровень 1 — первая запись. Достигнутые уровни складываются: каждый несёт свою прибавку, а не сумму «всего на этом уровне».

`Hidden` выключен — `EnsureSpaceSkillsStateAction` кладёт навык в профиль. `Hidden` включён — строки нет, пока книга (`GrantSpaceSkillStateAction`) не вставит уровень 0 или пока `BonusLevels` в настройках не даст ему уровни. `Disabled` включён — новая строка не создаётся. Уже лежащая строка остаётся в профиле, но окно её не рисует и сборка не берёт её перки. Очередь и книга для такого навыка не проходят.

Уровень хранит `TimeMs`, необязательные `Restrictions` и `PerkIds`. `TimeMs` копируется в строку очереди как `BaseTimeMs` и `WorkLeftMs`. Кнопка Queue в секции Profile ставит следующую ступень в очередь `skill` и время ждёт. `StudySpaceSkillStateAction` по-прежнему поднимает уровень сразу, без очереди; кнопка Profile его больше не вызывает. `SetSpaceSkillLevelStateAction` ставит точный уровень. Строки в профиле может не быть: экшен её создаёт. Проверка одна: навык есть в каталоге, а уровень от 0 до числа ступеней в дефе. Скрытость, `Disabled` и рестрикшены этот экшен не смотрит. Рестрикшен пока один: `SpaceSkillLevel`, id навыка в `StringValues`, нужный уровень в `IntValues`, сравнение в `CompareOptions`. Нет строки в профиле — для сравнения это −1, поэтому уровень 0 значит «навык уже известен». Рестрикшен решает, можно ли учить следующую ступень, и на уже полученную сумму не влияет.

Очередь `skill` держит одну строку: `MaxCount` равен 1, порядок не меняется. Идёт только первая. `EnqueueSpaceSkillStateAction` копирует `TimeMs` в `BaseTimeMs` и `WorkLeftMs` и, если очередь пуста, пишет `LastAdvancedUnixMs`. `AdvanceSpaceQueuesStateAction` списывает промежуток до текущего времени, в том числе после выхода из игры. На нуле работы уровень становится `Level` строки. `RemoveSpaceQueuedSkillStateAction` удаляет строку и не сохраняет уже потраченное время. Постоянная скорость — перк `SkillStudySpeed` с необязательным `Tag`. Временная лежит в `SpaceProfile.Boosts`: `QueueType`, `Tag`, `DeltaMilli`, `ExpiresAtUnixMs`. Чужой тег срок бонуса тратит и скорость этой строки не меняет. Кнопка **Test definitions** поле `Tag` и стат `SkillStudySpeed` не проверяет.

Награда уровня — ссылки `PerkIds`. Сборка `SpaceFittedStats` берёт перки корпуса и перки ступеней 1..текущий уровень. Уровень 0 не добавляет перков. Выше максимальной ступени сборка не читает. Один и тот же id на нескольких ступенях входит по разу за каждую достигнутую ступень, и `DeltaMilli` этих копий складываются. `Disabled` навык пропускается целиком, даже если в профиле у него уровень больше нуля.

`spaceship_command` на каждой ступени ссылается на `skill_engine_speed`, это `+20` к `EngineSpeed`, то есть `+2%`. У `Fighter` сверху остаётся перк корпуса `engine_speed`, `+10%`. База двигателя 40 м/с.

| Уровень `spaceship_command` | Перки навыка в сумме | Добавка навыка | Потолок `Fighter` |
|---|---|---|---|
| 0 | нет | 0 | 44 м/с |
| 1 | ступень 1 | +2% | 44,8 м/с |
| 2 | ступени 1 и 2 | +4% | 45,6 м/с |
| 5 | ступени 1…5 | +10% | 48 м/с |

`SkillsSettings` задаёт стартовый изученный уровень. Обычный навык начинается с `InitialLevel` плюс сумма `BonusLevels` этого id. Добавка пишется один раз, когда строки ещё нет, и повторная загрузка выученный уровень не поднимает. Класс и стиль игры позже дописывают свои `BonusLevels`, отдельной формулы у них нет.

```json
{
  "InitialLevel": 0,
  "BonusLevels": []
}
```

`SpaceQueueType`:

| Значение | Очередь |
|---|---|
| `Skill` | `skill` |
| `BlueprintImprovement` | `blueprint_improvement` |
| `Disassembly` | `disassembly` |
| `BlueprintAttempt` | `blueprint_attempt` |
| `Production` | `production` |

Минимум прототипа для `BlueprintImprovement` и `Production` записан в плане и не начат. Чертёж там конечный стак: обычный и улучшенный не смешиваются, крафт списывает одну единицу. Зарядов и вечного чертежа в этом минимуме нет. Дефа чертежа ещё нет. Поля и проверки **Test definitions** сначала спрашиваем. `Mining` как тип гнезда уже есть. Приказ добычи и появление противников по пути к точке интереса тоже только в плане.

## Текущий контент

| Файл | Id | Поля |
|---|---|---|
| `Sectors/SpaceDebug.json` | `SpaceDebug` | сцена `SpaceDebug`. Расстановка: `player_spawn` в `(0, 0, 0)`, `asteroid_near` в `(120, 0, 70)`, `asteroid_far` в `(−140, 10, 160)` с рысканием `45` |
| `Objects/player_spawn.json` | `player_spawn` | `Spawn`, без префаба, масштаб `1`, радиус `0` |
| `Objects/asteroid_near.json` | `asteroid_near` | `Asteroid`, `Prefabs/Asteroids/AsteroidNear`, масштаб `0.08`, радиус `9.967` |
| `Objects/asteroid_far.json` | `asteroid_far` | `Asteroid`, `Prefabs/Asteroids/AsteroidFar`, масштаб `0.12`, радиус `15.812` |
| `Hulls/Fighter.json` | `Fighter` | первое гнездо `S` принимает только `Weapon`; следующее — только `Engine`; третье — `Weapon` и `ShieldExtender`; четвёртое, добавленное в конец, — только `Shield`. Перк `engine_speed`. Команды `cancel_all` и `loot`. Вид `Prefabs/Spaceships/Fighter`, остов `wreck`, иконка метки `Sprites/Space/Markers/Fighter`, дистанция камеры `32.5`, радиус `8`, манёвренность `90` °/с, прочность `75`, трюм `8` ячеек, типоразмер корпуса `S`. Модификаторы урона: `Physical` `−250`, `Electric` `+500`. Термического нет |
| `NonPlayerCharacters/practice.json` | `practice` | корпус `Fighter`, гнёзда `laser_a`, `engine_default`, пустое, `shield_s`. Дополнительных перков и навыков нет. Отношение `Enemy`. Кнопка «Создать цель» ставит эту запись. Скорость, щит и прочность считает `SpaceFittedStats`, поэтому перк корпуса `engine_speed` входит в скорость. Обойма по-прежнему локальная и трюм не тратит |
| `Objects/wreck.json` | `wreck` | `Wreck`, вид `Prefabs/Spaceships/FighterWreck`, масштаб `1`, радиус `8`. На него ссылается `Fighter`. В расстановку сектора не входит |
| `Perks/engine_speed.json` | `engine_speed` | `EngineSpeed`, `DeltaMilli` `100`: +10% к скорости двигателя. Надет на `Fighter` |
| `Perks/maneuverability.json` | `maneuverability` | `Maneuverability`, `DeltaMilli` `100`: +10% к манёвренности. На корпус не надет |
| `Perks/skill_engine_speed.json` | `skill_engine_speed` | `EngineSpeed` `+20` за уровень `spaceship_command` |
| `Perks/skill_maneuverability.json` | `skill_maneuverability` | `Maneuverability` `+20` за уровень `evasive_maneuvering` |
| `Perks/skill_inertia.json` | `skill_inertia` | `Inertia` `−20` за уровень `acceleration_control` |
| `Perks/skill_covert_speed.json` | `skill_covert_speed` | `EngineSpeed` `+20`. Награда скрытого `covert_calibration` |
| `Perks/skill_disabled_speed.json` | `skill_disabled_speed` | `EngineSpeed` `+1000`. Награда выключенного `legacy_survey`, в расчёт не входит |
| `Skills/spaceship_command.json` | `spaceship_command` | обычный, тег `navigation`, 5 уровней по 60…300 с. Второй уровень требует `evasive_maneuvering` не ниже 1 |
| `Skills/evasive_maneuvering.json` | `evasive_maneuvering` | обычный, тег `navigation`, 5 уровней |
| `Skills/acceleration_control.json` | `acceleration_control` | обычный, тег `navigation`, 5 уровней |
| `Skills/covert_calibration.json` | `covert_calibration` | `Hidden`, один уровень. В новый профиль не попадает, пока не нажата книга |
| `Skills/legacy_survey.json` | `legacy_survey` | `Disabled`. В новый профиль не кладётся |
| `SkillsSettings/SkillsSettings.json` | `SkillsSettings` | `InitialLevel` `0`, список добавок пуст |
| `MarkerSettings/MarkerSettings.json` | `MarkerSettings` | `MenuRadius` `200`. `PointOfInterest` → `Sprites/Space/Markers/Point`, `Station` → `Sprites/Space/Markers/Station`, `Asteroid` → `Sprites/Space/Markers/Asteroid`, `Spawn` → `Sprites/Space/Markers/Spawn`, `Wreck` и `Container` → `Sprites/Space/Markers/Asteroid` |
| `Modules/engine_default.json` | `engine_default` | `Engine`, команды `stop`, `hold_position`, `approach`, `hold_orbit`, `attack_orbit`, типоразмер модуля `S`, стак `1`. Строки гнёзд: `XXS` 70 м/с и 0.6 с, `XS` 55 м/с и 1 с, `S` 40 м/с и 1.5 с, `M` 32 м/с и 2.2 с, `L` 24 м/с и 3.2 с, `XL` 18 м/с и 4.5 с, `XXL` 12 м/с и 6.5 с |
| `Modules/laser_a.json` | `laser_a` | `Weapon`, команды `reload`, `attack`, `cancel_attack`, типоразмер `S`, стак `1`. Принимает батарейку `Energy` размера `S`. Обойма `12`, перезарядка `5000` мс, шанс крита `0`. Строка `S`: дальность `200` м, скорострельность `2000` тысячных (2 выстрела в секунду), слежение `40` °/с. Урона на орудии нет. Стартовый `Fighter` получает его в первое свободное гнездо оружия |
| `Modules/shield_s.json` | `shield_s` | `Shield`, типоразмер `S`, стак `1`, `ShieldPoints` `100`, задержка `4000` мс, восстановление `10` очков в секунду. Модификаторы: `Thermal` `+250`, `Electric` `−500`, слой `Shield`. Картинка пока та же, что у `laser_a`. Пустое гнездо щита при сборке профиля получает `shield_s`, как пустое оружейное получает `laser_a`. Списка `SizeParameters` нет, кнопка Test definitions это покажет |
| `Modules/shield_extender_s.json` | `shield_extender_s` | `ShieldExtender`, типоразмер `S`, стак `1`. Перк `shield_capacity`: `Shield` `+100`, это +10% к ёмкости надетого щита. Своего пула нет. Строка `SizeParameters` только `S`, чтобы список не был пустым. Встаёт в третье гнездо `Fighter`, если оно свободно. На стартовый корабль сам не надевается |
| `Perks/shield_capacity.json` | `shield_capacity` | `Shield`, `DeltaMilli` `100`: +10% к ёмкости щита. Лежит на `shield_extender_s` |
| `Ammo/laser_battery.json` | `laser_battery` | Лазерная батарейка. Ключи `ammo.laser_battery.name` и `ammo.laser_battery.description`. `Energy`, размер `S`, стак `9999`. По цели `S` множитель `1000`, по цели `M` множитель `500`. Урон: `Thermal` `8`, `Electric` `4`. Один выстрел тратит одну батарейку. Обойма `laser_a` держит 12. В обойму попадает только из трюма |
| `Commands/approach.json` | `approach` | `CommandType` `Approach`. Типы `Ship`, `Asteroid`, `Station`, `PointOfInterest`; отношения `Ally`, `Enemy`, `Neutral`. На своём корабле нет. Порядок `10` |
| `Commands/hold_orbit.json` | `hold_orbit` | `CommandType` `HoldOrbit`. Типы `Ship`, `Asteroid`, `PointOfInterest`; отношения `Ally`, `Enemy`, `Neutral`. Свой корабль не кружит. Порядок `15`. `GapMeters` `100`: зазор между сферами. Если круг не повернуть на потолке двигателя, берётся ближайший более широкий |
| `Commands/hold_position.json` | `hold_position` | `CommandType` `HoldPosition`. Типы `Ship`, `Asteroid`, `PointOfInterest`; отношения `Player`, `Ally`, `Enemy`, `Neutral`. Порядок `5`. Снимает маршрут и не ведёт в точку |
| `Commands/stop.json` | `stop` | `CommandType` `Stop`. Тип `Ship`, отношение `Player`. Только свой корабль. Порядок `0` |
| `Commands/reload.json` | `reload` | `CommandType` `Reload`. Тип `Ship`, отношение `Player`. Только свой корабль. Порядок `1`. У каждого орудия своя кнопка, нажатие перезаряжает только его. Орудие берёт из трюма подходящую батарейку: чужой стак, если его строго больше текущего; иначе добор текущей. Пустое орудие берёт самый большой стак. Обойма, уже полная выбранным типом, не трогается. Смена типа в конце таймера возвращает остаток в трюм целиком. Длительность — `ReloadMs` орудия |
| `Commands/attack.json` | `attack` | `CommandType` `Attack`. Тип `Ship`, отношения `Ally`, `Enemy`, `Neutral`. Назначает эту метку целью только того орудия, чья кнопка нажата. У каждого гнезда своя кнопка. На метке, которую это орудие уже атакует, кнопка скрыта. На других кораблях она есть, чтобы сменить цель. Корабль при этом может лететь или кружить вокруг другой цели. Свой корабль кнопку не показывает |
| `Commands/attack_orbit.json` | `attack_orbit` | `CommandType` `AttackOrbit`. Тип `Ship`, отношения `Ally`, `Enemy`, `Neutral`: те же метки, что у `attack`. Зазор — минимальная `RangeMeters` орудий, надетых на свой корабль. Дальность `0` тоже считается. Если орудия нет, кнопка скрыта. Цель стрельбы не назначает. Если круг не повернуть, радиус расширяется как у `hold_orbit` |
| `Commands/cancel_attack.json` | `cancel_attack` | `CommandType` `CancelAttack`. Тип `Ship`, отношения `Ally`, `Enemy`, `Neutral`. Снимает цель только у того орудия, чья кнопка нажата. Кнопка этого гнезда создаётся только на той метке, которую это орудие сейчас атакует. Ствол возвращается к носу сам. Перезарядку этого орудия не останавливает. У каждого гнезда своя кнопка. Порядок `18` |
| `Commands/cancel_all.json` | `cancel_all` | `CommandType` `CancelAll`. Тип `Ship`, отношение `Player`. Только свой корабль, с корпуса `Fighter`. Порядок `2`. Останавливает корабль по инерции, снимает маршрут, орбиту и удержание позиции, снимает цель со всех орудий и обрывает их перезарядку. Уже заряженные батарейки остаются в модуле. Стволы возвращаются к носу |
| `Commands/loot.json` | `loot` | `CommandType` `Loot`. Типы `Wreck` и `Container`, отношение `Neutral`. Порядок `12`. Иконка та же, что у `approach`. На корпусе `Fighter`. Дальше `LootMeters` вызывает сближение до касания и трюм сам не открывает. Не дальше этой дистанции пишет в лог число стаков. Окна инвентаря нет. `SpaceLootGenerator` один на заход в сектор. Узел неигрового персонажа читает запись и профиль, узел игрока — активный корабль, общий узел — объект без этих двоих. Все три возвращают пустой список. Правила добычи и шаттл игрока в минимальный прототип не входят |
| `LootSettings/LootSettings.json` | `LootSettings` | `LootMeters` `40` |
| `CameraSettings/CameraSettings.json` | `CameraSettings` | дистанция 4..160, поворот 141.474, наклон 28.779 (−75..75), 0.2°/пиксель, шаг зума 2, порог 6 |
| `TimedTargets/skill_survey.json` | `skill_survey` | `Skill`, 45000 мс |
| `TimedTargets/skill_mining.json` | `skill_mining` | `Skill`, 90000 мс |
| `TimedTargets/skill_repair.json` | `skill_repair` | `Skill`, 180000 мс |
| `TimedTargets/improve_laser.json` | `improve_laser` | `BlueprintImprovement`, 600000 мс |
| `TimedTargets/disassemble_salvage.json` | `disassemble_salvage` | `Disassembly`, 120000 мс |
| `TimedTargets/attempt_laser_blueprint.json` | `attempt_laser_blueprint` | `BlueprintAttempt`, 300000 мс |
| `TimedTargets/craft_laser.json` | `craft_laser` | `Production`, 240000 мс |

## Чего в каталоге ещё нет

Отдельных дефов чертежа, разбора, склада и сертификата корпуса нет. Батарейка `SpaceAmmoDef` уже есть: тестовая `laser_battery`. Выстрел считается в полёте. Броска крита нет: `CritChanceMilli` копируется на орудие и пока не читается. Обойма заряжается из трюма активного корабля. Контакт сектора — это `SpaceObjectDef`, не отдельный класс. Очередь навыков поднимает уровень, когда `WorkLeftMs` строки доходит до нуля. `StudySpaceSkillStateAction` по-прежнему поднимает уровень сразу, без ожидания.

`SpaceTimedTargetDef` и папка `TimedTargets` — временная заглушка. Запись будет удалена. Строка очереди станет хранить id настоящего дефа цели: навыка, чертежа и остальных работ. Длительность в миллисекундах будет полем этого дефа, а не отдельной общей записи. `Type` на заглушке нужен только пока один каталог обслуживает все пять очередей.
