using System;
using System.Collections.Generic;
using com.FortunePunch.Balance;
using com.FortunePunch.Battle;
using com.FortunePunch.Core;
using com.FortunePunch.Data;

namespace com.FortunePunch.Skills
{
    // Купленные перки, два выбранных на бой и усилитель каждого героя.
    public sealed class SkillInventory : IInitializable
    {
        private const string SaveKey = "skills";
        public const int SelectedLimit = 2;
        public static readonly string[] Free = { SkillRules.Hammer, SkillRules.Shuffle };

        [Serializable]
        private sealed class Entry
        {
            public string id;
            public int count;
        }

        [Serializable]
        private sealed class Pick
        {
            public string hero;
            public string booster;
        }

        [Serializable]
        private sealed class Data
        {
            public List<Entry> perks = new();
            public List<string> selected = new();
            public List<Pick> boosters = new();
        }

        private readonly SkillCatalog _catalog;
        private readonly GameTables _tables;
        private readonly PlayerBalance _balance;
        private readonly ISaveStorage _storage;
        private readonly Func<int, int> _random;
        private Data _data;

        public SkillInventory(SkillCatalog catalog, GameTables tables, PlayerBalance balance, ISaveStorage storage,
            Func<int, int> random = null)
        {
            _catalog = catalog;
            _tables = tables;
            _balance = balance;
            _storage = storage;
            _random = random ?? (count => UnityEngine.Random.Range(0, count));
        }

        public SkillCatalog Catalog => _catalog;
        public IReadOnlyList<string> Selected => _data.selected;

        public void Initialize()
        {
            _data = _storage.Load<Data>(SaveKey) ?? new Data();
            OpenCards();
        }

        public static bool IsFree(string perk) => Array.IndexOf(Free, perk) >= 0;

        public int Count(string perk) => _data.perks.Find(e => e.id == perk)?.count ?? 0;

        private string Rarity(string perk) => _tables.perks.Find(p => p.id == perk).rarity;

        public int Price(string perk) => _tables.perkPrices.Find(p => p.rarity == Rarity(perk)).needGems;

        // номер лиги в трофейной дороге, с которой перк можно купить и взять в бой
        public int RequiredLeague(string perk) => Rarity(perk) switch { "rare" => 2, "epic" => 4, _ => 0 };

        public bool IsOpen(string perk) => BattleLogic.League(_tables, _balance.Cups) >= RequiredLeague(perk);

        public bool TryBuy(string perk)
        {
            if (!IsOpen(perk) || !_balance.TrySpend(CurrencyType.Gems, Price(perk))) return false;
            Add(perk, 1);
            Save();
            return true;
        }

        // выбрать или снять; третий выбор вытесняет самый ранний
        public void Toggle(string perk)
        {
            if (!_data.selected.Remove(perk))
            {
                if (IsFree(perk) || Count(perk) <= 0) return;
                _data.selected.Add(perk);
                if (_data.selected.Count > SelectedLimit) _data.selected.RemoveAt(0);
            }

            Save();
        }

        // что берётся в бой: два бесплатных и выбранные, которые есть в наличии и открыты
        public List<string> Loadout()
        {
            var result = new List<string>(Free);
            foreach (var perk in _data.selected)
                if (Count(perk) > 0 && IsOpen(perk)) result.Add(perk);
            return result;
        }

        public void Consume(string perk)
        {
            if (IsFree(perk)) return;
            var entry = _data.perks.Find(e => e.id == perk);
            if (entry == null || entry.count <= 0) return;

            entry.count--;
            if (entry.count == 0) _data.selected.Remove(perk);
            Save();
        }

        public string Booster(string heroId, int heroLevel)
        {
            var chosen = _data.boosters.Find(p => p.hero == heroId)?.booster;
            var list = _catalog.BoostersOf(heroId);
            var index = Array.IndexOf(list, chosen);
            return index >= 0 && heroLevel >= SkillCatalog.BoosterLevels[index]
                ? chosen : _catalog.DefaultBooster(heroId, heroLevel);
        }

        public void ChooseBooster(string heroId, string booster)
        {
            var pick = _data.boosters.Find(p => p.hero == heroId);
            if (pick == null) _data.boosters.Add(pick = new Pick { hero = heroId });
            pick.booster = booster;
            Save();
        }

        // карты перков с колеса превращаются в случайный перк той же редкости;
        // легендарных перков в наборе нет - такая карта даёт два эпических
        public void OpenCards()
        {
            string[] rarities = { "common", "rare", "epic", "epic" };
            var changed = false;
            for (var i = 0; i < rarities.Length; i++)
            {
                var cards = _balance.TakePerkCards(i) * (i == 3 ? 2 : 1);
                var pool = _catalog.perks.FindAll(s => !IsFree(s.id) && Rarity(s.id) == rarities[i]);
                for (var c = 0; c < cards && pool.Count > 0; c++)
                {
                    Add(pool[_random(pool.Count)].id, 1);
                    changed = true;
                }
            }

            if (changed) Save();
        }

        private void Add(string perk, int amount)
        {
            var entry = _data.perks.Find(e => e.id == perk);
            if (entry == null) _data.perks.Add(entry = new Entry { id = perk });
            entry.count += amount;
        }

        private void Save() => _storage.Save(SaveKey, _data);
    }
}
