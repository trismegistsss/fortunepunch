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
        [Min(1)] public int defaultBet = 100;
        [Min(1)] public int betStep = 10;
        public int[] botBets = { 10, 50, 100 };

        [Header("Урон")]
        public float damageCoefficient = 4f;
        public float critMultiplier = 1.5f;
        public float ownChipBonus = 1.2f;

        [Header("Ход")]
        [Min(1)] public float turnSeconds = 10f;
        [Tooltip("Сколько символов своего цвета даёт фриспин")]
        [Min(1)] public int freeSpinCharges = 2;

        [Header("Раунды по уровню игрока")]
        public int[] roundsFromLevel = { 1, 4, 7 };
        public int[] rounds = { 3, 4, 5 };

        [Header("Награды")]
        public BattleReward victory = new() { coins = 50, playerExperience = 20, heroExperience = 20, cups = 30 };
        public BattleReward defeat = new() { coins = 15, playerExperience = 8, heroExperience = 8, cups = -20 };
        public BattleReward draw = new() { coins = 15, playerExperience = 8, heroExperience = 8, cups = 0 };

        public int Rounds(int playerLevel)
        {
            var result = rounds[0];
            for (var i = 0; i < rounds.Length; i++)
                if (playerLevel >= roundsFromLevel[i]) result = rounds[i];
            return result;
        }
    }

    [System.Serializable]
    public struct BattleReward
    {
        public int coins;
        public int playerExperience;
        public int heroExperience;
        public int cups;
    }
}
