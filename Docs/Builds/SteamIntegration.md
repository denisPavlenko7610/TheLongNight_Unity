# Steam: подготовка

Steamworks SDK в проект **не добавлялся**, настоящих App ID и depot ID нет. Подготовлено всё, что можно сделать без них: поля идентификаторов, проверки, генератор скриптов SteamPipe, описание Steam Cloud.

## Идентификаторы

Идентификаторы лежат в ассетах, не в коде. Сейчас везде `0` (не настроено); придумывать их нельзя, `480` (тестовое приложение Steam) запрещён.

| Ассет | Поля |
|---|---|
| `Config/Editions/Edition_Full.asset` | `Steam App Id`, `Steam Windows Depot Id` |
| `Config/Editions/Edition_Demo.asset` | `Steam App Id` и `Steam Windows Depot Id` приложения демо, `Full Game Steam App Id` (ссылка на магазин) |
| `ContentPackDefinition` | `Dlc App Id` (паков пока нет) |

Depot ID берётся из Steamworks, он не обязан быть App ID + 1. Правила проверки — в `BuildPipeline.md` (валидатор). Нули дают предупреждение, а с ключом `-tlnSteamRelease` — ошибку; то же для `Company Name` = `DefaultCompany`.

`steam_appid.txt` в репозиторий не попадает (`.gitignore`) и исключён из depot.

## Что работает без Steam

* Игра запускается без клиента Steam: `LocalContentEntitlementService` к Steam не обращается.
* `IStoreLinkService.OpenFullGamePage()` открывает `https://store.steampowered.com/app/<FullGameSteamAppId>`; только в Demo и только при ненулевом ID, иначе возвращает `false`. Кнопки в интерфейсе нет.

## Скрипты SteamPipe

Код: `Editor/Release/SteamPipeScripts.cs` (генерация текста, покрыта тестами) и `SteamPipeExporter.cs` (меню и запись файлов).

Меню: `TLN > Build > Steam > Generate SteamPipe Scripts (Demo | Full)`. Из командной строки: `TLN.Editor.Release.SteamPipeExporter.GenerateSteamScriptsDemo` / `GenerateSteamScriptsFull`. Генератор отказывается работать, если не заданы настоящие App ID и depot ID, нет успешной сборки этой редакции с отчётом `Builds/Reports/<Demo|Full>-latest.json` или запрошена Development-сборка.

Результат — `Builds/Steam/<Demo|Full>/` (в `.gitignore` вместе с `/Builds/`):

| Файл | Назначение |
|---|---|
| `app_build_<AppID>_preview.vdf` | `"Preview" "1"`: только журнал и список файлов, ничего не загружается |
| `app_build_<AppID>.vdf` | `"Preview" "0"`: настоящая загрузка |
| `depot_build_<DepotID>.vdf` | всё из `Builds/Windows/<Demo|Full>/`, кроме `*.pdb`, `steam_appid.txt` и папок `*_BackUpThisFolder_ButDontShipItWithYourGame`, `*_BurstDebugInformation_DoNotShip` |
| `upload.cmd` | запускает steamcmd: без аргумента — preview, с аргументом `upload` — загрузка |

Билд сам live не ставится (ключа `SetLive` нет). Пароль нигде не хранится: `upload.cmd` берёт имя аккаунта из `STEAM_BUILD_ACCOUNT`, путь к steamcmd — из `STEAMCMD` (по умолчанию из PATH), пароль спрашивает steamcmd.

Порядок: собрать Demo или Full → сгенерировать скрипты → запустить `upload.cmd` (preview) и проверить список файлов в `Builds/Steam/Output/<Demo|Full>/` (нет `steam_appid.txt`, `.pdb` и папок отладочных символов) → `upload.cmd upload` → выбрать ветку для билда в Steamworks вручную.

## Что сделать в Steamworks (владелец аккаунта)

Названия разделов сверяйте с документацией на partner.steamgames.com: на вашем аккаунте этот список не проверялся.

1. Приложение полной игры: App ID и depot Windows 64-bit, числа записать в `Edition_Full.asset`.
2. Демо — отдельное приложение со своим App ID и depot; числа в `Edition_Demo.asset`, App ID полной игры — в `Full Game Steam App Id`.
3. Параметры запуска: Full — `TheLongNight.exe`, Demo — `TheLongNight_Demo.exe`.
4. Steam Cloud (ниже): Auto-Cloud и квоты отдельно для Full и Demo.
5. Отдельный аккаунт для загрузки билдов с двухфакторной защитой.
6. DLC позже: отдельное приложение-DLC, его App ID — в `ContentPackDefinition.DlcAppId`.

## Steam Cloud (Auto-Cloud)

Auto-Cloud работает без SDK и синхронизирует файлы по маске. Игра пишет `<persistentDataPath>/<SaveFolderName>/slot_<n>.json` и служебные `slot_<n>.json.bak`, `.tmp`, `.corrupt`. На Windows `persistentDataPath` — `%USERPROFILE%\AppData\LocalLow\<Company Name>\<Product Name>`.

| Поле | Full | Demo |
|---|---|---|
| Root | `WinAppDataLocalLow` | `WinAppDataLocalLow` |
| Subdirectory | `<Company Name>/TheLongNight/Saves` | `<Company Name>/TheLongNight/Saves_Demo` |
| Pattern | `slot_*.json` | `slot_*.json` |
| Recursive | выключено | выключено |

* `Company Name` входит в путь, сейчас он `DefaultCompany`. Сменить его нужно **до** первого публичного билда, иначе сохранения игроков останутся в старой папке.
* Маска не должна захватывать `.bak`, `.tmp`, `.corrupt`; проверьте на тестовом приложении.
* Demo и Full — разные приложения с разными облачными хранилищами. Импорт Demo→Full читает локальную папку `Saves_Demo`, поэтому работает только на том же компьютере.
* Реальный размер сохранения не измерялся: квоты задавайте с запасом.

## Подключение Steam SDK позже

1. Добавить Steamworks-пакет (Steamworks.NET или Facepunch.Steamworks) отдельным решением.
2. Инициализировать Steam в `ProjectLifetimeScope`; без клиента Steam оставить `LocalContentEntitlementService`: игра обязана запускаться без Steam.
3. Реализовать `IContentEntitlementService` через владение и установку DLC и заменить регистрацию; код геймплея менять не нужно.
4. Для `IStoreLinkService` можно использовать оверлей Steam, оставив URL запасным вариантом.
5. Для локального запуска с SDK положить `steam_appid.txt` рядом с `.exe`; `480` в релизной конфигурации не использовать.

Каталог steamcmd (в нём кэш входа) держите вне репозитория.

## Статус проверок

| Что | Статус |
|---|---|
| Генерация текста скриптов (`SteamPipeScriptsTests`) | PASS |
| Поля depot ID и проверки валидатора | PASS (`EditionConfigAssetTests`, валидатор без ошибок) |
| `SteamPipeExporter` в Editor, запись файлов | NOT TESTED |
| Выгрузка через `steamcmd` (preview и upload) | NOT TESTED: нет App ID, depot ID и аккаунта |
| Шаблоны `FileExclusion` для папок | NOT TESTED: нужна проверка по preview |
| Auto-Cloud: маска и путь | NOT TESTED: нужно приложение в Steamworks |
| Работа со Steam SDK | DEFERRED |

Документация Steamworks: [Uploading to Steam](https://partner.steamgames.com/doc/sdk/uploading), [Steam Cloud](https://partner.steamgames.com/doc/features/cloud).
