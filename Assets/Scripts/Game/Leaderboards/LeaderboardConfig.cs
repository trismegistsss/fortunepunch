using UnityEngine;

namespace com.FortunePunch.Leaderboards
{
    public enum LeaderboardType
    {
        Records,   // лучший результат игрока
        Rating     // кубки (лиги в "Зале славы")
    }

    // Resources/LeaderboardConfig.asset. ID таблиц создаются в Play Console > Play Games Services > Leaderboards.
    // Пока ID пустой, работает местная таблица с выдуманными соперниками.
    [CreateAssetMenu(menuName = "FortunePunch/Leaderboard Config", fileName = "LeaderboardConfig")]
    public sealed class LeaderboardConfig : ScriptableObject
    {
        public string recordsAndroidId = "";
        public string ratingAndroidId = "";

        [Tooltip("Лучший результат выдуманного игрока в местной таблице рекордов")]
        public int fakeTopRecord = 5000;
        [Tooltip("То же для рейтинга (кубки)")]
        public int fakeTopRating = 2200;

        private static LeaderboardConfig _cached;

        public static LeaderboardConfig Load()
        {
            if (_cached == null) _cached = Resources.Load<LeaderboardConfig>("LeaderboardConfig");
            if (_cached == null) _cached = CreateInstance<LeaderboardConfig>();
            return _cached;
        }

        public string Id(LeaderboardType type)
        {
#if UNITY_ANDROID
            return type == LeaderboardType.Records ? recordsAndroidId : ratingAndroidId;
#else
            return "";
#endif
        }

        public int FakeTop(LeaderboardType type) => type == LeaderboardType.Records ? fakeTopRecord : fakeTopRating;
    }
}
