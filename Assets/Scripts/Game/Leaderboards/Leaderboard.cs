using System;
using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Leaderboards
{
    // Строка таблицы рекордов
    public struct LeaderboardEntry
    {
        public int rank;          // место (с 1)
        public string name;
        public int score;
        public bool isPlayer;     // это игрок (его лучший результат)
        public bool isFake;     // выдуманный игрок (не из стора)
        public bool gapBefore;  // перед строкой небольшой отступ: места выше пропущены
        public Texture2D avatar;  // картинка профиля из стора (null - нет, рисуется заглушка)
    }

    // Что показывает окно конца игры: до 3 лучших, отступ, и пятёрка мест, в которую входит игрок
    public class LeaderboardResult
    {
        public List<LeaderboardEntry> rows = new List<LeaderboardEntry>();
        public LeaderboardEntry player;   // место игрока (rank == 0 - не удалось узнать)
        public int total;                 // сколько мест в таблице
        public bool isNewBest;
    }

    // Источник таблицы рекордов. Основной - Google Play Games (стор), запасной - таблица этого устройства.
    // Ответ приходит через колбэк, потому что запрос к стору асинхронный.
    public interface ILeaderboardProvider
    {
        void Submit(int score, Action<LeaderboardResult> done);

        // Загрузить таблицу и место игрока, ничего не отправляя (окно рейтинга после батла)
        void Load(Action<LeaderboardResult> done);

        // Отправить число без загрузки таблицы (счётчик боёв); tag - метка к результату (до 64 символов: буквы, цифры, - . _ ~)
        void Report(int score, string tag);

        // Профили игроков (ник и картинка) без отправки очков: для экрана поиска соперника в батле
        void LoadProfiles(Action<List<LeaderboardEntry>> done);
    }

    public static class Leaderboard
    {
        // Пока в таблице меньше стольких настоящих игроков, пустые места занимают выдуманные
        public const int MinRealPlayers = 10;

        // Сколько лучших показываем всегда и сколько мест в пятёрке игрока
        public const int TopCount = 3;
        public const int WindowSize = 5;

        static readonly Dictionary<LeaderboardType, ILeaderboardProvider> providers = new Dictionary<LeaderboardType, ILeaderboardProvider>();

        // Стор, если ID таблицы задан и стор доступен; иначе таблица этого устройства
        static ILeaderboardProvider provider(LeaderboardType type)
        {
            ILeaderboardProvider p;
            if (!providers.TryGetValue(type, out p))
            {
                LeaderboardConfig config = LeaderboardConfig.Load();
                LocalLeaderboard local = new LocalLeaderboard(type.ToString(), config.FakeTop(type));
                string id = config.Id(type);
                p = StoreLeaderboard.IsAvailable(id) ? (ILeaderboardProvider)new StoreLeaderboard(id, local, config.FakeTop(type)) : local;
                providers[type] = p;
            }

            return p;
        }

        // Отправить результат и получить строки таблицы
        public static void Submit(LeaderboardType type, int score, Action<LeaderboardResult> done)
        {
            provider(type).Submit(score, done);
        }

        // Загрузить таблицу, ничего не отправляя
        public static void Load(LeaderboardType type, Action<LeaderboardResult> done)
        {
            provider(type).Load(done);
        }

        // Отправить результат без загрузки таблицы
        public static void Report(LeaderboardType type, int score)
        {
            provider(type).Report(score, null);
        }

        public static void LoadProfiles(Action<List<LeaderboardEntry>> done)
        {
            provider(LeaderboardType.Rating).LoadProfiles(done);
        }

        public static string RandomFakeName()
        {
            return FakeNames[UnityEngine.Random.Range(0, FakeNames.Length)];
        }

        // ------------------------------------------------------------------------------------
        // Выдуманные игроки
        // ------------------------------------------------------------------------------------

        static readonly string[] FakeNames =
        {
            "black_s1de", "jacksonSSSS", "pok1s", "Crypto_dr", "York_Alucard", "dimanikulin", "Sergio_Dran", "NeoMatrix",
            "Lunar_Fox", "Mr_Zero", "vasyl_kyiv", "BlueTiger", "k0sm0s", "RoboCat", "Alex_77", "stormrider", "Pixel_Joe",
            "DarkMango", "olenka", "ZeroGravity", "Tomcat", "m1sha", "SkyWalker", "IronBee", "Nika_Star", "wolf_gang",
            "ReaLMax", "Quantum", "fishka", "Capt_Nemo", "banana_man", "TurboSnail", "Kolya_X", "NightOwl", "Ruslan91",
            "Panda_Pro", "grisha", "SilverArrow", "ZeD", "Bogdan_T"
        };

        const string SeedKey = "leaderboard_fake_seed";

        // Устойчивое для этого устройства зерно: одни и те же выдуманные игроки при каждом запуске
        static int seed()
        {
            if (!PlayerPrefs.HasKey(SeedKey))
            {
                PlayerPrefs.SetInt(SeedKey, UnityEngine.Random.Range(1, int.MaxValue));
                PlayerPrefs.Save();
            }

            return PlayerPrefs.GetInt(SeedKey);
        }

        // Достраивает таблицу выдуманными игроками до MinRealPlayers мест. Настоящих игроков (reals, вместе с самим
        // игроком) оставляет как есть, когда их уже достаточно. Результат отсортирован по очкам, места выставлены.
        public static List<LeaderboardEntry> PadWithFakes(List<LeaderboardEntry> reals, int fakeTop)
        {
            List<LeaderboardEntry> pool = new List<LeaderboardEntry>(reals);

            int need = MinRealPlayers - pool.Count;
            if (need > 0)
            {
                System.Random rng = new System.Random(seed());

                // выдуманные результаты убывают плавно: от сотен-тысячи вниз
                List<LeaderboardEntry> fakes = new List<LeaderboardEntry>();
                List<string> names = new List<string>(FakeNames);

                for (int i = 0; i < MinRealPlayers; i++)
                {
                    int nameIndex = rng.Next(names.Count);
                    float scale = fakeTop * Mathf.Exp(-0.33f * i) * (0.8f + 0.4f * (float)rng.NextDouble());

                    LeaderboardEntry f = new LeaderboardEntry();
                    f.name = names[nameIndex];
                    f.isFake = true;
                    f.score = Mathf.Max(fakeTop >= 100 ? 10 : 1, Mathf.RoundToInt(scale));
                    fakes.Add(f);
                    names.RemoveAt(nameIndex);
                }

                // чем больше настоящих игроков, тем меньше выдуманных: уходят самые слабые, самые сильные остаются
                for (int i = 0; i < need && fakes.Count > 0; i++)
                    pool.Add(fakes[i]);
            }

            pool.Sort((a, b) => b.score.CompareTo(a.score));

            for (int i = 0; i < pool.Count; i++)
            {
                LeaderboardEntry e = pool[i];
                e.rank = i + 1;
                pool[i] = e;
            }

            return pool;
        }

        // ------------------------------------------------------------------------------------
        // Сборка строк для окна
        // ------------------------------------------------------------------------------------

        // known - известные строки таблицы по возрастанию места (не обязательно подряд: стор отдаёт только верх и окрестность игрока),
        // total - сколько всего мест в таблице. В список попадают: до TopCount лучших, отступ (если места не подряд),
        // и пятёрка мест, в которую входит игрок (если он ниже лучших, иначе - следующие места после лучших).
        public static LeaderboardResult Compose(List<LeaderboardEntry> known, int total)
        {
            known.Sort((a, b) => a.rank.CompareTo(b.rank));

            LeaderboardResult result = new LeaderboardResult();
            result.total = total;

            int playerIndex = known.FindIndex(e => e.isPlayer);
            if (playerIndex >= 0)
            {
                result.player = known[playerIndex];
                result.isNewBest = result.player.rank == 1;
            }

            List<LeaderboardEntry> top = new List<LeaderboardEntry>();
            List<LeaderboardEntry> rest = new List<LeaderboardEntry>();
            foreach (LeaderboardEntry e in known)
            {
                if (e.rank <= TopCount) top.Add(e);
                else rest.Add(e);
            }

            result.rows.AddRange(top);

            // пятёрка: окно из WindowSize мест с игроком (по возможности по центру) или сразу за лучшими
            int start = 0;
            int q = rest.FindIndex(e => e.isPlayer);
            if (q >= 0)
                start = Mathf.Clamp(q - WindowSize / 2, 0, Mathf.Max(0, rest.Count - WindowSize));

            int last = top.Count > 0 ? top[top.Count - 1].rank : 0;
            for (int i = start; i < rest.Count && i < start + WindowSize; i++)
            {
                LeaderboardEntry e = rest[i];
                e.gapBefore = e.rank > last + 1;
                result.rows.Add(e);
                last = e.rank;
            }

            return result;
        }
    }

    // Местная таблица: используется, когда стор недоступен (нет входа, нет сети, редактор). Настоящий игрок один - сам игрок,
    // остальные места занимают выдуманные игроки. Лучший результат хранится в PlayerPrefs.
    public sealed class LocalLeaderboard : ILeaderboardProvider
    {
        readonly string BestKey;
        readonly int fakeTop;   // с какого результата начинаются выдуманные игроки

        public LocalLeaderboard(string table, int fakeTop)
        {
            BestKey = "leaderboard_local_best_" + table;
            this.fakeTop = fakeTop;
        }

        public void Load(Action<LeaderboardResult> done)
        {
            Submit(0, done);   // ничего нового не записывается: лучший результат остаётся прежним
        }

        public void Report(int score, string tag)
        {
            PlayerPrefs.SetInt(BestKey, Mathf.Max(score, PlayerPrefs.GetInt(BestKey, 0)));
            PlayerPrefs.Save();
        }

        public void Submit(int score, Action<LeaderboardResult> done)
        {
            int best = Mathf.Max(score, PlayerPrefs.GetInt(BestKey, 0));
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.Save();

            List<LeaderboardEntry> reals = new List<LeaderboardEntry>();
            reals.Add(new LeaderboardEntry { name = "YOU", score = best, isPlayer = true });

            List<LeaderboardEntry> pool = Leaderboard.PadWithFakes(reals, fakeTop);
            LeaderboardResult result = Leaderboard.Compose(pool, pool.Count);

            if (done != null)
                done(result);
        }

        public void LoadProfiles(Action<List<LeaderboardEntry>> done)
        {
            List<LeaderboardEntry> reals = new List<LeaderboardEntry>();
            reals.Add(new LeaderboardEntry { name = "YOU", score = PlayerPrefs.GetInt(BestKey, 0), isPlayer = true });

            if (done != null)
                done(Leaderboard.PadWithFakes(reals, fakeTop));
        }
    }
}
