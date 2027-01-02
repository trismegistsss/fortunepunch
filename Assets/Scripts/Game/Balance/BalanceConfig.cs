using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Balance
{
    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "FortunePunch/Balance Config")]
    public sealed class BalanceConfig : ScriptableObject
    {
        [Header("Стартовые значения")]
        [Tooltip("Берётся из Player.csv при импорте таблиц")]
        [Min(0)] public int startCoins = 1000;
        [Tooltip("Берётся из Player.csv при импорте таблиц")]
        [Min(0)] public int startGems = 1000;

        [Header("Бесплатные кристаллы")]
        [Tooltip("Раз в сутки при входе в меню")]
        [Min(0)] public int dailyGems = 300;
        [Tooltip("За просмотр рекламы с наградой")]
        [Min(0)] public int rewardedGems = 200;

        [Header("Обмен монет на кристаллы")]
        public List<GemExchange> exchange = new()
        {
            new GemExchange { coins = 500, gems = 100 },
            new GemExchange { coins = 2000, gems = 450 },
            new GemExchange { coins = 5000, gems = 1200 }
        };
        [Min(0)] public int exchangesPerDay = 3;

        [Header("Лечение героя за кристаллы")]
        [Tooltip("По редкости: бронза, серебро, золото, алмаз, легенда")]
        public int[] recoveryPrice = { 100, 200, 350, 500, 750 };

        [Header("Уровни игрока")]
        [Tooltip("Опыт для перехода с уровня N на N+1 (элемент 0 = с 1-го на 2-й)")]
        public List<int> experienceToNextLevel = new() { 100, 200, 350, 550, 800, 1100, 1450, 1850, 2300 };

        public int MaxLevel => experienceToNextLevel.Count + 1;
    }

    [System.Serializable]
    public struct GemExchange
    {
        public int coins;
        public int gems;
    }
}
