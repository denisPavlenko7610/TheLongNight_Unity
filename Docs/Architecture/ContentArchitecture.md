# Архитектура контента и регионов

## Что считается регионом

До появления региональной системы в игре существовала одна сцена `World` и три сцены, подгружаемые по расстоянию (`World_FrozenLake`, `World_RangerCabin`, `World_RailDepot`, см. `WorldStreamingController`). Эта связка стала регионом `base.world` (`Region_World.asset`):

* `RegionId` — стабильный строковый идентификатор. Он пишется в сохранения; **менять его нельзя**.
* `PackId` — к какому паку относится регион (`base` — базовая игра, любой другой id — DLC).
* `SceneName` — главная сцена региона; `AdditiveSceneNames` — сцены, которые стримятся внутри региона. Сцены указываются *по имени*, а не по ссылке на ассет: так регион в билде, где его сцены нет, не тянет их за собой в зависимости.
* `DisplayName` — локализованное имя (`LocalizedString`) с запасным текстом `FallbackDisplayName`. Записи в таблицы локализации для `base.world` пока не добавлены, используется запасной текст.

Точки спавна и переходы между регионами не вводились: в игре один регион, переходов нет. `PlayerSpawnPoint` остался как был.

## Загрузка региона и безопасный отказ

`ISceneLoader.LoadRegion(regionId)` никогда не бросает исключение для недоступного региона, а возвращает `RegionLoadResult`:

| Статус | Когда |
|---|---|
| `Loaded` | регион доступен, сцена есть в билде |
| `UnknownRegion` | идентификатора нет в каталоге |
| `Denied` | регион не входит в редакцию, не куплен, не установлен или несовместим (`Availability` говорит, что именно) |
| `SceneMissing` | регион разрешён, но сцены нет в билде (`Application.CanStreamedLevelBeLoaded`) |
| `Busy` | уже идёт другая загрузка |
| `Failed` | ошибка `SceneManager.LoadSceneAsync`; игра возвращается в прежнее состояние, а не «зависает» в `Loading` |
| `SaveNotLoadable` | запрошенное сохранение этой сборкой открывать нельзя (сохранение Full в Demo, сохранение от более новой версии игры) |

`LoadWorld()` берёт регион из запрошенного сохранения (`SaveCompatibility`), при отказе запрос загрузки снимается, текущая сцена и файл сохранения не меняются. Результат последней попытки — `ISceneLoader.LastRegionLoadResult`; UI может показать сообщение, но сам по себе новый UI не добавлялся.

Покрытие: `ContentAccessServiceTests` разбирает случаи «регион в Demo», «только Full», «DLC не куплен», «куплен, но не установлен», «несовместим», «неизвестный регион», «пак отсутствует в каталоге».

## Логическое разделение контента

Физически ассеты не переносились (GUID и `.meta` сохранены). Разделение задано данными и проверяется валидатором:

* **Shared / Base** — всё, что лежит в проекте сейчас, и все регионы с `PackId = base`.
* **Demo** — подмножество базового контента: регионы, перечисленные в `Edition_Demo.asset`. Регион базового пака, который есть в `Edition_Full`, но отсутствует в `Edition_Demo`, не попадает в список сцен Demo-билда.
* **Optional (DLC)** — регионы с `PackId` ≠ `base`. Они не входят ни в одну редакцию и никогда не добавляются в список сцен базовых билдов. Договорённость по размещению: `Assets/_Project/Content/DLC/<PackId>/` и `Assets/_Project/Scenes/DLC/`. Любой ассет по этим путям, достижимый из базового билда, — ошибка валидации и ошибка проверки BuildReport.

## Как добавить регион

