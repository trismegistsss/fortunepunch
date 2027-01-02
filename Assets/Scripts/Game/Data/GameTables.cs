using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Data
{
    // Все игровые таблицы. Не редактируется руками: меню FortunePunch > Import Game Tables.
    // Суммы в кристаллах уже умножены на GameTables.GemScale (см. DOCK/economy.md).
    public sealed class GameTables : ScriptableObject
    {
        public const int GemScale = 10;

        public List<PlayerStartRow> playerStart = new();
        public List<PlayerLevelRow> playerLevels = new();
        public List<ExperienceReward> experience = new();
        public List<BattleRule> battles = new();
        public List<TrophyRule> trophies = new();
        public List<TrophyRoadStep> trophyRoad = new();
        public List<ChallengeRow> challenges = new();
        public List<DailyRewardRow> dailyBonus = new();
        public List<HeroTemplate> heroTemplates = new();
        public List<HeroCurve> heroCurves = new();
        public List<HeroRankRow> heroRanks = new();
        public List<RecoveryRule> recovery = new();
        public List<BoosterRow> boosters = new();
        public List<PerkRow> perks = new();
        public List<PerkPrice> perkPrices = new();
        public List<BaseItemRow> items = new();
        public List<ChestDrop> chests = new();
        public List<ShopEntry> shop = new();
        public List<OfferItem> offers = new();
        public List<WheelSector> wheel = new();
        public List<TutorialStep> tutorial = new();
    }
}
