# Модуль Localization

**Последнее обновление:** 2026-12-30

## Назначение

`Localization` предоставляет рабочую реализацию локализации:
- базовый абстрактный менеджер языков;
- DTO данных локализации;
- конкретный `LocalizationManager` с загрузкой из `Resources`;
- базовый и готовый UI-прокси для `TextMeshProUGUI`.

## Текущее состояние реализации

### Что реализовано

- `LocalizationManagerBase`:
  - хранит текущий `SystemLanguage` (`Language`);
  - хранит загруженные данные (`LocalizationData`);
  - публикует событие `OnChangeLanguage`;
  - умеет `Init()` / `Init(SystemLanguage)`, вызывая `TrySetLanguage(...)`;
  - умеет вернуть строку по ключу через `GetString(...)`.

- `LocalizationTextProxy`:
  - требует `TextMeshProUGUI` через `[RequireComponent]`;
  - хранит ключ и аргументы форматирования (`SetText(key, args...)`);
  - при смене языка повторно применяет текст;
  - при ошибке форматирования пишет warning и использует неформатированную строку.

- `LocalizationText`:
  - конкретный компонент поверх `LocalizationTextProxy`;
  - получает `LocalizationManager` через DI и сразу готов к использованию в UI.

- `LocalizationManager`:
  - получает single-def `LocalizationSettingsDef` из `DefinitionsManager` Приключений; проект без него передаёт настройки через `SetSettings(...)` до выбора языка (так делает Roguelike);
  - `ResolveSystemLanguageOrDefault()` даёт системный язык, а если он не поддержан — язык по умолчанию из настроек. Язык из state и запасной язык выбирает вызывающий код;
  - загружает язык из `Resources/Langs/<folder>/Localization`;
  - файл, который не читается или не содержит `Locals`, считает незагруженным: пишет warning и возвращает `null`.

- `LocalizationData`:
  - содержит `Version`, `Description`, `Dictionary<string, string> Locals`.

### Где лежат данные

- `Assets/Modules/Definitions/Resources/Definitions/LocalizationSettings/LocalizationSettings.json`
- `Assets/Modules/Definitions/Resources/Definitions/_ADVENTURES_/LocalizationSettings/LocalizationSettings.json`

Формат:
  - `DefaultLanguage`;
  - `LanguageFolders` (`SystemLanguage -> folder`), например `English -> eng`, `Russian -> rus`.

- `Assets/Modules/Localization/Resources/Langs/eng/Localization.json`
- `Assets/Modules/Localization/Resources/Langs/rus/Localization.json`

Формат файла языка:
- `Version` (int),
- `Description` (string),
- `Locals` (`Dictionary<string, string>`).

## Фактическая логика работы базовых классов

1. `LocalizationInitTask` берет язык из `Adventure State` (`LocalizationStateData.Language`).
2. Если в state `SystemLanguage.Unknown`:
   - берется `Application.systemLanguage`;
   - если язык не поддержан/невалиден, берется `DefaultLanguage` из `LocalizationSettings`.
3. `TrySetLanguage(...)`:
   - валидирует язык через `CheckAvailableLanguage(...)`;
   - загружает `LocalizationData` через `LoadLanguage(...)`;
   - если язык не поддержан или не загрузился, возвращает `false`: прежний язык и тексты остаются, событие не вызывается;
   - меняет язык и вызывает `OnChangeLanguage`.
4. После успешного применения языка task сохраняет его в state через `SetLocalizationLanguageStateAction`. Если язык не применился, task включает `DefaultLanguage`, но в state его не пишет: выбор игрока вернётся, когда таблицу починят.
5. `GetString(key)`:
   - возвращает строку из `_data.Locals`;
   - без загруженных данных пишет warning и возвращает `string.Empty`;
   - без ключа в таблице пишет warning и возвращает сам ключ.
6. `LocalizationTextProxy` подписан на `OnChangeLanguage`, только пока включён: подписка в `OnEnable`, отписка в `OnDisable`. Наследник в `Init` не подписывается. При каждом включении текст применяется заново, потому что язык мог смениться, пока надпись была скрыта.
7. `LocalizationTextProxy` применяет строку к `TextMeshProUGUI`:
   - без аргументов — напрямую;
   - с аргументами — через `string.Format(...)`;
   - при `FormatException` — warning + fallback на исходную локализованную строку.

## Интеграция со State

В `Modules.State.Scripts.Implementation.Adventure` добавлены:
- `StateDatas/LocalizationStateData` (`SystemLanguage Language`, default `Unknown`);
- `Interfaces/ILocalizationStateDataOwner`;
- поле `Localization` в `StateData`;
- `Actions/SetLocalizationLanguageStateAction`.

`AdventureStateDataFactory` теперь создает `LocalizationStateData` по умолчанию.

Поле `LocalizationStateData.Language` сериализуется в save как строковое имя enum (`"Russian"`, `"English"`), а не числовой код.

## Интеграция с Cheats

Добавлена секция `Localization` в окне `Tools/Cheats`:
- путь: `Modules.Cheats.Scripts.Editor.Implementation.Localization.LocalizationCheatSection`;
- секция всегда видна (если проходит фильтр);
- при отсутствии runtime-менеджера показывает `HelpBox`;
- при наличии `LocalizationManager` и `LocalizationSettingsDef` отображает:
  - текущий язык;
  - кнопки переключения языка (генерируются из `LocalizationSettingsDef.LanguageFolders`, по одной в строке);
  - применение языка через `TrySetLanguage(...)`;
  - сохранение выбранного языка в state через `SetLocalizationLanguageStateAction`.

## DI и инициализация

- `LocalizationManager` зарегистрирован в DI в обоих `ProjectInstaller`.
- Также зарегистрирована привязка `LocalizationManagerBase -> LocalizationManager`.
- `LocalizationInitTask` выполняет фактическую инициализацию локализации на старте.

Важно: без вызова `SetSettings(...)` `LocalizationManager` берёт `LocalizationSettingsDef` из `Modules.Definitions.Scripts.Implementation.Adventures.DefinitionsManager`.

Roguelike регистрирует `LocalizationManager` в своём `ProjectInstaller`, язык хранит в своём профиле, таблицы — в своём модуле: [Roguelike.md](Roguelike.md), раздел «Локализация».

