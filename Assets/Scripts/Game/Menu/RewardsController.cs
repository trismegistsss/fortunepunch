using System;
using System.Collections.Generic;
using System.Linq;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using com.FortunePunch.Progress;
using com.FortunePunch.UI;
using UnityEngine;

namespace com.FortunePunch.MainMenu
{
    // При входе в меню: бонус за вход, затем поздравление с новым уровнем. Уровень может вырасти и в самом меню.
    public sealed class RewardsController : IInitializable, ITickable, IDisposable
    {
        [Serializable]
        public sealed class Icons
        {
            public Sprite coins, gems, potion, experience, card;

            public Sprite Of(string itemId) => RewardService.Kind(itemId) switch
            {
                RewardKind.Coins => coins,
                RewardKind.Gems => gems,
                RewardKind.Potion => potion,
                RewardKind.HeroExperience => experience,
                _ => card
            };
        }

        private readonly Window<DailyBonusView> _bonusWindow;
        private readonly Window<LevelUpView> _levelWindow;
        private readonly DailyBonusService _bonus;
        private readonly TaskService _tasks;
        private readonly PlayerBalance _balance;
        private readonly ProgressStore _store;
        private readonly Icons _icons;

        public RewardsController(DailyBonusView bonusPrefab, LevelUpView levelPrefab, DailyBonusService bonus,
            TaskService tasks, PlayerBalance balance, ProgressStore store, Icons icons)
        {
            _bonus = bonus;
            _tasks = tasks;
            _balance = balance;
            _store = store;
            _icons = icons;
            _bonusWindow = new Window<DailyBonusView>(bonusPrefab, window =>
            {
                window.CloseClicked += () => _bonusWindow.Close();
                window.ClaimClicked += Claim;
            });
            _levelWindow = new Window<LevelUpView>(levelPrefab,
                window => window.ContinueClicked += () => _levelWindow.Close());
        }

        public void Initialize()
        {
            if (!_bonus.CanClaim) return;
            _bonusWindow.Open();
            Present();
        }

        public void Dispose() { }

        public void Tick()
        {
            if (_bonusWindow.IsOpen)
            {
                var left = _bonus.UntilNext;
                _bonusWindow.View.ShowTimer($"Следующая награда через {left.Hours:00}:{left.Minutes:00}:{left.Seconds:00}");
                return;
            }

            if (_balance.Level > _store.Data.seenLevel) Celebrate();
        }

        private void Present()
        {
            var data = new BonusDayData[_bonus.Days][];
            for (var i = 0; i < data.Length; i++)
                data[i] = _bonus.Rewards(i)
                    .Select(r => new BonusDayData { Icon = _icons.Of(r.itemId), Amount = r.amount.ToString() }).ToArray();

            var today = string.Join(", ",
                _bonus.Rewards(_bonus.Current).Select(r => RewardService.Describe(r.itemId, r.amount)));
            _bonusWindow.View.Present(data, _bonus.Current, _bonus.CanClaim, $"Сегодня: {today}");
        }

        private void Claim()
        {
            if (_bonus.TryClaim()) Present();
        }

        private void Celebrate()
        {
            var opened = new List<string>();
            var level = _balance.Level;
            var seen = _store.Data.seenLevel;
            foreach (TaskPeriod period in Enum.GetValues(typeof(TaskPeriod)))
            {
                var need = _tasks.UnlockLevel(period);
                if (need > seen && need <= level)
                    opened.Add(period == TaskPeriod.Daily ? "задания дня" : "задания недели");
            }

            _store.Data.seenLevel = level;
            _store.Save();
            _levelWindow.Open().Present($"УРОВЕНЬ {level}",
                opened.Count > 0 ? "Открыто:\n" + string.Join("\n", opened) : "Так держать!\nВы растёте в лигах арены.");
        }
    }
}
