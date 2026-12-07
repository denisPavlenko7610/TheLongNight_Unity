# Сборка Windows: Demo, Full, Development

Код: `Assets/_Project/Editor/Release/` (сборка `TLN.Editor`, пространство имён `TLN.Editor.Release`).

## Как собрать

Из меню Editor (Play-режим должен быть выключен):

* `TLN > Build > Windows Demo`
* `TLN > Build > Windows Full`
* `TLN > Build > Windows Development`
* `TLN > Build > Validate Demo` / `Validate Full` — только проверка, без сборки.

Из командной строки (Editor с этим проектом должен быть закрыт):

```
Unity.exe -batchmode -quit -projectPath <путь к проекту> -logFile Builds/Reports/unity-demo.log ^
  -executeMethod TLN.Editor.Release.ReleaseBuildPipeline.BuildWindowsDemo
```

Методы: `BuildWindowsDemo`, `BuildWindowsFull`, `BuildWindowsDevelopment`. Код возврата `0` — успех, `1` — ошибка валидации, сборки или нарушение состава. Ключ `-tlnSteamRelease` делает незаданные Steam App ID ошибкой (для релизной сборки под Steam).

## Куда собирается

| Тип | Папка | Исполняемый файл | Особенности |
|---|---|---|---|
| Demo | `Builds/Windows/Demo/` | `TheLongNight_Demo.exe` | define `TLN_EDITION_DEMO`, скриптовый бэкенд из Player Settings (сейчас CoreCLR) |
| Full | `Builds/Windows/Full/` | `TheLongNight.exe` | редакция Full |
| Development | `Builds/Windows/Development/` | `TheLongNight_Dev.exe` | `Development` + `AllowDebugging`, конвейер просит бэкенд Mono на время сборки и затем возвращает настройку; в Unity 7000.0.0a23 готовая сборка всё равно содержит рантайм CoreCLR (папка `CoreCLR`) |

Папки разные, поэтому сборки друг друга не перезаписывают. `/Builds/` добавлена в `.gitignore`. Отчёты лежат в `Builds/Reports/`:

* `validation-<Demo|Full|Development>.txt` — результат валидации;
* `<Demo|Full|Development>-latest.json` — результат сборки: версия Unity, версия игры, Steam App ID и depot ID редакции (0 для Development), бэкенд, define-символы, список сцен, исключённые сцены, размер папки, длительность, нарушения разделения;
* `tests-EditMode-latest.txt` — результат EditMode-тестов (меню `TLN > Tests > Run EditMode Tests`);
* `boot-smoke-latest.txt` — результат проверки загрузки игры в Play-режиме (меню `TLN > Tests > Run Boot Smoke Check`).

## Что делает конвейер

1. **Валидация** (`ReleaseValidator`). Любая ошибка отменяет сборку; сообщения называют файл или ассет (клик по записи в консоли подсвечивает его):
   * в каталоге ровно одна конфигурация Demo и одна Full, Demo без DLC;
   * папки сохранений Demo и Full различаются, импорт ссылается на папку Demo;
   * Steam App ID: `480` запрещён; нули — предупреждение (ошибка с `-tlnSteamRelease`); Demo и Full не делят один ID; `FullGameSteamAppId` Demo совпадает с ID Full;
   * Steam depot ID: нуль — предупреждение (ошибка с `-tlnSteamRelease`); не равен App ID; у Demo и Full разные;
   * Player Settings: `Company Name` = `DefaultCompany` — предупреждение (ошибка с `-tlnSteamRelease`): имя входит в путь сохранений;
   * регионы: уникальные непустые id, сцены найдены, DLC-регион не перечислен в редакции, пак есть в каталоге, регион по умолчанию существует и доступен в обеих редакциях;
   * `ProjectLifetimeScope` ссылается на каталог;
   * предметы и префабы мира: пустые и повторяющиеся id;
   * файлы включаемых сцен: повторяющиеся `PersistentWorldEntity._id`, компоненты с потерянным скриптом;
   * достижимость: `AssetDatabase.GetDependencies` (прямые и косвенные) от сцен билда, всех ассетов `Resources`, корневого скоупа и записей Addressables — ни одна запрещённая сцена или DLC-путь не должны быть достижимы;
   * Player Settings: версия и название не пусты; предупреждение, если включено Editor-переопределение редакции.
2. **Список сцен** строится из каталога: `Boot`, `MainMenu` и сцены базовых регионов редакции. Список из `Build Profiles` не используется — он нужен только для Play-режима в Editor.
3. **Addressables**: `AddressableAssetSettings.BuildPlayerContent` вызывается явно.
4. **BuildPlayer** с `extraScriptingDefines` и отдельной папкой вывода.
5. **Проверка состава по BuildReport**: пути всех ассетов из `BuildReport` и список сцен сверяются с запрещённым набором (исключённые из редакции сцены, `Assets/_Project/Content/DLC/`, `Assets/_Project/Scenes/DLC/`). Нарушение даёт ошибку и код возврата `1`.

## Ограничения проверки (честно)

* Проверка `BuildReport` покрывает содержимое самого плеера (сцены, ресурсы, шейдеры, `Resources`). Содержимое бандлов Addressables в нём не перечислено; их проверяет только предбилдовое сканирование записей групп. Пока платного контента в Addressables нет, нарушить разделение через них нельзя, но при появлении такого контента нужны отдельные группы и отдельная проверка.
* Сейчас Demo и Full содержат один и тот же регион, поэтому проверки «в Demo нет платного контента» тривиально истинны; фактическую проверку на реальных данных можно сделать только после появления Full-only региона или DLC. Покрытие логики проверки тестами: `ReleaseBuildVerificationTests`.

## Какие тесты запускать перед релизом

1. `TLN > Tests > Run EditMode Tests (write report)` — все тесты должны пройти.
2. `TLN > Tests > Run Boot Smoke Check (Play mode, write report)` — игра запускается как у игрока (Boot → главное меню), проверяется редакция, отказ для неизвестного региона и загрузка `base.world`; после проверки Editor сам выходит из Play-режима.

   Это не тест Test Runner: корневой скоуп загружает главное меню в любой стартовой сцене и вытесняет сцену Test Runner, поэтому PlayMode-тесты в этом проекте зависают. Сборка `PlayModeTests` помечена «только Editor», её тесты идут как EditMode.
3. `TLN > Build > Validate Demo` и `Validate Full` — без ошибок.
4. Собрать Demo и Full; запустить каждый `.exe`: главное меню → новая игра → сохранить → выйти → загрузить. Сохранения Demo должны появиться в `%USERPROFILE%\AppData\LocalLow\<компания>\<продукт>\Saves_Demo`, Full — в `...\Saves`.
