using System;
using System.Collections.Generic;
using System.Linq;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Data;

namespace com.FortunePunch.Progress
{
    // Что считают задания. Порядок совпадает с массивом значков окна.
    public enum TaskMetric
    {
        Wins, Matches, Damage, WheelSpins, Boosters, Perks, Trophies, Symbols, OwnChips, Chips,
        Triples, Mixes, WinningSpins, Crits, WinStreak, Coins, Heroes, GoldHero
    }

    public enum TaskPeriod
    {
        Daily,
        Weekly
    }

    // Ежедневные и недельные задания из Challenges.csv, переложенные на слот (GDD: 3 и 5 заданий, 3 замены в день).
    public sealed class TaskService
    {
        public const int DailyCount = 3;
        public const int WeeklyCount = 5;
        public const int RerollsPerDay = 3;

        private static readonly string[] Texts =
        {
            "Победите в боях", "Сыграйте боёв", "Нанесите урона", "Крутите колесо фортуны", "Примените усилитель",
            "Используйте перки", "Заработайте кубков", "Соберите символов в линии", "Выбейте фишки героя",
            "Выбейте цветные фишки", "Соберите тройки", "Соберите комбинации", "Выигрышные вращения",
            "Критические удары", "Победите подряд", "Заработайте монет в боях", "Сыграйте разными героями",
            "Бои золотым героем"
        };

        private readonly GameTables _tables;
        private readonly PlayerBalance _balance;
        private readonly HeroRoster _roster;
        private readonly ProgressStore _store;
        private readonly RewardService _rewards;
        private readonly Random _rng = new();

        public TaskService(GameTables tables, PlayerBalance balance, HeroRoster roster, ProgressStore store,
            RewardService rewards)
        {
            _tables = tables;
            _balance = balance;
            _roster = roster;
            _store = store;
            _rewards = rewards;
        }

        private ProgressData Data => _store.Data;

        public int UnlockLevel(TaskPeriod period)
        {
            var action = period == TaskPeriod.Daily ? "daily_missions" : "weekly_missions";
            var row = _tables.playerLevels.Find(r => r.unlock == action);
            return row?.level ?? 1;
        }

        public bool Unlocked(TaskPeriod period) => _balance.Level >= UnlockLevel(period);

        public int Rerolls => Data.rerolls;

        public IReadOnlyList<TaskState> Tasks(TaskPeriod period)
        {
            Refresh();
            return period == TaskPeriod.Daily ? Data.daily : Data.weekly;
        }

        public TimeSpan UntilReset(TaskPeriod period)
        {
            var today = _store.Now.Date;
            var next = period == TaskPeriod.Daily ? today.AddDays(1) : Monday(today).AddDays(7);
            return next - _store.Now;
        }

        // новый день и новая неделя приносят новый набор
        public void Refresh()
        {
            var today = _store.Now.Date;
            var changed = false;
            if (Unlocked(TaskPeriod.Daily) && Data.dailyDate != ProgressStore.Day(today))
            {
                Data.dailyDate = ProgressStore.Day(today);
                Data.daily = Pick("day", DailyCount);
                Data.rerolls = RerollsPerDay;
                Data.dailyRewardClaimed = false;
                changed = true;
            }

            if (Unlocked(TaskPeriod.Weekly) && Data.weekDate != ProgressStore.Day(Monday(today)))
            {
                Data.weekDate = ProgressStore.Day(Monday(today));
                Data.weekly = Pick("week", WeeklyCount);
                Data.weeklyRewardClaimed = false;
                Data.weekHeroes.Clear();
                changed = true;
            }

            if (changed) _store.Save();
        }

        // ---------------------------------------------------------------- описание

        public ChallengeRow Row(TaskState task) => _tables.challenges.Find(r => Key(r) == task.key);

        public string Describe(TaskState task)
        {
            var row = Row(task);
            return $"{Texts[(int)Metric(row).Value]}: {row.needCount}";
        }

        public TaskMetric IconOf(TaskState task) => Metric(Row(task)).Value;

        public bool Done(TaskState task) => task.progress >= Row(task).needCount;

        public ChallengeRow CompletionReward(TaskPeriod period) =>
            _tables.challenges.Find(r => r.period == (period == TaskPeriod.Daily ? "day_reward" : "weekly_reward"));

        public int Experience(TaskPeriod period) =>
            Experience(period == TaskPeriod.Daily ? "daily_mission" : "weekly_mission");

        public bool RewardClaimed(TaskPeriod period) =>
            period == TaskPeriod.Daily ? Data.dailyRewardClaimed : Data.weeklyRewardClaimed;

        public bool CanClaimReward(TaskPeriod period)
        {
            var tasks = Tasks(period);
            return !RewardClaimed(period) && tasks.Count > 0 && tasks.All(t => t.claimed);
        }

        public bool HasClaimable(TaskPeriod period) =>
            Unlocked(period) && (CanClaimReward(period) || Tasks(period).Any(t => !t.claimed && Done(t)));

        // ---------------------------------------------------------------- действия

        public bool Claim(TaskPeriod period, TaskState task)
        {
            if (task.claimed || !Done(task)) return false;

            var row = Row(task);
            task.claimed = true;
            _store.Save();
            _rewards.Grant(row.rewardId, row.rewardAmount);
            _balance.AddExperience(Experience(period));
            return true;
        }

