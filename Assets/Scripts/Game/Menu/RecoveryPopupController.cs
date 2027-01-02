using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.UI;

namespace com.FortunePunch.MainMenu
{
    // Выбранный герой восстанавливается: ждать, вылечить зельем или кристаллами, либо взять другого.
    public sealed class RecoveryPopupController : IInitializable, ITickable, IDisposable
    {
        private readonly Window<RecoveryPopupView> _window;
        private readonly HeroRoster _roster;
        private readonly PlayerBalance _balance;
        private readonly BalanceConfig _config;
        private readonly Action _openHeroes;

        public RecoveryPopupController(RecoveryPopupView view, HeroRoster roster, PlayerBalance balance,
            BalanceConfig config, Action openHeroes)
        {
            _window = new Window<RecoveryPopupView>(view, window =>
            {
                window.HealClicked += Heal;
                window.HeroesClicked += Heroes;
                window.CloseClicked += Close;
            });
            _roster = roster;
            _balance = balance;
            _config = config;
            _openHeroes = openHeroes;
        }

        private int Price => _config.recoveryPrice[(int)_roster.Selected.rarity];

        public void Initialize() { }

        public void Dispose() { }

        public void Open()
        {
            _window.Open();
            Tick();
        }

        public void Tick()
        {
            var view = _window.View;
            if (view == null) return;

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
            view.Show($"{_roster.Selected.displayName} восстанавливается\n{time}",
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

        private void Close() => _window.Close();
    }
}
