# TEA (Tool Edit Adventures)

**TEA** — краткое имя для Unity Editor-инструмента редактирования JSON-приключений и всех связанных с ним окон/сервисов.

Когда пользователь пишет «TEA», «в TEA», «редактор приключений» или «Adventure Editor» — имеется в виду этот инструмент, а не runtime-слой (`AdventuresManager`, UI adventure-окон и т.п.).

## Точка входа

- Меню: `Tools/Definitions/Adventures/Adventure Editor`
- Главное окно: `AdventureEditorWindow.cs`

## Код и данные

- Код: `Assets/Modules/Definitions/Scripts/Editor/Adventures/`
- Namespace: `Modules.Definitions.Scripts.Editor.Adventures`
- JSON-данные: `Assets/Modules/Definitions/Resources/Definitions/_ADVENTURES_/Adventures`

## Состав TEA

| Компонент | Файл | Назначение |
|---|---|---|
| Главное окно | `AdventureEditorWindow.cs` | CRUD приключений, сцен, контента, выборов, actions; для choice — блок `VisualOptions` (`MainIcon`, `DescriptionIcon`, `ParameterOverrideDescription` — id параметра для override через `VisualSettingsDef`); для `ChoiceType.DiceCheck` — редактор `DiceCheck` (`DifficultyClass`, `DiceType`, `DiceOptions`, `DiceCheckParam`) и outcome action-списков |
| Граф сцен | `AdventureGraphPreviewWindow.cs` | Визуальный canvas-граф переходов |
| Валидация | `AdventureValidationWindow.cs` | Окно проверки консистентности |
| Локализация | `AdventureLocalizationExportWindow.cs` | Генерация ключей и экспорт `.txt` для Google Sheets |
| Ввод id | `IdentifierPromptWindow.cs` | Create/rename приключений и сцен |
| Выбор шаблона | `CreateOptionPickerWindow.cs` | Пикер create-option при нескольких шаблонах |
| Файловый слой | `AdventureEditorFileRepository.cs` | Чтение/запись JSON |
| Сервисы | `AdventureEditorServices.cs` | Граф, валидация, `AdventureLocalizationGenerationService` |
| Create-options | `CreateOptions/AdventureCreateOptions.cs`, `CreateOptionDescriptor.cs` | Реестры кнопок-шаблонов CRUD |
| Pregen Editor | `PregeneratedCharacterDefEditorWindow.cs` | CRUD `PregeneratedCharacterDef`; default Parameters — Level/Experience/BoostPoints/abilities |
| Creature Editor | `CreatureDefEditorWindow.cs` | CRUD `CreatureDef`; default Parameters — Level/abilities/Perception/saves (без skills) |
| Shared def GUI | `AdventureDefEditorGui.cs` | Общие helpers + наборы `EnsureDefaultPregeneratedCharacterParameters` / `EnsureDefaultCreatureParameters` |

## Документация

Подробное описание: `Assets/Modules/Definitions/Scripts/Editor/Adventures/README.md`

## Примеры запросов

- «Добавь в TEA кнопку создания сцены» → `SceneCreateOptionsRegistry` в `AdventureCreateOptions.cs`
- «Добавь кнопку Chapter / Adventure / Location» → `AdventureCreateOptionsRegistry` в `AdventureCreateOptions.cs`
- «Добавь DiceCheck choice» → `ChoiceCreateOptionsRegistry` (`choice.dice_check`, иконка `dice-twenty-faces-twenty`) + блок `ChoiceData.DiceCheck` в `ChoiceData.cs`
- «Валидация DiceCheck / Default choice» → `AdventureValidationService` в `AdventureEditorServices.cs` (`DiceCheck` null для `Default`; пустой `Actions` для `DiceCheck`)
- «Добавь GoToAdventure action» → `ChoiceActionCreateOptionsRegistry` (`action.goto_adventure`) + `ChoiceActionType.GoToAdventure`
- «Добавь GoToRandomAdventure action» → `ChoiceActionCreateOptionsRegistry` (`action.goto_random_adventure`) + `ChoiceActionType.GoToRandomAdventure`
- «Добавь GoToRandomScene action» → `ChoiceActionCreateOptionsRegistry` (`action.goto_random_scene`) + `ChoiceActionType.GoToRandomScene` (`Params.Strings[SceneId]` через `;`)
- «Добавь OpenWindow action» → `ChoiceActionCreateOptionsRegistry` (`action.open_window`) + `Glossary.Windows.*`
- «Валидация ActivePartyCount» → `RestrictionType.ActivePartyCount` + профиль в `RestrictionEditorFieldProfilesRegistry`
- «Поправь граф в TEA» → `AdventureGraphPreviewWindow.cs`
- «Валидация в редакторе приключений» → `AdventureValidationService` / `AdventureValidationWindow.cs`
- «Локализация в TEA» / «сгенерируй ключи» → `AdventureLocalizationExportWindow` / `AdventureLocalizationGenerationService`
- «Дефолтные Parameters для pregen/creature» → `AdventureDefEditorGui` (`CreateDefaultPregeneratedCharacterParameters` / `CreateDefaultCreatureParameters`)
- «Формулы Fortitude/Reflex/Will» → `GeneralRule.json` `ParameterFormulas` + bake в `CreatureCombatantFactory`
