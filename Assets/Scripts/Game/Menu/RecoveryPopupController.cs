using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;

namespace com.FortunePunch.MainMenu
{
    // Выбранный герой восстанавливается: ждать, вылечить зельем или кристаллами, либо взять другого.
    public sealed class RecoveryPopupController : IInitializable, ITickable, IDisposable
    {
        private readonly RecoveryPopupView _view;
        private readonly HeroRoster _roster;
        private readonly PlayerBalance _balance;
        private readonly BalanceConfig _config;
        private readonly Action _openHeroes;

        public RecoveryPopupController(RecoveryPopupView view, HeroRoster roster, PlayerBalance balance,
            BalanceConfig config, Action openHeroes)
        {
            _view = view;
            _roster = roster;
            _balance = balance;
            _config = config;
            _openHeroes = openHeroes;
        }

        private int Price => _config.recoveryPrice[(int)_roster.Selected.rarity];

        public void Initialize()
        {
            _view.HealClicked += Heal;
            _view.HeroesClicked += Heroes;
            _view.CloseClicked += Close;
        }

        public void Dispose()
        {
            _view.HealClicked -= Heal;
            _view.HeroesClicked -= Heroes;
            _view.CloseClicked -= Close;
        }

        public void Open()
        {
            _view.SetOpen(true);
            Tick();
        }

        public void Tick()
        {
            if (_view == null || !_view.IsOpen) return;

            var left = _roster.RecoveryLeft(_roster.Selected);
            if (left <= TimeSpan.Zero)
            {
                Close();
                return;
            }

            var seconds = (int)Math.Ceiling(left.TotalSeconds);
            var time = seconds >= 3600
                ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
                : $"{seconds / 60}:{seconds % 60:00}";
            var potion = _balance.Potions > 0;
            _view.Show($"{_roster.Selected.displayName} восстанавливается\n{time}",
                potion ? $"ЗЕЛЬЕ ({_balance.Potions})" : $"ЛЕЧИТЬ: {Price}",
                potion || _balance.Gems >= Price);
        }

        private void Heal()
        {
            var hero = _roster.Selected;
            if (!_balance.TryUsePotion() && !_balance.TrySpend(CurrencyType.Gems, Price)) return;
            _roster.EndRecovery(hero);
            Close();
        }

        private void Heroes()
        {
            Close();
            _openHeroes();
        }

        private void Close()
        {
            if (_view != null) _view.SetOpen(false);
        }
    }
}
