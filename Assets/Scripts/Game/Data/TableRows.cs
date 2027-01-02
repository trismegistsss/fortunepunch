using System;
using System.Collections.Generic;

// Строки таблиц из Configs/Csv (перенесены из PuzzleArena). Поля сопоставляются с колонками по имени.
namespace com.FortunePunch.Data
{
    [Serializable]
    public sealed class BattleRule
    {
        public int level;
        [CsvColumn("time_party")] public int turnSeconds;
        [CsvColumn("matches")] public int rounds;
        [CsvColumn("moves")] public int spins;
    }

    [Serializable]
    public sealed class ExperienceReward
    {
        public string type;
        public int value;
    }

    [Serializable]
    public sealed class PlayerLevelRow
    {
        public int level;
        [CsvColumn("need_xp")] public int totalExperience;    // накоплено с первого уровня
        [CsvColumn("unlock_action")] public string unlock;
    }

    [Serializable]
    public sealed class PlayerStartRow
    {
        public string type;
        public string count;    // у лиги здесь число, а название в value
        public string value;
    }

    [Serializable]
    public sealed class TrophyRule
    {
        public string result;
        [CsvColumn("enemy_league")] public int enemyLeague;   // лига соперника минус лига игрока
        public int trophy;
    }

    [Serializable]
    public sealed class TrophyRoadStep
    {
        public string league;
        public int division;
        [CsvColumn("need_trophy")] public int trophies;
        [CsvColumn("level_up")] public bool levelUp;
        [CsvColumn("item_id")] public string itemId;
        [CsvColumn("value")] public int amount;
    }

    [Serializable]
    public sealed class ChallengeRow
    {
        public string type;
        [CsvColumn("challeng_type")] public string category;
        [CsvColumn("difficulty_type")] public string period;
        [CsvColumn("need_count")] public int needCount;
        [CsvColumn("need_min_level")] public int minLevel;
        [CsvColumn("need_max_level")] public int maxLevel;
        public int probability;
        public string description;
        [CsvColumn("reward_id")] public string rewardId;
        [CsvColumn("reward_value")] public int rewardAmount;
    }

    [Serializable]
    public sealed class DailyRewardRow
    {
        public string day;
        [CsvColumn("item_id")] public string itemId;
        [CsvColumn("value")] public int amount;
        public int probability;
    }

    // Characters.csv: привязка героя PuzzleArena к таблице уровней и трём усилителям
    [Serializable]
    public sealed class HeroTemplate
    {
        public string id;
        [CsvColumn("parameters_data")] public string curve;
        public string name;
        public string rarity;
        [CsvColumn("booster_base")] public string boosterBase;
        [CsvColumn("booster_mid")] public string boosterMid;
        [CsvColumn("booster_high")] public string boosterHigh;
        [CsvColumn("character_color")] public string color;
    }

    [Serializable]
    public sealed class HeroLevelRow
    {
        public int level;
        [CsvColumn("need_xp")] public int needExperience;
        [CsvColumn("need_coins")] public int needCoins;
        [CsvColumn("unlock_action")] public string unlock;
        public int hp;
        public int attack;
        public int armor;
        [CsvColumn("critical_percent")] public float critChance;
    }

    [Serializable]
    public sealed class HeroCurve
    {
        public string id;
        public List<HeroLevelRow> levels = new();
    }

    [Serializable]
    public sealed class HeroRankRow
    {
        public int stars;
        [CsvColumn("limit_level")] public int levelLimit;
        [CsvColumn("need_cards")] public int needCards;
        [CsvColumn("haracteristics_multipler")] public int statsMultiplier;
        [CsvColumn("need_gems")] public int needGems;
    }

    [Serializable]
    public sealed class RecoveryRule
    {
        public string rarity;
        [CsvColumn("recovery_time")] public int seconds;
    }

    [Serializable]
    public sealed class BoosterRow
    {
        public string id;
        [CsvColumn("action_type")] public string actionType;
        [CsvColumn("item_rarity")] public string rarity;
        public string name;
        [CsvColumn("param_type")] public string paramType;
        public int param1;
        public int param2;
        [CsvColumn("need_charging")] public int charge;
        public string image;
        public string description;
    }

    [Serializable]
    public sealed class PerkRow
    {
        public string id;
        [CsvColumn("action_type")] public string actionType;
        [CsvColumn("item_rarity")] public string rarity;
        public string name;
        [CsvColumn("param_type")] public string paramType;
        public int param1;
        public int param2;
        public string image;
        public string icon;
        public string description;
    }

    [Serializable]
    public sealed class ChestDrop
    {
        [CsvColumn("chest_id")] public string chestId;
        [CsvColumn("item_id")] public string itemId;
        [CsvColumn("value")] public int amount;
        public int probability;
    }

    [Serializable]
    public sealed class PerkPrice
    {
        public string rarity;
        [CsvColumn("need_gems")] public int needGems;
    }

    [Serializable]
    public sealed class ShopEntry
    {
        [CsvColumn("purchase_id")] public string id;
        [CsvColumn("item_id")] public string itemId;
        [CsvColumn("value")] public int amount;
        [CsvColumn("need_gems")] public int needGems;
        [CsvColumn("need_real")] public string realPrice;
        public string special;
        public bool active;
        [CsvColumn("descriprion")] public string description;
    }

    [Serializable]
    public sealed class OfferItem
    {
        [CsvColumn("offer_id")] public string offerId;
        [CsvColumn("item_id")] public string itemId;
        [CsvColumn("value")] public int amount;
    }

    [Serializable]
    public sealed class WheelSector
    {
        [CsvColumn("item_id")] public string itemId;
        [CsvColumn("value")] public int amount;
        public int probability;
    }

    [Serializable]
    public sealed class BaseItemRow
    {
        public string id;
        public string name;
        public string image;
        [CsvColumn("time_limit")] public int timeLimit;
        [CsvColumn("multiplers")] public float multiplier;
        public string unlock;
    }

    [Serializable]
    public sealed class TutorialStep
    {
        public int step;
        public string group;
        [CsvColumn("show_mode")] public string showMode;
        public bool skip;
        public string next;
        [CsvColumn("next_action")] public string nextAction;
        [CsvColumn("background_type")] public string backgroundType;
        [CsvColumn("intensive_back")] public float backgroundIntensity;
        public string dialog;
    }
}