1. Создать сцену и добавить её в проект (в `Build Profiles` включать не обязательно — конвейер подставляет список сцен сам).
2. `Assets > Create > TLN > Editions > Region Definition`, указать `RegionId` (формат `<пак>.<имя>`, например `base.frozen_pass`), `PackId`, `SceneName`, при необходимости `AdditiveSceneNames`, имя и запасное имя.
3. Добавить регион в `GameContentCatalog.Regions`.
4. Базовый регион: добавить его id в `Edition_Full.RegionIds` (и в `Edition_Demo.RegionIds`, если он должен быть в Demo).
5. Запустить `TLN > Build > Validate Demo` и `Validate Full`.

## Как ограничить регион

* **Только Full:** id есть в `Edition_Full.RegionIds`, нет в `Edition_Demo.RegionIds`. В Demo статус будет `NotInEdition`, а сцена не попадёт в билд.
* **Только за DLC:** `PackId` ≠ `base`, пак описан в каталоге (см. раздел «DLC» ниже).

## Как добавлять предметы и другой контент

Предметы по-прежнему регистрируются в `ItemCatalog` по строковому `Id`, префабы мира — в `WorldPrefabCatalog`. Требования к стабильности идентификаторов:

* `ItemDefinition.Id` и `PrefabId` уникальны и не меняются после выхода игры (на них ссылаются сохранения). Валидатор ищет пустые и повторяющиеся id.
* `PersistentWorldEntity._id` уникален среди всех включаемых в билд сцен (валидатор сканирует файлы сцен).
* Контент платного пака, на который ссылаются сохранения, при отсутствии пака не удаляется из сохранения (см. `SaveCompatibility.md`).

## Addressables

Группы Addressables (`Icons`, `WorldPrefabs`, `Default Local Group`, локализация) общие для всех билдов. Конвейер явно вызывает `AddressableAssetSettings.BuildPlayerContent` перед каждой сборкой (настройка проекта `Build Addressables on Player Build` выключена). Пока платного контента в Addressables нет, разделять группы не требуется. Когда он появится, платные записи нужно выносить в отдельные группы пака; проверка BuildReport содержимое бандлов Addressables не охватывает (см. `Builds/BuildPipeline.md`).

## DLC (каркас)

Реального DLC нет. Есть только каркас, чтобы первый DLC добавлялся данными. Магазина, модов и загрузки контента нет.

* **Пак** — `ContentPackDefinition`: `PackId`, `DlcAppId` (Steam App ID DLC, сейчас `0`), `ContentVersion`, `RequiredContentApi`. Версия контрактов — `GameContentApi.Version` (сейчас `1`); пак с более высоким требованием получает `Incompatible`.
* **Доступность региона** — `ContentAccessService.GetRegionAvailability` проверяет по порядку: входит ли в редакцию (для DLC нужна `SupportsDlc`, в Demo — `NotInEdition`), известен ли пак (`Unknown`), куплен ли (`NotOwned`), совместим ли (`Incompatible`), установлен ли (`NotInstalled`). Итог `Available` — регион можно загружать.
* **Без Steam** — `LocalContentEntitlementService`: база всегда куплена; DLC считается купленным только в Editor и Development-сборке и только если пак есть в `GameEditionConfig.DevelopmentOwnedPackIds`; «установлен» — сцены пака есть в билде. В Release без Steam любой DLC не куплен.

Как добавить первый DLC:

1. `Assets > Create > TLN > Editions > Content Pack`, добавить в `GameContentCatalog.Packs`.
2. Создать регион с этим `PackId`, добавить в `GameContentCatalog.Regions`. В `RegionIds` редакций DLC-регионы **не** вносятся.
3. Ассеты — в `Assets/_Project/Content/DLC/<PackId>/`, сцены — в `Assets/_Project/Scenes/DLC/`.
4. Подключить Steam-реализацию `IContentEntitlementService` (`Builds/SteamIntegration.md`).

Отложено: способ доставки контента DLC (отдельный бандл, каталог Addressables или Steam depot — не выбран), UI покупки, проверка версии пака сверх `RequiredContentApi`.
