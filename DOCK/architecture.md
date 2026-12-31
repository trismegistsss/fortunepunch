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
- `Balance`: `BalanceConfig`, `PlayerBalance` (монеты, кристаллы, энергия с восстановлением, уровень игрока).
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
