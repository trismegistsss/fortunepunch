using System.Collections.Generic;
using com.FortunePunch.Characters;
using com.FortunePunch.Data;
using UnityEditor;
using UnityEngine;

namespace com.FortunePunch.EditorTools
{
    // 100 уровней героев из таблиц GameTables. У четырёх героев своя кривая PuzzleArena,
    // остальные берут кривую редкости: параметры растут во столько же раз от своей базы.
    public static class HeroLevelGenerator
    {
        private const string Database = "Assets/Configs/Characters/CharacterDatabase.asset";
        private const string Tables = "Assets/Configs/GameTables.asset";

        [MenuItem("FortunePunch/Generate Hero Levels")]
        public static void Generate()
        {
            var database = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(Database);
            var tables = AssetDatabase.LoadAssetAtPath<GameTables>(Tables);
            foreach (var hero in database.characters)
            {
                var id = CurveOf(hero);
                var curve = tables.heroCurves.Find(c => c.id == id).levels;
                var first = curve[0];
                var start = hero.defaultStats;
                hero.upgrades = new List<CharacterUpgrade>();
                for (var i = 1; i < curve.Count; i++)
                {
                    var row = curve[i];
                    hero.upgrades.Add(new CharacterUpgrade
                    {
                        level = row.level,
                        needExperience = row.needExperience,
                        needCoins = row.needCoins,
                        stats = new CharacterStats
                        {
                            hp = Scale(start.hp, row.hp, first.hp),
                            attack = Scale(start.attack, row.attack, first.attack),
                            armor = Scale(start.armor, row.armor, first.armor),
                            critChance = Mathf.Round(start.critChance * row.critChance / first.critChance * 10f) / 10f
                        }
                    });
                }

                EditorUtility.SetDirty(hero);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Heroes] Уровни героев обновлены");
        }

        private static int Scale(int start, int value, int first) => Mathf.RoundToInt(start * (float)value / first);

        private static string CurveOf(CharacterConfig hero)
        {
            if (hero.id == "witch") return "PaladinBronze";
            switch (hero.rarity)
            {
                case HeroRarity.Bronze: return hero.id == "barbarian" ? "BarbarianSilver" : "IronGuardBronze";
                case HeroRarity.Silver: return hero.id == "wizard" ? "WizardGold" : "BarbarianSilver";
                default: return "WizardGold";
            }
        }
    }
}
