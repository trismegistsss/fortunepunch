using System;
using System.Collections.Generic;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;

namespace com.FortunePunch.Characters
{
    public struct HeroesChangedSignal { }

    public enum HeroState
    {
        Owned,        // открыт
        Available,    // хватает уровня и денег - можно купить
        Locked        // пока недоступен
    }

    // Какие герои открыты, их уровни и опыт. Покупка и прокачка идут через PlayerBalance.
    public sealed class HeroRoster : IInitializable
    {
        private const string SaveKey = "heroes";

        [Serializable]
        private sealed class Hero
        {
            public string id;
            public int level = 1;
            public int experience;    // опыт на текущем уровне
            public long restUntil;    // UTC ticks, до которых герой восстанавливается
        }

        [Serializable]
        private sealed class Data
        {
            public List<Hero> owned = new();
            public string selected;
            public string arena;      // герой, чья арена выбрана для боя
            public string defeatDay;  // день последнего поражения (UTC)
        }

        private readonly CharacterDatabase _database;
        private readonly PlayerBalance _balance;
        private readonly ISaveStorage _storage;
        private readonly EventBus _bus;
        private readonly Func<DateTime> _utcNow;
        private Data _data;

        public HeroRoster(CharacterDatabase database, PlayerBalance balance, ISaveStorage storage, EventBus bus, Func<DateTime> utcNow = null)
        {
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _database = database;
            _balance = balance;
            _storage = storage;
            _bus = bus;
        }

        public IReadOnlyList<CharacterConfig> All => _database.characters;

        public void Initialize() => _data = _storage.Load<Data>(SaveKey) ?? new Data();

        public bool IsOwned(CharacterConfig config) => config.unlockedByDefault || Find(config.id) != null;

        // выбранный герой; пока выбор не сделан - первый из открытых с начала
        public CharacterConfig Selected =>
            _database.characters.Find(c => c.id == _data.selected && IsOwned(c))
            ?? _database.characters.Find(IsOwned);

        public bool Select(CharacterConfig config)
        {
            if (!IsOwned(config) || Selected == config) return false;
            _data.selected = config.id;
            Commit();
            return true;
        }

        // арена боя: выбранная из открытых героев; пока выбор не сделан - арена текущего героя
        public CharacterConfig Arena =>
            _database.characters.Find(c => c.id == _data.arena && IsOwned(c)) ?? Selected;

        public int ArenaCount => _database.characters.FindAll(HasArena).Count;

        // step: +1 следующая арена, -1 предыдущая; по кругу среди открытых героев
        public void ChangeArena(int step)
        {
            var arenas = _database.characters.FindAll(HasArena);
            if (arenas.Count == 0) return;
            var index = Math.Max(0, arenas.IndexOf(Arena));
            _data.arena = arenas[((index + step) % arenas.Count + arenas.Count) % arenas.Count].id;
            Commit();
        }

        private bool HasArena(CharacterConfig config) => config.battleBackground != null && IsOwned(config);

        public int Level(CharacterConfig config) => Find(config.id)?.level ?? 1;

        public int Experience(CharacterConfig config) => Find(config.id)?.experience ?? 0;

        // Ранг внутри редкости растёт с уровнем: III -> II -> I (уровни героя делятся на три равные части)
        public int Rank(CharacterConfig config) =>
            3 - Math.Min(2, (Level(config) - 1) * 3 / config.MaxLevel);

        public HeroState State(CharacterConfig config)
        {
            if (IsOwned(config)) return HeroState.Owned;
            return _balance.Level >= config.unlockLevel && _balance.Get(config.unlockCurrency) >= config.unlockPrice
                ? HeroState.Available
                : HeroState.Locked;
        }

        public bool TryBuy(CharacterConfig config)
        {
            if (State(config) != HeroState.Available) return false;

            // сначала записываем героя: списание объявит об изменении, и подписчики должны видеть его открытым
            var hero = new Hero { id = config.id };
            _data.owned.Add(hero);
            if (!_balance.TrySpend(config.unlockCurrency, config.unlockPrice))
            {
                _data.owned.Remove(hero);
                return false;
            }

            Commit();
            return true;
        }

        public bool CanUpgrade(CharacterConfig config) =>
            IsOwned(config) && config.TryGetUpgrade(Level(config), out var next)
            && Experience(config) >= next.needExperience && _balance.Coins >= next.needCoins;

        public bool TryUpgrade(CharacterConfig config)
        {
            if (!CanUpgrade(config)) return false;

            config.TryGetUpgrade(Level(config), out var next);
            var hero = Own(config);
            hero.level++;
            hero.experience -= next.needExperience;
            _balance.TrySpend(CurrencyType.Coins, next.needCoins);
            Commit();
            return true;
        }

        // опыт героя начисляется за бои
        public void AddExperience(CharacterConfig config, int amount)
        {
            if (amount <= 0 || !IsOwned(config)) return;
            Own(config).experience += amount;
            Commit();
        }

        public TimeSpan RecoveryLeft(CharacterConfig config)
        {
            var until = Find(config.id)?.restUntil ?? 0;
            return TimeSpan.FromTicks(Math.Max(0, until - _utcNow().Ticks));
        }

        // после поражения; первое поражение за день - отдых вдвое короче
        public TimeSpan StartRecovery(CharacterConfig config, int seconds)
        {
            var now = _utcNow();
            var today = now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var rest = TimeSpan.FromSeconds(_data.defeatDay == today ? seconds : seconds / 2);
            _data.defeatDay = today;
            Own(config).restUntil = (now + rest).Ticks;
            Commit();
            return rest;
        }

        public void EndRecovery(CharacterConfig config)
        {
            var hero = Find(config.id);
            if (hero == null) return;
            hero.restUntil = 0;
            Commit();
        }

        private Hero Find(string id) => _data.owned.Find(h => h.id == id);

        // у открытых с самого начала героев записи ещё нет
        private Hero Own(CharacterConfig config)
        {
            var hero = Find(config.id);
            if (hero == null) _data.owned.Add(hero = new Hero { id = config.id });
            return hero;
        }

        private void Commit()
        {
            _storage.Save(SaveKey, _data);
            _bus.Fire(new HeroesChangedSignal());
        }
    }
}
