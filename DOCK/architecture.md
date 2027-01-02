# Кор и базовые системы

Код: `Assets/Scripts/Game`, ассеты: `Assets/Configs`. Системы пока не связаны друг с другом и не подключены к сценам.

## Кор (`Core`)
Основа взята из PuzzleArena, без Zenject и UniRx.

| Было | Стало |
|---|---|
| MonoInstaller / Container | `BaseInstaller` + `ServiceContainer` (зависимости через конструкторы) |
| SignalBus | `EventBus` |
| ReactiveProperty, CompositeDisposable | `ReactiveProperty<T>`, `DisposableBag` |
| UniTask / Observable.Interval | `Awaitable` |

Также: `AppModel`, сигналы приложения, `BaseSceneController`, `BaseStateController`, `CheckInternetService`, `ISaveStorage` / `JsonFileStorage`.

## Системы
- `Balance`: `BalanceConfig`, `PlayerBalance` (монеты, кристаллы, ежедневная выдача, обмен, уровень игрока).
- `Data`: `GameTables` — таблицы из `Assets/Configs/Csv` (перенесены из PuzzleArena). После правки CSV: меню
  `FortunePunch > Import Game Tables`; кристальные суммы импорт умножает на 10. Бой и прогрессия читают таблицы с этапа 2.
- `Slot`: `SlotSymbolConfig`, `SlotConfig` (веса, тройки, смешанные комбинации, пара), `SlotEvaluator`, `ReelView`, `SlotMachine`.
  Префаб: `Assets/Prefabs/Slot/SlotMachine.prefab`. Запуск: `machine.Spin(result => ...)`.
- `Characters`: `CharacterConfig`, `CharacterDatabase`. Открыты Рыцарь и Ведьма.
- `Achievements`: `AchievementConfig`, `AchievementDatabase`, `AchievementService`.

## Подключение (следующий этап)
Наследник `BaseInstaller` регистрирует сервисы:

```csharp
protected override void SetModels()
{
    var storage = Container.Register<ISaveStorage>(new JsonFileStorage());
    Container.Register(new PlayerBalance(balanceConfig, storage, Bus));
    Container.Register(new AchievementService(achievements, storage, Bus));
}
```

## Выплаты слота
Средний множитель 0.964 (игрок в небольшом минусе), частота выигрыша 45.35%, пара возвращает ставку.
Значения посчитаны точно по всем комбинациям; после изменения весов или выплат пересчитайте.

## Ассеты
Меню `FortunePunch > Generate Default Configs` создаёт только недостающие ассеты и префаб, существующие не перезаписывает.
Цены, параметры, выплаты и пороги достижений стартовые, их нужно настроить под геймдизайн.

## Колесо и арена (2027-01-02)

- `Wheel/`: `WheelService` (сохранение `wheel.json`, выбор и выдача приза), `WheelView`, `WheelController`.
  Приз выбирается при нажатии, выдаётся после анимации; незабранный выдаётся при следующем запуске.
- Арена боя: `HeroRoster.Arena`, выбор стрелками в поиске соперника, показывает `BattleInstaller`.

## Умения (2027-01-02)

- `Skills/SkillCatalog` (ассет), `Skills/SkillInventory` (сохранение `skills.json`), `Battle/SkillRules` (эффекты без сцены,
  ими пользуются бой и симулятор), `Menu/PrepView` и `PrepController`.

## Прокачка героя (2027-01-02)

- Уровни лежат в `CharacterConfig.upgrades` (генерируются из `GameTables.heroCurves`); параметры в бою считает
  `HeroRoster.Stats` с учётом звёзд. Страница: `Heroes/HeroUpgradeView` и `HeroUpgradeController`.

## Окна (2027-01-02)

Все окна — префабы в `Assets/Prefabs/UI/FortunePunch/Windows/`, открываются и закрываются через `UIManager` из `Modules/UIModule`. В коде окна не собираются: частицы и эффекты тоже лежат в префабах выключенными.

- База: `UI/GameWindow` (наследник `BasePopUp`) — затемнение и выезд окна, элементы из списка `appear` выпрыгивают по очереди, кнопки пружинят.
- Контроллер держит `UI/Window<T>`: `Open()`, `Close()`, `View` (null, пока окно закрыто). Подписки на события вешаются в `bind` при каждом открытии.
- Префаб: корень (`Canvas`, `GraphicRaycaster`, компонент окна) → `Content` → `Dim` + `Window`.
- HUD — объект `UI` сцены. `MainInstaller` и `BattleInstaller` вызывают `DestroyAllItems()` и `Reinstall()`.
- Итог боя — `UI/ResultView`: кадр героя (анимация `win` / `lose`), значок итога, награды всплывают по одной с подсчётом.
- `UISubstrate` убрана из Main и Battle: `UIManager` при привязке включал её непрозрачной поверх экрана.
- Внутри наследника `UIViewer` пишите `UnityEngine.Object.Destroy(x)`: просто `Destroy(x)` попадает в `UIViewer.Destroy(bool)` и закрывает окно.

| Префаб | Компонент |
|---|---|
| GemPopup | GemPopupView |
| RecoveryPopup | RecoveryPopupView |
| WheelPopup | WheelView |
| PrepPopup | PrepView |
| HeroUpgradeSubPage | HeroUpgradeView |
| DailyNotice | NoticeView |
| OpponentSearchWindow | OpponentSearchView |
| ExitPopup | ExitView |
| ResultPopup | ResultView |

## Задания и бонус (2027-01-02)
- `Progress`: `ProgressStore` (сохранение `progress.json`), `TaskService`, `DailyBonusService`, `RewardService` (выдача по id предмета).
- Меню: `TasksController`, `RewardsController`; окна `TasksPopup`, `DailyBonusWindow`, `LevelUpWindow` — префабы, собраны из макетов `DailyTasksPopup` и `DailyBonusPopup`.
- Прогресс заданий пишут `BattleController` и `WheelController` через `TaskService.Track`.
