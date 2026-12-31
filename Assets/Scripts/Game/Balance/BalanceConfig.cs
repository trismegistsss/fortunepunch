using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Balance
{
    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "FortunePunch/Balance Config")]
    public sealed class BalanceConfig : ScriptableObject
    {
        [Header("Стартовые значения")]
        [Min(0)] public int startCoins = 500;
        [Min(0)] public int startGems = 20;

        [Header("Энергия")]
        [Min(1)] public int maxEnergy = 30;
        [Tooltip("Секунд на восстановление одной единицы")]
        [Min(1)] public int secondsPerEnergy = 300;

        [Header("Уровни игрока")]
        [Tooltip("Опыт для перехода с уровня N на N+1 (элемент 0 = с 1-го на 2-й)")]
        public List<int> experienceToNextLevel = new() { 100, 200, 350, 550, 800, 1100, 1450, 1850, 2300 };

        public int MaxLevel => experienceToNextLevel.Count + 1;
    }
}
