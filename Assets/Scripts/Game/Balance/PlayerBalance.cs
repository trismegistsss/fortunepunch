using System;
using com.FortunePunch.Core;

namespace com.FortunePunch.Balance
{
    // Валюты, энергия и уровень игрока. Любое изменение сохраняется и объявляется через EventBus.
    public sealed class PlayerBalance : IInitializable, ITickable
    {
        private const string SaveKey = "balance";

        private readonly BalanceConfig _config;
        private readonly ISaveStorage _storage;
        private readonly EventBus _bus;
        private readonly Func<DateTime> _utcNow;
        private BalanceData _data;

        public PlayerBalance(BalanceConfig config, ISaveStorage storage, EventBus bus, Func<DateTime> utcNow = null)
        {
            _config = config;
            _storage = storage;
            _bus = bus;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public int Coins => _data.coins;
        public int Energy => _data.energy;
        public int MaxEnergy => _config.maxEnergy;
        public int Level => _data.level;
        public int Cups => _data.cups;
        public int Experience => _data.experience;
        public int ExperienceToNextLevel => Level >= _config.MaxLevel ? 0 : _config.experienceToNextLevel[Level - 1];

        public TimeSpan TimeToNextEnergy
        {
            get
            {
                if (_data.energy >= _config.maxEnergy) return TimeSpan.Zero;
                var next = _data.energyStampTicks + TimeSpan.TicksPerSecond * _config.secondsPerEnergy;
                return TimeSpan.FromTicks(Math.Max(0, next - _utcNow().Ticks));
            }
        }

        public void Initialize()
        {
            _data = _storage.Load<BalanceData>(SaveKey);
            if (_data == null)
            {
                _data = new BalanceData
                {
                    coins = _config.startCoins,
                    energy = _config.maxEnergy,
                    energyStampTicks = _utcNow().Ticks
                };
                Commit();
            }

            Tick();
        }

        public void Tick()
        {
            var before = _data.energy;
            EnergyRecovery.Apply(ref _data.energy, ref _data.energyStampTicks,
                _config.maxEnergy, _config.secondsPerEnergy, _utcNow());
            if (_data.energy != before) Commit();
        }

        public void AddCups(int amount)
        {
            _data.cups = Math.Max(0, _data.cups + amount);
            Commit();
        }

        // раз в календарные сутки (UTC); возвращает выданное
        public int ClaimDailyCoins()
        {
            var today = _utcNow().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (_config.dailyCoins <= 0 || string.CompareOrdinal(today, _data.dailyCoinsDay) <= 0) return 0;
            _data.dailyCoinsDay = today;
            Add(CurrencyType.Coins, _config.dailyCoins);
            return _config.dailyCoins;
        }

        public int Get(CurrencyType type) => _data.coins;

        public void Add(CurrencyType type, int amount)
        {
            if (amount <= 0) return;
            Set(type, (int)Math.Min(int.MaxValue, (long)Get(type) + amount));
        }

        public bool TrySpend(CurrencyType type, int amount)
        {
            if (amount < 0 || Get(type) < amount) return false;
            Set(type, Get(type) - amount);
            return true;
        }

        // overflow: бонусная энергия может превышать максимум
        public void AddEnergy(int amount, bool overflow = false)
        {
            if (amount <= 0) return;
            Tick();
            var next = _data.energy + amount;
            _data.energy = overflow ? next : Math.Max(_data.energy, Math.Min(next, _config.maxEnergy));
            Commit();
        }

        public bool TrySpendEnergy(int amount)
        {
            Tick();
            if (amount < 0 || _data.energy < amount) return false;
            // отсчёт восстановления начинается с момента, когда запас стал неполным
            if (_data.energy >= _config.maxEnergy) _data.energyStampTicks = _utcNow().Ticks;
            _data.energy -= amount;
            Commit();
            return true;
        }

        public void AddExperience(int amount)
        {
            if (amount <= 0 || Level >= _config.MaxLevel) return;

            _data.experience += amount;
            var reached = 0;
            while (Level < _config.MaxLevel && _data.experience >= ExperienceToNextLevel)
            {
                _data.experience -= ExperienceToNextLevel;
                _data.level++;
                reached++;
            }

            if (Level >= _config.MaxLevel) _data.experience = 0;
            Commit();
            for (var i = reached - 1; i >= 0; i--) _bus.Fire(new PlayerLevelUpSignal { Level = Level - i });
        }

        private void Set(CurrencyType type, int value)
        {
            _data.coins = value;
            Commit();
        }

        private void Commit()
        {
            _storage.Save(SaveKey, _data);
            _bus.Fire(new BalanceChangedSignal());
        }
    }
}
