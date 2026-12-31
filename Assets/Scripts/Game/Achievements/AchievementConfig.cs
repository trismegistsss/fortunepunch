using com.FortunePunch.Characters;
using UnityEngine;

namespace com.FortunePunch.Achievements
{
    public enum AchievementMetric
    {
        CharacterBattles,       // бои этим персонажем
        CharacterWins,          // победы этим персонажем
        CharacterBestDamage,    // урон за один бой этим персонажем
        TotalBattles,
        TotalWins,
        BestDamageInBattle,
        CoinsCollected,         // монеты, полученные в боях
        TotalSpins,
        SpecialComboSeen,       // выпала особая комбинация
        UnlockedCharacters
    }

    [CreateAssetMenu(fileName = "Achievement", menuName = "FortunePunch/Achievements/Achievement")]
    public sealed class AchievementConfig : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string condition;
        public Sprite icon;

        [Tooltip("Только для достижений персонажа")]
        public CharacterConfig character;
        [Tooltip("1 медаль, 2 венок, 3 кубок; 0 = общее достижение")]
        [Range(0, 3)] public int tier;

        public AchievementMetric metric;
        [Min(1)] public int threshold = 1;
        [Min(0)] public int rewardCoins;
    }
}