        public bool ClaimReward(TaskPeriod period)
        {
            if (!CanClaimReward(period)) return false;

            if (period == TaskPeriod.Daily) Data.dailyRewardClaimed = true;
            else Data.weeklyRewardClaimed = true;
            _store.Save();

            var reward = CompletionReward(period);
            _rewards.Grant(reward.rewardId, reward.rewardAmount);
            if (period == TaskPeriod.Daily) _balance.AddExperience(Experience("all_daily"));
            return true;
        }

        // замена невыполненного ежедневного задания
        public bool Reroll(TaskState task)
        {
            var index = Data.daily.IndexOf(task);
            if (index < 0 || Data.rerolls <= 0 || task.claimed || Done(task)) return false;

            var next = Pool("day").Where(r => Data.daily.All(t => Metric(Row(t)) != Metric(r)))
                .OrderBy(_ => _rng.Next()).FirstOrDefault();
            if (next == null) return false;

            Data.daily[index] = new TaskState { key = Key(next) };
            Data.rerolls--;
            _store.Save();
            return true;
        }

        // ---------------------------------------------------------------- прогресс

        public void Track(TaskMetric metric, int amount = 1)
        {
            if (amount <= 0) return;
            Apply(metric, task => task.progress + amount);
        }

        // конец боя: серия побед и разные герои считаются не суммой, а достигнутым значением
        public void TrackMatch(CharacterConfig hero, bool win, int trophies, int coins)
        {
            Refresh();
            Data.winStreak = win ? Data.winStreak + 1 : 0;
            if (!Data.weekHeroes.Contains(hero.id)) Data.weekHeroes.Add(hero.id);
            var streak = Data.winStreak;
            var heroes = Data.weekHeroes.Count;

            Track(TaskMetric.Matches);
            if (win) Track(TaskMetric.Wins);
            Track(TaskMetric.Trophies, trophies);
            Track(TaskMetric.Coins, coins);
            if (hero.rarity == HeroRarity.Gold) Track(TaskMetric.GoldHero);
            Apply(TaskMetric.WinStreak, task => Math.Max(task.progress, streak));
            Apply(TaskMetric.Heroes, task => Math.Max(task.progress, heroes));
            _store.Save();
        }

        private void Apply(TaskMetric metric, Func<TaskState, int> progress)
        {
            Refresh();
            var changed = Apply(TaskPeriod.Daily, Data.daily, metric, progress);
            changed |= Apply(TaskPeriod.Weekly, Data.weekly, metric, progress);
            if (changed) _store.Save();
        }

        private bool Apply(TaskPeriod period, List<TaskState> tasks, TaskMetric metric, Func<TaskState, int> progress)
        {
            if (!Unlocked(period)) return false;

            var changed = false;
            foreach (var task in tasks)
            {
                var row = Row(task);
                if (row == null || Metric(row) != metric) continue;

                var value = Math.Min(row.needCount, progress(task));
                changed |= value != task.progress;
                task.progress = value;
            }

            return changed;
        }

        // ---------------------------------------------------------------- набор

        private List<TaskState> Pick(string period, int count) =>
            Pool(period).OrderBy(_ => _rng.Next()).GroupBy(Metric).Select(g => g.First()).Take(count)
                .Select(r => new TaskState { key = Key(r) }).ToList();

        // только то, что в этой игре можно выполнить
        private IEnumerable<ChallengeRow> Pool(string period) =>
            _tables.challenges.Where(r =>
            {
                if (r.period != period || _balance.Level < r.minLevel || _balance.Level > r.maxLevel) return false;

                var metric = Metric(r);
                if (metric == null) return false;
                if (metric == TaskMetric.Heroes) return _roster.All.Count(_roster.IsOwned) >= r.needCount;
                if (metric == TaskMetric.GoldHero)
                    return _roster.All.Any(h => h.rarity == HeroRarity.Gold && _roster.IsOwned(h));
                return true;
            });

        private static string Key(ChallengeRow row) => $"{row.period}:{row.type}:{row.needCount}";

        private static TaskMetric? Metric(ChallengeRow row) => row.type switch
        {
            "winMatches" => TaskMetric.Wins,
            "playMatches" => TaskMetric.Matches,
            "dealDamage" => TaskMetric.Damage,
            // в CSV тем же id записано задание match-3 про стрелки
            "spinTheWheel" => row.description.Contains("Wheel") ? TaskMetric.WheelSpins : (TaskMetric?)null,
            "useHeroBooster" => TaskMetric.Boosters,
            "usePerks" => TaskMetric.Perks,
            "earnTrophies" => TaskMetric.Trophies,
            "matchTiles" => TaskMetric.Symbols,
            "matchBlueTiles" => TaskMetric.OwnChips,
            "matchColorTiles" => TaskMetric.Chips,
            "createBombs" => TaskMetric.Triples,
            "createSpecials" => TaskMetric.Triples,
            "perfectMatches" => TaskMetric.Mixes,
            "chainReactions" => TaskMetric.WinningSpins,
            "criticalHits" => TaskMetric.Crits,
            "winStreak" => TaskMetric.WinStreak,
            "earnCoins" => TaskMetric.Coins,
            "useDifferentHeroes" => TaskMetric.Heroes,
            "useGoldHero" => TaskMetric.GoldHero,
            _ => null
        };

        private int Experience(string type) => _tables.experience.Find(e => e.type == type)?.value ?? 0;

        private static DateTime Monday(DateTime day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }
}
