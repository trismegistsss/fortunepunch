using System;
using System.Collections.Generic;
using com.FortunePunch.Core;

namespace com.FortunePunch.Achievements
{
    [Serializable]
    public sealed class CharacterStatistics
    {
        public string id;
        public int battles;
        public int wins;
        public int bestDamage;
    }

    [Serializable]
    public sealed class AchievementData
    {
        public int battles;
        public int wins;
        public int bestDamage;
        public int coinsCollected;
        public int spins;
        public bool specialComboSeen;
        public int unlockedCharacters;
        public List<CharacterStatistics> characters = new();
        public List<string> unlocked = new();
    }

    public struct AchievementUnlockedSignal
    {
        public AchievementConfig Achievement;
    }

    // Копит статистику и открывает достижения. Игра сообщает о событиях методами Report*.
    public sealed class AchievementService : IInitializable
    {
        private const string SaveKey = "achievements";

        private readonly AchievementDatabase _database;
        private readonly ISaveStorage _storage;
        private readonly EventBus _bus;
        private AchievementData _data;

        public AchievementService(AchievementDatabase database, ISaveStorage storage, EventBus bus)
        {
            _database = database;
            _storage = storage;
            _bus = bus;
        }

        public void Initialize() => _data = _storage.Load<AchievementData>(SaveKey) ?? new AchievementData();

        public bool IsUnlocked(string id) => _data.unlocked.Contains(id);

        public int Progress(AchievementConfig achievement) =>
            Math.Min(Value(achievement), achievement.threshold);

        public void ReportBattle(string characterId, bool win, int damage, int coins)
        {
            var character = Statistics(characterId);
            _data.battles++;
            character.battles++;
            if (win)
            {
                _data.wins++;
                character.wins++;
            }

            _data.bestDamage = Math.Max(_data.bestDamage, damage);
            character.bestDamage = Math.Max(character.bestDamage, damage);
            _data.coinsCollected += Math.Max(0, coins);
            Check();
        }

        public void ReportSpin(bool specialCombo)
        {
            _data.spins++;
            _data.specialComboSeen |= specialCombo;
            Check();
        }

        public void ReportUnlockedCharacters(int count)
        {
            _data.unlockedCharacters = Math.Max(_data.unlockedCharacters, count);
            Check();
        }

        private CharacterStatistics Statistics(string id)
        {
            var found = _data.characters.Find(c => c.id == id);
            if (found != null) return found;

            found = new CharacterStatistics { id = id };
            _data.characters.Add(found);
            return found;
        }

        private int Value(AchievementConfig a)
        {
            var character = a.character != null ? _data.characters.Find(c => c.id == a.character.id) : null;
            return a.metric switch
            {
                AchievementMetric.CharacterBattles => character?.battles ?? 0,
                AchievementMetric.CharacterWins => character?.wins ?? 0,
                AchievementMetric.CharacterBestDamage => character?.bestDamage ?? 0,
                AchievementMetric.TotalBattles => _data.battles,
                AchievementMetric.TotalWins => _data.wins,
                AchievementMetric.BestDamageInBattle => _data.bestDamage,
                AchievementMetric.CoinsCollected => _data.coinsCollected,
                AchievementMetric.TotalSpins => _data.spins,
                AchievementMetric.SpecialComboSeen => _data.specialComboSeen ? 1 : 0,
                AchievementMetric.UnlockedCharacters => _data.unlockedCharacters,
                _ => 0
            };
        }

        private void Check()
        {
            var unlocked = new List<AchievementConfig>();
            foreach (var a in _database.achievements)
            {
                if (IsUnlocked(a.id) || Value(a) < a.threshold) continue;
                _data.unlocked.Add(a.id);
                unlocked.Add(a);
            }

            _storage.Save(SaveKey, _data);
            foreach (var a in unlocked) _bus.Fire(new AchievementUnlockedSignal { Achievement = a });
        }
    }
}
