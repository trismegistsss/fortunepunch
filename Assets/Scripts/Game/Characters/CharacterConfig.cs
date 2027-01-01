using System;
using System.Collections.Generic;
using com.FortunePunch.Balance;
using com.FortunePunch.Slot;
using UnityEngine;

namespace com.FortunePunch.Characters
{
    [Serializable]
    public struct CharacterStats
    {
        [Min(1)] public int hp;
        [Min(0)] public int attack;
        [Min(0)] public int armor;
        [Range(0f, 100f)] public float critChance;
    }

    // Переход на следующий уровень: что требуется и какие параметры станут.
    [Serializable]
    public struct CharacterUpgrade
    {
        [Min(2)] public int level;
        [Min(0)] public int needExperience;
        [Min(0)] public int needCoins;
        public CharacterStats stats;
    }

    public enum HeroRarity { Bronze, Silver, Gold, Diamond, Legend }

    [CreateAssetMenu(fileName = "Character", menuName = "FortunePunch/Characters/Character")]
    public sealed class CharacterConfig : ScriptableObject
    {
        [Header("Описание")]
        public string id;
        public string displayName;
        public HeroRarity rarity;
        [Tooltip("Цвет героя: фишка, которая усиливает удар и копит фриспин")]
        public SlotSymbolConfig chip;

        [Header("Графика")]
        public Sprite icon;
        public Sprite image;
        public Sprite card;
        public RuntimeAnimatorController animator;

        [Header("Фоны персонажа")]
        [Tooltip("Книжная диорама персонажа на главном экране")]
        public Sprite mainBackground;
        [Tooltip("Площадка персонажа для сцены Battle")]
        public Sprite battleBackground;

        [Header("Открытие")]
        public bool unlockedByDefault;
        [Tooltip("С какого уровня игрока героя можно купить")]
        [Min(1)] public int unlockLevel = 1;
        public CurrencyType unlockCurrency;
        [Min(0)] public int unlockPrice;

        [Header("Параметры и прокачка")]
        public CharacterStats defaultStats;
        public List<CharacterUpgrade> upgrades = new();

        public int MaxLevel => upgrades.Count + 1;

        public CharacterStats GetStats(int level) =>
            level <= 1 || upgrades.Count == 0
                ? defaultStats
                : upgrades[Mathf.Min(level, MaxLevel) - 2].stats;

        public bool TryGetUpgrade(int currentLevel, out CharacterUpgrade upgrade)
        {
            var index = Mathf.Max(currentLevel, 1) - 1;
            upgrade = index < upgrades.Count ? upgrades[index] : default;
            return index < upgrades.Count;
        }
    }
}
