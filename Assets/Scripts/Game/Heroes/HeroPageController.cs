using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;

namespace com.FortunePunch.Heroes
{
    // Связывает список героев с карточками: состояние берёт из HeroRoster, нажатия отдаёт ему же.
    public sealed class HeroPageController : IInitializable, IDisposable
    {
        private readonly HeroPageView _view;
        private readonly HeroRoster _roster;
        private readonly EventBus _bus;
        private readonly HeroUpgradeController _upgrade;
        private readonly DisposableBag _disposables = new();

        public HeroPageController(HeroPageView view, HeroRoster roster, EventBus bus, HeroUpgradeController upgrade)
        {
            _upgrade = upgrade;
            _view = view;
            _roster = roster;
            _bus = bus;
        }

        public void Initialize()
        {
            var cards = _view.Build(_roster.All.Count);
            for (var i = 0; i < _roster.All.Count; i++)
            {
                var config = _roster.All[i];
                cards[i].name = "Hero_" + config.id;
                cards[i].Clicked += () => _roster.Select(config);
                cards[i].BuyClicked += () => _roster.TryBuy(config);
                cards[i].UpgradeClicked += () => _upgrade.Open(config);
            }

            _bus.Subscribe<BalanceChangedSignal>(_ => Refresh()).AddTo(_disposables);
            _bus.Subscribe<HeroesChangedSignal>(_ => Refresh()).AddTo(_disposables);
            Refresh();
        }

        public void Dispose() => _disposables.Dispose();

        private void Refresh()
        {
            for (var i = 0; i < _roster.All.Count; i++)
            {
                var config = _roster.All[i];
                var level = _roster.Level(config);
                var hasUpgrade = config.TryGetUpgrade(level, out var upgrade);
                _view.Cards[i].Show(new HeroCardData
                {
                    Config = config,
                    State = _roster.State(config),
                    Selected = _roster.Selected == config,
                    Level = level,
                    Rank = _roster.Rank(config),
                    Stars = _roster.Stars(config),
                    AtLimit = hasUpgrade && level >= _roster.LevelLimit(config),
                    Experience = _roster.Experience(config),
                    HasUpgrade = hasUpgrade,
                    Upgrade = upgrade,
                    CanUpgrade = _roster.CanUpgrade(config)
                });
            }
        }
    }
}
