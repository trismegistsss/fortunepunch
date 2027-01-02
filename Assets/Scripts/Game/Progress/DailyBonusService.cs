using System;
using System.Collections.Generic;
using System.Linq;
using com.FortunePunch.Data;

namespace com.FortunePunch.Progress
{
    // Бонус за вход из DailyBonus.csv: цикл из 7 дней, пропущенный день начинает серию заново.
    // Несколько строк одного дня - несколько призов.
    public sealed class DailyBonusService
    {
        private readonly GameTables _tables;
        private readonly ProgressStore _store;
        private readonly RewardService _rewards;
        private List<DailyRewardRow[]> _days;

        public DailyBonusService(GameTables tables, ProgressStore store, RewardService rewards)
        {
            _tables = tables;
            _store = store;
            _rewards = rewards;
        }

        private List<DailyRewardRow[]> Table =>
            _days ??= _tables.dailyBonus.GroupBy(r => r.day).Select(g => g.ToArray()).ToList();

        public int Days => Table.Count;
        public IReadOnlyList<DailyRewardRow> Rewards(int day) => Table[day];

        private string Today => ProgressStore.Day(_store.Now.Date);
        public bool CanClaim => string.CompareOrdinal(Today, _store.Data.bonusDate) > 0;

        // день цикла (с нуля): который можно забрать сейчас или только что забран
        public int Current
        {
            get
            {
                var data = _store.Data;
                if (!CanClaim) return Math.Max(0, data.bonusDay - 1);
                return data.bonusDate == ProgressStore.Day(_store.Now.Date.AddDays(-1)) ? data.bonusDay % Days : 0;
            }
        }

        public TimeSpan UntilNext => _store.Now.Date.AddDays(1) - _store.Now;

        public bool TryClaim()
        {
            if (!CanClaim) return false;

            var day = Current;
            _store.Data.bonusDay = day + 1;
            _store.Data.bonusDate = Today;
            _store.Save();
            foreach (var reward in Rewards(day)) _rewards.Grant(reward.itemId, reward.amount);
            return true;
        }
    }
}
