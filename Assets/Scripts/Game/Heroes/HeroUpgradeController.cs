using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.MainMenu;
using com.FortunePunch.Skills;
using com.FortunePunch.UI;
using UnityEngine;

namespace com.FortunePunch.Heroes
{
    // Открывает страницу прокачки героя и передаёт нажатия в HeroRoster.
    public sealed class HeroUpgradeController : IInitializable, IDisposable
    {
        private readonly Window<HeroUpgradeView> _window;
        private readonly CanvasGroup _list;        // список героев под страницей: фона у неё нет
        private readonly HeroRoster _roster;
        private readonly PlayerBalance _balance;
        private readonly SkillCatalog _catalog;
        private readonly MainMenuController _menu;
        private readonly EventBus _bus;
        private readonly DisposableBag _disposables = new();
        private CharacterConfig _hero;

        public HeroUpgradeController(HeroUpgradeView view, HeroRoster roster, PlayerBalance balance,
            SkillCatalog catalog, MainMenuController menu, EventBus bus,
            CanvasGroup list)
        {
            _list = list;
            _window = new Window<HeroUpgradeView>(view, window =>
            {
                window.BackClicked += Close;
                window.LevelUpClicked += LevelUp;
                window.RankUpClicked += RankUp;
            }, () => ShowList(true));
            _roster = roster;
            _balance = balance;
            _catalog = catalog;
            _menu = menu;
            _bus = bus;
        }

        public void Initialize()
        {
            _menu.PageChanged += Close;
            _bus.Subscribe<BalanceChangedSignal>(_ => Refresh()).AddTo(_disposables);
            _bus.Subscribe<HeroesChangedSignal>(_ => Refresh()).AddTo(_disposables);
        }

        public void Dispose()
        {
            _menu.PageChanged -= Close;
            _disposables.Dispose();
        }

        public void Open(CharacterConfig hero)
        {
            _hero = hero;
            _window.Open();
            ShowList(false);
            Refresh();
        }

        private void Close() => _window.Close();

        private void ShowList(bool visible)
        {
            if (_list == null) return;
            _list.alpha = visible ? 1f : 0f;
            _list.blocksRaycasts = visible;
        }

        private void LevelUp() => _roster.TryUpgrade(_hero);

        private void RankUp() => _roster.TryRankUp(_hero);

        private void Refresh()
        {
            if (!_window.IsOpen || _hero == null) return;

            var level = _roster.Level(_hero);
            var stars = _roster.Stars(_hero);
            var hasNext = _hero.TryGetUpgrade(level, out var upgrade);
            var boosters = _catalog.BoostersOf(_hero.id);
            var abilities = new HeroAbilityData[boosters.Length];
            for (var i = 0; i < boosters.Length; i++)
            {
                var skill = _catalog.Booster(boosters[i]);
                var locked = level < SkillCatalog.BoosterLevels[i];
                abilities[i] = new HeroAbilityData
                {
                    Icon = skill.icon,
                    Locked = locked,
                    Caption = locked ? $"С {SkillCatalog.BoosterLevels[i]} УР." : skill.title.ToUpperInvariant()
                };
            }

            _window.View.Show(new HeroUpgradeData
            {
                Config = _hero,
                Coins = _balance.Coins,
                Gems = _balance.Gems,
                Level = level,
                Stars = stars,
                Current = _roster.Stats(_hero),
                Next = _roster.Stats(_hero, level + 1, stars),
                HasNext = hasNext,
                Experience = _roster.Experience(_hero),
                NeedExperience = upgrade.needExperience,
                NeedCoins = upgrade.needCoins,
                AtLimit = hasNext && level >= _roster.LevelLimit(_hero),
                CanUpgrade = _roster.CanUpgrade(_hero),
                MaxStars = stars >= _roster.MaxStars,
                Cards = _roster.CardCount(_hero),
                NeedCards = _roster.CardsForStar(_hero),
                NeedGems = _roster.GemsForStar(_hero),
                CanRankUp = _roster.CanRankUp(_hero),
                Abilities = abilities
            });
        }
    }
}
