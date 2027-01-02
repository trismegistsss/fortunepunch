using System.Collections.Generic;
using com.FortunePunch.Balance;
using com.FortunePunch.Data;
using UnityEditor;
using UnityEngine;

namespace com.FortunePunch.EditorTools
{
    // Переносит Configs/Csv в GameTables.asset и стартовые значения в BalanceConfig.
    public static class GameTablesImporter
    {
        private const string Csv = "Assets/Configs/Csv";
        private const string TablesPath = "Assets/Configs/GameTables.asset";
        private const string BalancePath = "Assets/Configs/Balance/BalanceConfig.asset";

        private static readonly string[] Curves = { "IronGuardBronze", "PaladinBronze", "BarbarianSilver", "WizardGold" };

        [MenuItem("FortunePunch/Import Game Tables")]
        public static void Import()
        {
            // сначала читаем всё: при ошибке в таблице ассет останется прежним
            var data = ScriptableObject.CreateInstance<GameTables>();
            data.playerStart = CsvReader.Read<PlayerStartRow>($"{Csv}/Base/Player.csv");
            data.playerLevels = CsvReader.Read<PlayerLevelRow>($"{Csv}/Base/Levels.csv");
            data.experience = CsvReader.Read<ExperienceReward>($"{Csv}/Base/Experience.csv");
            data.battles = CsvReader.Read<BattleRule>($"{Csv}/Base/Battles.csv");
            data.trophies = CsvReader.Read<TrophyRule>($"{Csv}/Base/Trophy.csv");
            data.trophyRoad = CsvReader.Read<TrophyRoadStep>($"{Csv}/Base/Malstones.csv");
            data.tutorial = CsvReader.Read<TutorialStep>($"{Csv}/Base/Tutorial.csv");
            data.challenges = CsvReader.Read<ChallengeRow>($"{Csv}/Challenges/Challenges.csv");
            data.dailyBonus = CsvReader.Read<DailyRewardRow>($"{Csv}/Challenges/DailyBonus.csv");
            data.heroTemplates = CsvReader.Read<HeroTemplate>($"{Csv}/Characters/Characters.csv");
            data.heroRanks = CsvReader.Read<HeroRankRow>($"{Csv}/Characters/Rank.csv");
            data.recovery = CsvReader.Read<RecoveryRule>($"{Csv}/Characters/Recovery.csv");
            foreach (var curve in Curves)
                data.heroCurves.Add(new HeroCurve
                    { id = curve, levels = CsvReader.Read<HeroLevelRow>($"{Csv}/Characters/{curve}.csv") });
            data.boosters = CsvReader.Read<BoosterRow>($"{Csv}/Powerboost/Boosters.csv");
            data.perks = CsvReader.Read<PerkRow>($"{Csv}/Powerboost/PowerUPs.csv");
            data.perkPrices = CsvReader.Read<PerkPrice>($"{Csv}/Purchase/PowerUpPrice.csv");
            data.items = CsvReader.Read<BaseItemRow>($"{Csv}/Purchase/BaseItems.csv");
            data.chests = CsvReader.Read<ChestDrop>($"{Csv}/Purchase/Chests.csv");
            data.shop = CsvReader.Read<ShopEntry>($"{Csv}/Purchase/Purchase.csv");
            data.offers = CsvReader.Read<OfferItem>($"{Csv}/Purchase/SpecialOffers.csv");
            data.wheel = CsvReader.Read<WheelSector>($"{Csv}/Purchase/WheelFortune.csv");
            ScaleGems(data);

            var tables = AssetDatabase.LoadAssetAtPath<GameTables>(TablesPath);
            if (tables == null)
            {
                AssetDatabase.CreateAsset(data, TablesPath);
                tables = data;
            }
            else
            {
                data.name = tables.name;
                EditorUtility.CopySerialized(data, tables);
                Object.DestroyImmediate(data);
            }

            EditorUtility.SetDirty(tables);
            ApplyStart(tables.playerStart);
            ApplyLevels(tables.playerLevels);
            AssetDatabase.SaveAssets();
            Debug.Log("[Tables] Импорт завершён");
        }

        // кристальные суммы в таблицах PuzzleArena в десять раз меньше игровых (DOCK/economy.md)
        private static void ScaleGems(GameTables data)
        {
            const int k = GameTables.GemScale;
            static bool Gems(string itemId) => itemId.StartsWith("gem");

            foreach (var row in data.heroRanks) row.needGems *= k;
            foreach (var row in data.perkPrices) row.needGems *= k;
            foreach (var row in data.shop)
            {
                row.needGems *= k;
                if (Gems(row.itemId)) row.amount *= k;
            }

            foreach (var row in data.offers) if (Gems(row.itemId)) row.amount *= k;
            foreach (var row in data.wheel)
            {
                // энергии в игре нет: её сектор отдаёт кристаллы
                if (row.itemId == "energyRefill") row.itemId = "gemSmalPack";
                if (Gems(row.itemId)) row.amount *= k;
            }
            foreach (var row in data.trophyRoad) if (Gems(row.itemId)) row.amount *= k;
            foreach (var row in data.dailyBonus) if (Gems(row.itemId)) row.amount *= k;
            foreach (var row in data.challenges) if (Gems(row.rewardId)) row.rewardAmount *= k;
            foreach (var row in data.playerStart) if (row.type == "gems") row.count = (int.Parse(row.count) * k).ToString();
        }

        // в Levels.csv опыт накопительный, в игре хранится шаг до следующего уровня
        private static void ApplyLevels(List<PlayerLevelRow> levels)
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            balance.experienceToNextLevel = new List<int>();
            for (var i = 1; i < levels.Count; i++)
                balance.experienceToNextLevel.Add(levels[i].totalExperience - levels[i - 1].totalExperience);
            EditorUtility.SetDirty(balance);
        }

        private static void ApplyStart(List<PlayerStartRow> start)
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            balance.startCoins = int.Parse(start.Find(r => r.type == "coins").count);
            balance.startGems = int.Parse(start.Find(r => r.type == "gems").count);
            EditorUtility.SetDirty(balance);
        }
    }
}
