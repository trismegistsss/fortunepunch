using System;
using System.Collections.Generic;
using System.Globalization;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using com.FortunePunch.Data;
using UnityEngine;

namespace com.FortunePunch.Wheel
{
    // Колесо фортуны: бесплатно раз в сутки, потом по билетам, потом за кристаллы. Призы и шансы - из таблицы.
    public sealed class WheelService : IInitializable
    {
        private const string SaveKey = "wheel";
        private const string PurchaseId = "fortuneWheel";

        // порядок на диске: соседние сектора - разные виды призов
        private static readonly int[] Layout = { 0, 3, 7, 1, 4, 10, 2, 8, 5, 11, 9, 6 };

        private readonly GameTables _tables;
        private readonly PlayerBalance _balance;
        private readonly ISaveStorage _storage;
        private readonly Func<float> _random;
        private readonly Func<DateTime> _utcNow;
        private readonly List<WheelSector> _sectors = new();
        private WheelData _data;

        public WheelService(GameTables tables, PlayerBalance balance, ISaveStorage storage,
            Func<float> random01 = null, Func<DateTime> utcNow = null)
        {
            _tables = tables;
            _balance = balance;
            _storage = storage;
            _random = random01 ?? (() => UnityEngine.Random.value);
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public IReadOnlyList<WheelSector> Sectors => _sectors;    // в порядке на диске, по часовой стрелке
        public int Tickets => _data.tickets;
        public bool FreeAvailable => string.CompareOrdinal(Today, _data.freeDay) > 0;
        public bool HasFreeSpins => FreeAvailable || _data.tickets > 0;
        public int Price => _tables.shop.Find(e => e.id == PurchaseId).needGems;
        public bool CanSpin => HasFreeSpins || _balance.Gems >= Price;
        public TimeSpan UntilFree => FreeAvailable ? TimeSpan.Zero : _utcNow().Date.AddDays(1) - _utcNow();

        private string Today => _utcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public void Initialize()
        {
            var table = _tables.wheel;
            for (var i = 0; i < table.Count; i++)
                _sectors.Add(table[table.Count == Layout.Length ? Layout[i] : i]);

            _data = _storage.Load<WheelData>(SaveKey) ?? new WheelData();
            Claim();    // игру закрыли во время вращения - приз не пропадает
        }

        public void AddTickets(int amount)
        {
            if (amount <= 0) return;
            _data.tickets += amount;
            Save();
        }

        // списывает вращение и выбирает приз; выдаёт его Claim после анимации
        public bool TrySpin(out int sector)
        {
            Claim();
            sector = -1;
            if (FreeAvailable) _data.freeDay = Today;
            else if (_data.tickets > 0) _data.tickets--;
            else if (!_balance.TrySpend(CurrencyType.Gems, Price)) return false;

            sector = Roll();
            _data.pending = _tables.wheel.IndexOf(_sectors[sector]);
            Save();
            return true;
        }

        public void Claim()
        {
            var index = _data.pending;
            if (index < 0) return;

            _data.pending = -1;
            Save();
            if (index < _tables.wheel.Count) Grant(_tables.wheel[index]);
        }

        private int Roll()
        {
            var total = 0;
            foreach (var sector in _sectors) total += sector.probability;

            var roll = _random() * total;
            for (var i = 0; i < _sectors.Count; i++)
            {
                roll -= _sectors[i].probability;
                if (roll < 0f) return i;
            }

            return _sectors.Count - 1;
        }

        private void Grant(WheelSector prize)
        {
            if (prize.itemId.StartsWith("coin")) _balance.Add(CurrencyType.Coins, prize.amount);
            else if (prize.itemId.StartsWith("gem")) _balance.Add(CurrencyType.Gems, prize.amount);
            else if (prize.itemId == "potionRecovery") _balance.AddPotions(prize.amount);
            else if (PerkRarity(prize.itemId) >= 0) _balance.AddPerkCards(PerkRarity(prize.itemId), prize.amount);
            else Debug.LogWarning($"[Wheel] неизвестный приз: {prize.itemId}");
        }

        // 0 обычный .. 3 легендарный; -1 - это не перк
        public static int PerkRarity(string itemId) => itemId switch
        {
            "powerCommon" => 0,
            "powerRare" => 1,
            "powerEpic" => 2,
            "powerLegendary" => 3,
            _ => -1
        };

        private void Save() => _storage.Save(SaveKey, _data);
    }
}
