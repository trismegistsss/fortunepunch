using com.FortunePunch.Data;
using UnityEngine;

namespace com.FortunePunch.Battle
{
    // Числа боя (DOCK/battle.md).
    [CreateAssetMenu(fileName = "BattleConfig", menuName = "FortunePunch/Battle Config")]
    public sealed class BattleConfig : ScriptableObject
    {
        [Header("Ставка")]
        [Min(1)] public int minBet = 10;
        [Min(1)] public int maxBet = 100;
        [Min(1)] public int defaultBet = 50;
        [Min(1)] public int betStep = 10;
        public int[] botBets = { 10, 50, 100 };

        [Header("Урон")]
        [Tooltip("Коэффициент урона, когда в ходу 2 вращения")]
        public float damageTwoSpins = 1f;
        [Tooltip("Коэффициент урона, когда в ходу 3 вращения")]
        public float damageThreeSpins = 0.65f;
        public float critMultiplier = 1.5f;
        public float ownChipBonus = 1.2f;

        [Header("Ход")]
        [Tooltip("Один таймер на весь ход; не потраченные вращения сгорают")]
        [Min(1)] public float turnSeconds = 60f;
        [Tooltip("Сколько зарядов усилителя даёт фишка своего цвета на линии")]
        [Min(1)] public int chargePerChip = 2;
        [Tooltip("Сколько ждать переспина молотом или перемешиванием после остановки")]
        [Min(0)] public float rerollSeconds = 3f;

        [Header("Таблицы (раунды, вращения, трофеи, восстановление)")]
        public GameTables tables;

        [Header("Награды")]
        public BattleReward victory = new() { gems = 50, coins = 50, playerExperience = 25, heroExperience = 25 };
        public BattleReward defeat = new() { gems = 20, coins = 15, playerExperience = 10, heroExperience = 10 };
        public BattleReward draw = new() { gems = 20, coins = 15, playerExperience = 10, heroExperience = 10 };

        // раунды и вращения по уровню игрока (Battles.csv, строки по возрастанию уровня)
        public BattleRule Rule(int playerLevel)
        {
            var result = tables.battles[0];
            foreach (var rule in tables.battles)
                if (playerLevel >= rule.level) result = rule;
            return result;
        }

        // на входе должно хватать на минимальную ставку в каждом своём вращении
        public int EntryGems(int playerLevel)
        {
            var rule = Rule(playerLevel);
            return minBet * rule.rounds * rule.spins;
        }

        public float DamageCoefficient(int spinsPerTurn) => spinsPerTurn <= 2 ? damageTwoSpins : damageThreeSpins;

        // не даёт потратить то, что понадобится на минимальные ставки в оставшихся вращениях (считая это)
        public int MaxBet(int gems, int spinsLeft)
        {
            var spare = gems - minBet * Mathf.Max(0, spinsLeft - 1);
            return Mathf.Max(minBet, Mathf.Min(maxBet, spare / betStep * betStep));
        }
    }

    [System.Serializable]
    public struct BattleReward
    {
        public int gems;
        public int coins;
        public int playerExperience;
        public int heroExperience;
        public int heroCards;      // карты героя, которым играли: пока единственный источник до сундуков
    }
}
