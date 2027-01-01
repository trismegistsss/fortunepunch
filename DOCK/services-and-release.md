# Покупки, реклама, согласия, таблицы и выпуск в Google Play

## Картинки и атласы
`FortunePunch/Optimize Art And Build Atlases` — подбирает размеры импорта по фактическому размеру на экране и пересобирает
`Assets/Atlases`. Исходные PNG и ссылки в префабах/сценах не меняются. Фоны, анимации и крупные картинки в атласы не входят.
После добавления нового арта запустить ещё раз. Отчёт: `Logs/art-optimizer.txt`.

## Внутриигровые покупки (пока ни к чему не подключены)
`Iap/IapService` (Unity IAP 5.6.2) + `Configs/Iap/IapCatalog.asset`. Подключение: зарегистрировать в инсталлере
`new IapService(catalog, balance, storage)`, кнопки вызывают `Purchase(id, done)`, цена — `Price(id)`.
В редакторе покупка имитируется. Товары с теми же id создать в Play Console (In-app products). Чеки на сервере не проверяются.

## Реклама и согласия
- `Resources/AdsConfig.asset`: режим Appodeal, **тестовый режим включён**, ключ пустой. В редакторе — эмуляция.
- Порядок сцен: `Splash` (только анимация) → `Start` → `Main`. Все проверки в `Start` (`Startup/StartController`):
  интернет, обновление из Google Play, окно `LegalPopUp` (первый запуск), реклама и CMP, Facebook, вход в Play Games.
  Без сети сетевые шаги пропускаются, игра открывается.
- Повторный выбор (кнопка PRIVACY, ещё не сделана): `UIManager.Instance.AddItem(legalPopUpPrefab)`.
- Ссылки на политику и согласие: `Legal/LegalLinks` (game2dev.com) — проверить, что страницы подходят этой игре.
- Показ: `AdsManager.Instance.ShowRewarded(placement, done)`, `ShowExitInterstitial(done)`.

## Заменить перед релизом
| Что | Где |
| --- | --- |
| Appodeal App Key | `Resources/AdsConfig.asset`; затем выключить `appodealTestMode` |
| AdMob App ID (сейчас тестовый Google) | Appodeal > Settings и `Plugins/Android/appodeal.androidlib/AndroidManifest.xml` |
| Facebook App ID и Client Token | Facebook > Edit Settings и `Plugins/Android/facebook_manifest.androidlib/AndroidManifest.xml` (без кнопки Regenerate Android Manifest). Пока не заполнены, SDK выключен |
| Play Games App ID | Window > Google Play Games > Setup > Android Setup (до этого манифеста GPGS в проекте нет) |
| ID таблиц | `Resources/LeaderboardConfig.asset` |

## Таблицы рекордов и рейтинга
`Leaderboards/Leaderboard`: `Submit/Load/Report(LeaderboardType.Records | Rating, ...)`. Пока ID пуст или стор недоступен,
работает местная таблица с выдуманными соперниками. `LeaderboardPanelView` заполняет строки «Зала славы» (не подключён).
Для Google Play нужен define `GPGS_ENABLED` (Player Settings > Scripting Define Symbols) после настройки плагина.

## Сборка для Google Play
Настроено: package `com.g2d.FortunePunch` (после первой загрузки в Play не меняется), IL2CPP ARMv7 + ARM64, AAB,
R8 (`Plugins/Android/proguard-user.txt`), свои gradle-шаблоны, проверка обновления на сцене Start.
- Release-сборка сама повышает версию и versionCode (`Tools/Version`).
- Перед сборкой: Assets > External Dependency Manager > Android Resolver > Force Resolve.
- Keystore создать свой (Player Settings > Publishing Settings) и не коммитить.
- Play Console: формы Data safety, реклама, Advertising ID; загрузить mapping.txt и символы.
- Сборка на устройстве ещё не проверялась.
