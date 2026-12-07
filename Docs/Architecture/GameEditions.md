# Редакции игры (Demo / Full)

Один Unity-проект и один репозиторий собирают две редакции: **Demo** и **Full**. DLC — это дополнительный контент *поверх Full*, а не третья редакция (см. раздел «DLC» в `ContentArchitecture.md`).

## Как выбирается редакция

* Единственное место условной компиляции — `GameEditionResolver` (`Runtime/Application/Editions/`). Символ `TLN_EDITION_DEMO` добавляет только сборочный конвейер при сборке Demo (`BuildPlayerOptions.extraScriptingDefines`). В Player Settings этот символ вручную прописывать не нужно.
* Всё остальное читает редакцию через `IGameEditionService` и обычные данные. Механики (инвентарь, погода, температура, крафт) редакцию не проверяют.
* В Editor по умолчанию работает **Full**. Чтобы поиграть Demo без пересборки: `TLN > Edition > Play Editor as Demo`; вернуть: `TLN > Edition > Play Editor as Full (default)`. Переопределение хранится в `EditorPrefs` (`TLN.Edition.EditorOverride`) и действует только в Play-режиме, билды его игнорируют.

## Конфигурация

Все параметры — ScriptableObject-ассеты в `Assets/_Project/Config/Editions/`:

| Ассет | Назначение |
|---|---|
| `Edition_Demo.asset`, `Edition_Full.asset` (`GameEditionConfig`) | регионы, сценарии, режимы игры, поддержка DLC, Steam App ID, папка сохранений, импорт Demo-сохранений, флаги UI и читов |
| `GameContentCatalog.asset` | список редакций, регионов и паков контента, регион по умолчанию |
| `Config/Regions/Region_World.asset` (`RegionDefinition`) | регион `base.world` |

Каталог подключён к корневому скоупу: поле `_contentCatalog` в `Assets/Plugins/VContainer/ProjectLifetimeScope.prefab`. Если каталог или конфиг редакции отсутствуют, `ProjectLifetimeScope` выбрасывает `InvalidOperationException` при старте — игра не запускается «наполовину».

Поля `GameEditionConfig`:

* `Edition` — `Full` или `Demo`.
* `RegionIds`, `ScenarioIds`, `GameModeIds` — что входит в редакцию (только идентификаторы).
* `SupportsDlc` — у Demo выключено; валидатор проверяет это.
* `DevelopmentOwnedPackIds` — паки, которые считаются купленными *только* в Editor и Development-сборке (для проверки DLC без Steam).
* `SteamAppId`, `SteamWindowsDepotId`, `FullGameSteamAppId` — см. `Builds/SteamIntegration.md`. Сейчас `0` (не настроены).
* `SaveFolderName` — подпапка в `persistentDataPath`: `Saves` для Full, `Saves_Demo` для Demo. Демо **не может** перезаписать сохранения Full.
* `CanImportDemoSaves`, `ImportableDemoSaveFolderName` — Full может скопировать Demo-сохранение в свободный слот (см. `SaveCompatibility.md`).
* `ShowDemoUi` — точка интеграции для будущих элементов Demo-интерфейса (магазинная ссылка и т. п.). Новый UI не добавлялся, ограничения времени у Demo нет, сохранения в Demo включены.
* `AllowCheatsInReleaseBuilds` — по умолчанию выключено (см. ниже).

## Сервисы (регистрация в `ProjectLifetimeScope.RegisterEdition`)

* `IGameEditionService` — текущая редакция и её конфиг.
* `IContentEntitlementService` (`LocalContentEntitlementService`) — владение и установленность паков без Steam.
* `IContentAccessService` (`ContentAccessService`) — единый ответ «доступен ли контент в этой сборке для этого игрока» (`ContentAvailability`: `Available`, `Unknown`, `NotInEdition`, `NotOwned`, `NotInstalled`, `Incompatible`).
* `IStoreLinkService` (`StoreLinkService`) — открывает страницу полной игры в Steam из Demo.
* `DemoSaveImportService` — импорт Demo-сохранений в Full.

## Читы в релизных билдах

`Resources/Cheats/CheatSettings.asset` разрешает читы в player-билдах (`_allowInPlayerBuilds: 1`). `RuntimeCheatOverlayController` теперь не запускается в обычном Release-билде, если не включён `AllowCheatsInReleaseBuilds` у редакции. В Editor и Development-сборке читы работают как раньше.

## Что сознательно не сделано

* Отдельного Demo-контента нет: Demo и Full сейчас содержат один и тот же регион `base.world`. Что именно вырезать из Demo — игровое решение; техническая часть готова (см. `ContentArchitecture.md`).
* Никаких визуальных изменений главного меню и новых экранов.
