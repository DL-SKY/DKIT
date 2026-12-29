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

## Профиль

`RoguelikeStateManager` наследует общий `StateManager<RoguelikeProfile>`. Файл: `persistentDataPath/Roguelike/profile.json`. В профиле одно поле, `PlayerId`.

`PlayerId` выдаёт `EnsureRoguelikePlayerIdStateAction`, а не `CreateNewState`: базовая загрузка создаёт новый стейт дважды, и случайный id в памяти разошёлся бы с записанным. Прогресс игрока меняют только стейт-экшены. Файл пишется после каждых 10 успешных экшенов и при выходе, экшен может потребовать запись сразу.

## Окно читов

`Tools/Roguelike`, код в `Assets/Modules/Roguelike/Scripts/Editor/Cheats`. Устроено как `Tools/Space`: фильтр, `Reload`, секции-foldout.

- `Profile` — путь к файлу, кнопка папки, `PlayerId`. В Play читает `RoguelikeStateManager`, вне Play — файл.
- `Definitions` — кнопка **Test definitions** (работает без Play) и, в Play, загруженные дефы.

Новая секция: наследник `CheatSectionBase` плюс строка в `RoguelikeCheatSectionsProvider`. Проверки дефов лежат в `RoguelikeDefinitionsValidation`. Это отчёт, запуск он не блокирует.

## Чего пока нет

Локализации, хинтов, ввода и мира ECS.
