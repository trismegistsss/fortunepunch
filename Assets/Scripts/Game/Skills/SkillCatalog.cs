using System;
using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Skills
{
    // Названия и значки усилителей и перков, наборы усилителей по героям.
    // Заряд, редкость и цены берутся из GameTables. Собирается меню FortunePunch > Generate Skill Catalog.
    [CreateAssetMenu(fileName = "SkillCatalog", menuName = "FortunePunch/Skill Catalog")]
    public sealed class SkillCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Skill
        {
            public string id;
            public string title;
            public string hint;
            public Sprite icon;
        }

        [Serializable]
        public sealed class BoosterSet
        {
            public string[] heroes;
            public string[] boosters;   // открываются на 1, 50 и 100 уровне героя
        }

        public static readonly int[] BoosterLevels = { 1, 50, 100 };

        public List<Skill> boosters = new();
        public List<Skill> perks = new();
        public List<BoosterSet> sets = new();

        public Skill Booster(string id) => boosters.Find(s => s.id == id);
        public Skill Perk(string id) => perks.Find(s => s.id == id);

        public string[] BoostersOf(string heroId)
        {
            var set = sets.Find(s => Array.IndexOf(s.heroes, heroId) >= 0) ?? sets[0];
            return set.boosters;
        }

        // самый старший из открытых
        public string DefaultBooster(string heroId, int level)
        {
            var list = BoostersOf(heroId);
            var result = list[0];
            for (var i = 0; i < list.Length; i++)
                if (level >= BoosterLevels[i]) result = list[i];
            return result;
        }
    }
}
