using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Achievements
{
    [CreateAssetMenu(fileName = "AchievementDatabase", menuName = "FortunePunch/Achievements/Database")]
    public sealed class AchievementDatabase : ScriptableObject
    {
        public List<AchievementConfig> achievements = new();

        public AchievementConfig Get(string id) => achievements.Find(a => a.id == id);
    }
}
