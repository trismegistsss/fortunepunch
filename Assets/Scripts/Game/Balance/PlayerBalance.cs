using System;
using com.FortunePunch.Core;

namespace com.FortunePunch.Balance
{
    // Монеты, кристаллы и уровень игрока. Любое изменение сохраняется и объявляется через EventBus.
    public sealed class PlayerBalance : IInitializable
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
        public int Gems => _data.gems;
        public int Level => _data.level;
        public int Potions => _data.potions;
        public int Cups => _data.cups;
        public int Experience => _data.experience;
        public int ExperienceToNextLevel => Level >= _config.MaxLevel ? 0 : _config.experienceToNextLevel[Level - 1];

        public int ExchangesLeft =>
            Math.Max(0, _config.exchangesPerDay - (_data.exchangeDay == Today ? _data.exchangesUsed : 0));

        private string Today => _utcNow().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        public void Initialize()
        {
            var saved = _storage.Load<BalanceData>(SaveKey);
            _data = saved ?? new BalanceData { coins = _config.startCoins };
            if (_data.gemsGranted) return;

            _data.gems = _config.startGems;
            _data.gemsGranted = true;
            Commit();
        }

        public void AddPotions(int amount)
        {
            if (amount <= 0) return;
            _data.potions += amount;
            Commit();
        }

        public bool TryUsePotion()
        {
            if (_data.potions <= 0) return false;
            _data.potions--;
            Commit();
            return true;
        }

        public int PerkCards(int rarity) => rarity < _data.perkCards?.Length ? _data.perkCards[rarity] : 0;

        public void AddPerkCards(int rarity, int amount)
        {
            if (amount <= 0) return;
            if (_data.perkCards == null || _data.perkCards.Length < 4) Array.Resize(ref _data.perkCards, 4);
            _data.perkCards[rarity] += amount;
            Commit();
        }

        // забирает все карты редкости: их разбирает инвентарь перков
        public int TakePerkCards(int rarity)
        {
            var count = PerkCards(rarity);
            if (count == 0) return 0;
            _data.perkCards[rarity] = 0;
            Commit();
            return count;
        }

        public void AddCups(int amount)
        {
            _data.cups = Math.Max(0, _data.cups + amount);
            Commit();
        }

        // раз в календарные сутки (UTC); возвращает выданное
        public int ClaimDailyGems()
        {
            var today = Today;
            if (_config.dailyGems <= 0 || string.CompareOrdinal(today, _data.dailyGemsDay) <= 0) return 0;
            _data.dailyGemsDay = today;
            Add(CurrencyType.Gems, _config.dailyGems);
            return _config.dailyGems;
        }

        // монеты в кристаллы, не чаще exchangesPerDay раз в сутки; обратного обмена нет
        public bool TryExchange(GemExchange offer)
        {
            if (ExchangesLeft == 0 || offer.coins <= 0 || _data.coins < offer.coins) return false;

            var today = Today;
            if (_data.exchangeDay != today) _data.exchangesUsed = 0;
            _data.exchangeDay = today;
            _data.exchangesUsed++;
            _data.coins -= offer.coins;
            _data.gems += offer.gems;
            Commit();
            return true;
        }

        public int Get(CurrencyType type) => type == CurrencyType.Gems ? _data.gems : _data.coins;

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
            if (type == CurrencyType.Gems) _data.gems = value;
            else _data.coins = value;
            Commit();
        }

        private void Commit()
        {
            _storage.Save(SaveKey, _data);
            _bus.Fire(new BalanceChangedSignal());
        }
    }
}
