using com.FortunePunch.Skills;
using UnityEditor;
using UnityEngine;

namespace com.FortunePunch.EditorTools
{
    // Собирает Assets/Configs/SkillCatalog.asset: названия, описания и значки (DOCK/battle.md, разделы 5 и 6).
    public static class SkillCatalogGenerator
    {
        private const string Path = "Assets/Configs/SkillCatalog.asset";
        private const string Art = "Assets/Art/FortunePunch/UIWindows/";

        [MenuItem("FortunePunch/Generate Skill Catalog")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>(Path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SkillCatalog>();
                AssetDatabase.CreateAsset(catalog, Path);
            }

            catalog.boosters.Clear();
            Booster(catalog, "booster_hummer_down", "Молот рыцаря", "на выбранном барабане выпадут мечи", "hummer-down");
            Booster(catalog, "booster_precision_strike", "Точный удар", "выбранный барабан станет Wild", "precision-strike");
            Booster(catalog, "booster_shockwave", "Ударная волна", "средний барабан Wild, действие x1,5", "shockwave");
            Booster(catalog, "booster_teleport", "Телепорт", "символ прошлой линии остаётся на барабане", "teleport");
            Booster(catalog, "booster_multipler", "Множитель", "действие линии x2", "multiplier");
            Booster(catalog, "booster_twin_blast", "Двойной взрыв", "+1 вращение в этот ход", "twin-blast");
            Booster(catalog, "booster_chaos_sweep", "Вихрь хаоса", "два исхода, берётся лучший", "chaos-sweep");
            Booster(catalog, "booster_lighting_strike", "Молния", "два барабана станут Wild", "lightning-strike");
            Booster(catalog, "booster_color_cascade", "Цветной каскад", "все фишки станут цвета героя", "color-cascade");
            Booster(catalog, "booster_power_spark", "Искра силы", "на линии гарантирован x2", "power-spark");
            Booster(catalog, "booster_gem_forge", "Кузница", "до двух фишек станут мечами", "gem-forge");
            Booster(catalog, "booster_power_crystal", "Кристалл мощи", "действие линии x2,5", "power-crystal");

            catalog.perks.Clear();
            Perk(catalog, "powerup_hammer", "Молот", "переспин одного барабана после остановки", "hammer");
            Perk(catalog, "powerup_shuffle", "Перемешать", "переспин всех барабанов после остановки", "shuffle");
            Perk(catalog, "powerup_strength_boost", "Сила", "следующий удар +20%", "strength-boost");
            Perk(catalog, "powerup_lucky_strike", "Удача", "Wild на случайном барабане", "lucky-strike");
            Perk(catalog, "powerup_remove_cross", "Фиксация", "барабан удерживает прошлый символ", "hold-reel");
            Perk(catalog, "powerup_shield", "Щит", "следующий удар соперника слабее вдвое", "shield");
            Perk(catalog, "powerup_power_surge", "Прилив сил", "+3 заряда усилителя", "power-surge");
            Perk(catalog, "powerup_double_damage", "Двойной урон", "следующий удар x2", "double-damage");
            Perk(catalog, "powerup_color_merge", "Слияние цвета", "все фишки станут цвета героя", "color-merge");
            Perk(catalog, "powerup_instant_recharge", "Перезарядка", "полная шкала усилителя", "instant-recharge");

            catalog.sets.Clear();
            Set(catalog, new[] { "knight", "dwarf", "golem" },
                "booster_hummer_down", "booster_precision_strike", "booster_shockwave");
            Set(catalog, new[] { "witch", "demon", "alien" },
                "booster_teleport", "booster_multipler", "booster_twin_blast");
            Set(catalog, new[] { "wizard", "eldar" },
                "booster_chaos_sweep", "booster_lighting_strike", "booster_color_cascade");
            Set(catalog, new[] { "barbarian", "beastman", "ninja" },
                "booster_power_spark", "booster_gem_forge", "booster_power_crystal");

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        private static void Booster(SkillCatalog catalog, string id, string title, string hint, string art) =>
            catalog.boosters.Add(Skill(id, title, hint, "boosters/" + art));

        private static void Perk(SkillCatalog catalog, string id, string title, string hint, string art) =>
            catalog.perks.Add(Skill(id, title, hint, "perks/" + art));

        private static void Set(SkillCatalog catalog, string[] heroes, params string[] boosters) =>
            catalog.sets.Add(new SkillCatalog.BoosterSet { heroes = heroes, boosters = boosters });

        private static SkillCatalog.Skill Skill(string id, string title, string hint, string art)
        {
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(Art + art + ".png");
            if (icon == null) Debug.LogError($"[SkillCatalog] нет значка {art}");
            return new SkillCatalog.Skill { id = id, title = title, hint = hint, icon = icon };
        }
    }
}
