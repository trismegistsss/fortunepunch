using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SocialPlatforms;
#if UNITY_ANDROID && GPGS_ENABLED
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif
using com.FortunePunch.Ads;

namespace com.FortunePunch.Leaderboards
{
    // Таблица рекордов через стор: Google Play Games (плагин com.google.play.games) на Android и Game Center на iOS.
    // Отправляет очки игрока, грузит верх таблицы и окрестность игрока. Пока в таблице меньше Leaderboard.MinRealPlayers
    // настоящих игроков, недостающие места занимают выдуманные (Leaderboard.PadWithFakes). Если стор недоступен
    // (нет входа, нет сети) - тихо переключается на местную таблицу.
    //
    // На Android нужен define-символ GPGS_ENABLED (ставится вместе с плагином) и настройка плагина:
    // Window > Google Play Games > Setup > Android Setup (идентификатор приложения из Play Console).
    public sealed class StoreLeaderboard : ILeaderboardProvider
    {
        // сколько верхних строк просим у стора: хватает на три лучших и пятёрку после них
        const int TopRows = 10;

        readonly string leaderboardId;
        readonly ILeaderboardProvider fallback;

        // стор-таблица доступна на этой платформе и настроена
        public static bool IsAvailable(string leaderboardId)
        {
            return !string.IsNullOrEmpty(leaderboardId) && CanLoadProfile;
        }

        // Можно ли взять профиль игрока из стора (Google Play Games / Game Center); в редакторе - нет
        public static bool CanLoadProfile
        {
            get
            {
                if (Application.isEditor)
                    return false;
#if UNITY_IOS
                return true;
#elif UNITY_ANDROID && GPGS_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        // Профиль игрока из стора: входим при старте игры (Preload) и кладём ник и картинку в кэш,
        // экран поиска соперника берёт их оттуда сразу
        static bool profileLoading;
        static bool profileLoaded;
        static string profileName;
        static Texture2D profileImage;
        static readonly List<Action<string, Texture2D>> profileWaiters = new List<Action<string, Texture2D>>();

        // дольше картинок профилей не ждём: экран показывает иконку из банка, картинка просто не появится
        const float ProfileImageTimeout = 5f;
        const float AvatarsTimeout = 3f;

        // Картинка профиля игрока таблицы: Play Games - из StoreImages (ссылка content://), Game Center - как отдаёт стор
        static Texture2D avatarOf(IUserProfile p)
        {
#if UNITY_ANDROID && GPGS_ENABLED
            PlayGamesUserProfile g = p as PlayGamesUserProfile;
            return g != null ? StoreImages.Cached(g.AvatarURL) : null;
#else
            return p.image;
#endif
        }

        static Texture2D localAvatar()
        {
#if UNITY_ANDROID && GPGS_ENABLED
            return StoreImages.Cached(PlayGamesPlatform.Instance.GetUserImageUrl());
#else
            return Social.localUser.image;
#endif
        }

        // Вход на заставке: только когда в конфиге есть хотя бы один ID таблицы
        public static void SignInIfConfigured(Action done)
        {
            LeaderboardConfig config = LeaderboardConfig.Load();
            if (!IsAvailable(config.Id(LeaderboardType.Records)) && !IsAvailable(config.Id(LeaderboardType.Rating)))
            {
                done();
                return;
            }

            LoadLocalUser((name, image) => done());
        }

        // Вход в стор и загрузка профиля при старте игры (один раз за запуск)
        public static void Preload()
        {
            LoadLocalUser(null);
        }

        // Ник и картинка самого игрока прямо из стора. Работает и без настроенной таблицы рекордов.
        // Картинка профиля подгружается стором не сразу, поэтому ждём её до нескольких секунд;
        // если её нет вовсе - вернётся null (тогда берётся иконка из банка). done может быть null (просто загрузить в кэш).
        public static void LoadLocalUser(Action<string, Texture2D> done)
        {
            if (!CanLoadProfile)
            {
                if (done != null)
                    done(null, null);

                return;
            }

            if (profileLoaded)
            {
                if (done != null)
                    done(profileName, profileImage);

                return;
            }

            if (done != null)
                profileWaiters.Add(done);

            if (profileLoading)
                return;

            profileLoading = true;

            Action<string, Texture2D> finish = (name, image) =>
            {
                profileLoading = false;
                profileLoaded = name != null;
                profileName = name;
                profileImage = image;

                List<Action<string, Texture2D>> waiting = new List<Action<string, Texture2D>>(profileWaiters);
                profileWaiters.Clear();

                foreach (Action<string, Texture2D> w in waiting)
                    w(name, image);
            };

#if UNITY_ANDROID && GPGS_ENABLED
            // подробный лог плагина в Development-сборке (попадает в экранный лог AdsDebugOverlay строками [PG])
            PlayGamesPlatform.DebugLogEnabled = Debug.isDebugBuild;
            PlayGamesPlatform.Activate();

            // статус входа пишем в экранный лог Development-сборки (AdsDebugOverlay): видно, почему Play Games не вошёл
            signIn(ok =>
            {
                if (!ok)
                {
                    finish(null, null);
                    return;
                }

                // картинка профиля Play Games v2 - ссылка content://, её грузит StoreImages (плагин сам такую не открывает)
                string name = PlayGamesPlatform.Instance.GetUserDisplayName();
                string url = PlayGamesPlatform.Instance.GetUserImageUrl();
                StoreImages.LoadAll(new[] { url }, ProfileImageTimeout,
                    () => finish(string.IsNullOrEmpty(name) ? null : name, StoreImages.Cached(url)));
            });
#else
            if (Social.localUser.authenticated)
                ProfileImageWaiter.Wait(finish);
            else
                Social.localUser.Authenticate(ok =>
                {
                    if (ok)
                        ProfileImageWaiter.Wait(finish);
                    else
                        finish(null, null);
                });
#endif
        }

        readonly int fakeTop;

        public StoreLeaderboard(string leaderboardId, ILeaderboardProvider fallback, int fakeTop)
        {
            this.fakeTop = fakeTop;
            this.leaderboardId = leaderboardId;
            this.fallback = fallback;
        }

        public void Submit(int score, Action<LeaderboardResult> done)
        {
            authenticate(ok =>
            {
                if (!ok)
                {
                    fallback.Submit(score, done);
                    return;
                }

                Social.ReportScore(score, leaderboardId, reported =>
                {
                    if (!reported)
                        Debug.LogWarning("[Leaderboard] Стор не принял очки, показываем то, что есть.");

                    load(score, done);
                });
            });
        }

        // Таблица без отправки очков (окно рейтинга после батла)
        // Отправка боя ещё не завершилась: таблицу грузим только после неё, иначе только что проведённый бой в ней не будет виден
        int reporting;
        readonly List<Action> afterReport = new List<Action>();
        const float ReportWaitLimit = 5f;   // дольше не ждём: связь плохая, показываем то, что есть

        void reportFinished()
        {
            reporting = Mathf.Max(0, reporting - 1);

            if (reporting > 0)
                return;

            List<Action> waiting = new List<Action>(afterReport);
            afterReport.Clear();

            foreach (Action a in waiting)
                a();
        }

        public void Load(Action<LeaderboardResult> done)
        {
            if (reporting > 0)
            {
                // сработает либо после ответа стора на отправку, либо по таймауту, смотря что раньше (второй вызов ничего не делает)
                bool fired = false;
                Action run = () =>
                {
                    if (fired)
                        return;

                    fired = true;
                    Load(done);
                };

                afterReport.Add(run);
                DG.Tweening.DOVirtual.DelayedCall(ReportWaitLimit, () =>
                {
                    if (!fired)
                    {
                        reporting = 0;
                        afterReport.Remove(run);
                        run();
                    }
                });
                return;
            }

            authenticate(ok =>
            {
                if (!ok)
                {
                    fallback.Load(done);
                    return;
                }

                // 0: при ошибке стора местная таблица только показывается, ничего не записывая
                // (таблица может быть и не текущей игры, и не батлов: окно списка рейтингов)
                load(0, done);
            });
        }

        // Только отправить число (без загрузки таблицы): счётчик проведённых боёв в таблицу батлов
        public void Report(int score, string tag)
        {
            reporting++;

            authenticate(ok =>
            {
                if (!ok)
                {
                    fallback.Report(score, tag);
                    reportFinished();
                    return;
                }

                Action<bool> result = reported =>
                {
                    if (!reported)
                        Debug.LogWarning("[Leaderboard] Стор не принял значение для " + leaderboardId);

                    reportFinished();
                };

                Social.ReportScore(score, leaderboardId, result);
            });
        }

        void authenticate(Action<bool> done)
        {
#if UNITY_ANDROID && GPGS_ENABLED
            PlayGamesPlatform.Activate();

            signIn(done);
#else
            if (Social.localUser.authenticated)
            {
                done(true);
                return;
            }

            Social.localUser.Authenticate(done);
#endif
        }


        // Профили для экрана поиска соперника: верх таблицы (ник и картинка), игрок обязательно среди них
        public void LoadProfiles(Action<List<LeaderboardEntry>> done)
        {
            authenticate(ok =>
            {
                if (!ok)
                {
                    fallback.LoadProfiles(done);
                    return;
                }

                loadTopProfiles(entries =>
                {
                    if (entries == null)
                    {
                        fallback.LoadProfiles(done);
                        return;
                    }

                    // игрока может не быть в верхних строках: добавляем из профиля стора
                    if (!entries.Exists(e => e.isPlayer))
                    {
                        LeaderboardEntry me = new LeaderboardEntry();
                        me.name = Social.localUser.userName;
                        me.avatar = localAvatar();
                        me.isPlayer = true;
                        entries.Add(me);
                    }

                    int real = entries.Count;
                    done(real < Leaderboard.MinRealPlayers ? Leaderboard.PadWithFakes(entries, fakeTop) : entries);
                });
            });
        }

        // Из ответа стора - в окно: настоящих игроков меньше десяти - добавляем выдуманных, иначе берём как есть
        LeaderboardResult finish(List<LeaderboardEntry> entries, int realCount)
        {
            if (realCount < Leaderboard.MinRealPlayers)
            {
                List<LeaderboardEntry> pool = Leaderboard.PadWithFakes(entries, fakeTop);
                return Leaderboard.Compose(pool, pool.Count);
            }

            return Leaderboard.Compose(entries, realCount);
        }

        static LeaderboardEntry entry(IScore s, Dictionary<string, IUserProfile> names, string myId)
        {
            LeaderboardEntry e = new LeaderboardEntry();
            e.rank = s.rank;
            e.score = (int)s.value;
            e.isPlayer = s.userID == myId;
            e.name = names.ContainsKey(s.userID) ? names[s.userID].userName : "Player";
            e.avatar = names.ContainsKey(s.userID) ? avatarOf(names[s.userID]) : null;
            return e;
        }

#if UNITY_ANDROID && GPGS_ENABLED
        // ------------------------------------------------------------------------------------
        // Google Play Games
        // ------------------------------------------------------------------------------------

        const string SignInPromptedKey = "gpgs_signin_prompted";

        // Вход в Google Play Games. Автоматический вход только проверяет, что игрок уже вошёл (и возвращает Canceled, если нет),
        // поэтому при неудаче один раз показываем окно входа. Статусы пишем в экранный лог Development-сборки.
        static void signIn(Action<bool> done)
        {
            PlayGamesPlatform.Instance.Authenticate(status =>
            {
                AdsDebugOverlay.Add("Play Games: автовход " + status);

                if (status == SignInStatus.Success)
                {
                    done(true);
                    return;
                }

                // окно входа - один раз за установку, чтобы не надоедать игроку, который отказался
                if (PlayerPrefs.GetInt(SignInPromptedKey, 0) != 0)
                {
                    done(false);
                    return;
                }

                PlayerPrefs.SetInt(SignInPromptedKey, 1);
                PlayerPrefs.Save();

                PlayGamesPlatform.Instance.ManuallyAuthenticate(manual =>
                {
                    AdsDebugOverlay.Add("Play Games: вход через окно " + manual);
                    done(manual == SignInStatus.Success);
                });
            });
        }


        void loadTopProfiles(Action<List<LeaderboardEntry>> done)
        {
            PlayGamesPlatform.Instance.LoadScores(leaderboardId, LeaderboardStart.TopScores, TopRows,
                LeaderboardCollection.Public, LeaderboardTimeSpan.AllTime, top =>
            {
                if (top == null || !top.Valid)
                {
                    done(null);
                    return;
                }

                resolveNames(top.Scores, top.PlayerScore, names => done(toEntries(top.Scores, top.PlayerScore, names)));
            });
        }

        void load(int score, Action<LeaderboardResult> done)
        {
            PlayGamesPlatform.Instance.LoadScores(leaderboardId, LeaderboardStart.TopScores, TopRows,
                LeaderboardCollection.Public, LeaderboardTimeSpan.AllTime, top =>
            {
                if (top == null || !top.Valid)
                {
                    fallback.Submit(score, done);
                    return;
                }

                int realCount = Mathf.Max(top.Scores.Length, (int)top.ApproximateCount);
                IScore mine = top.PlayerScore;

                // игрок вне верхних строк, а настоящих игроков много - нужна его окрестность
                bool needAround = realCount >= Leaderboard.MinRealPlayers && mine != null && mine.rank > TopRows - 2;

                if (!needAround)
                {
                    resolveNames(top.Scores, mine, names => done(finish(toEntries(top.Scores, mine, names), realCount)));
                    return;
                }

                PlayGamesPlatform.Instance.LoadScores(leaderboardId, LeaderboardStart.PlayerCentered, Leaderboard.WindowSize + 2,
                    LeaderboardCollection.Public, LeaderboardTimeSpan.AllTime, around =>
                {
                    List<IScore> all = new List<IScore>(top.Scores);
                    if (around != null && around.Valid)
                        all.AddRange(around.Scores);

                    resolveNames(all.ToArray(), mine, names => done(finish(toEntries(all.ToArray(), mine, names), realCount)));
                });
            });
        }

        static void resolveNames(IScore[] scores, IScore mine, Action<Dictionary<string, IUserProfile>> done)
        {
            List<string> ids = new List<string>();
            foreach (IScore s in scores)
            {
                if (!ids.Contains(s.userID))
                    ids.Add(s.userID);
            }

            if (mine != null && !ids.Contains(mine.userID))
                ids.Add(mine.userID);

            PlayGamesPlatform.Instance.LoadUsers(ids.ToArray(), users =>
            {
                Dictionary<string, IUserProfile> names = new Dictionary<string, IUserProfile>();
                List<string> urls = new List<string>();
                if (users != null)
                {
                    foreach (IUserProfile u in users)
                    {
                        names[u.id] = u;

                        PlayGamesUserProfile g = u as PlayGamesUserProfile;
                        if (g != null)
                            urls.Add(g.AvatarURL);
                    }
                }

                // картинки профилей (content://) грузим заранее, строки таблицы берут их из кэша StoreImages
                StoreImages.LoadAll(urls, AvatarsTimeout, () => done(names));
            });
        }

        static List<LeaderboardEntry> toEntries(IScore[] scores, IScore mine, Dictionary<string, IUserProfile> names)
        {
            string myId = Social.localUser.id;
            List<LeaderboardEntry> list = new List<LeaderboardEntry>();
            HashSet<int> ranks = new HashSet<int>();

            foreach (IScore s in scores)
            {
                if (ranks.Add(s.rank))
                    list.Add(entry(s, names, myId));
            }

            // игрока может не быть среди строк (его оценили отдельно) - добавляем
            if (mine != null && ranks.Add(mine.rank))
                list.Add(entry(mine, names, myId));

            return list;
        }
#else
        // ------------------------------------------------------------------------------------
        // Game Center (общий Social API)
        // ------------------------------------------------------------------------------------


        void loadTopProfiles(Action<List<LeaderboardEntry>> done)
        {
            loadRange(1, TopRows, top =>
            {
                if (top == null)
                {
                    done(null);
                    return;
                }

                resolveNames(top.scores, top.localUserScore, names => done(toEntries(top.scores, top.localUserScore, names)));
            });
        }

        void load(int score, Action<LeaderboardResult> done)
        {
            loadRange(1, TopRows, top =>
            {
                if (top == null)
                {
                    fallback.Submit(score, done);
                    return;
                }

                int realCount = Mathf.Max(top.scores.Length, (int)top.maxRange);
                IScore mine = top.localUserScore;
                bool needAround = realCount >= Leaderboard.MinRealPlayers && mine != null && mine.rank > TopRows - 2;

                if (!needAround)
                {
                    resolveNames(top.scores, mine, names => done(finish(toEntries(top.scores, mine, names), realCount)));
                    return;
                }

                loadRange(Mathf.Max(1, mine.rank - Leaderboard.WindowSize / 2), Leaderboard.WindowSize + 2, around =>
                {
                    List<IScore> all = new List<IScore>(top.scores);
                    if (around != null)
                        all.AddRange(around.scores);

                    resolveNames(all.ToArray(), mine, names => done(finish(toEntries(all.ToArray(), mine, names), realCount)));
                });
            });
        }

        void loadRange(int from, int count, Action<ILeaderboard> done)
        {
            ILeaderboard board = Social.CreateLeaderboard();
            board.id = leaderboardId;
            board.userScope = UserScope.Global;
            board.timeScope = TimeScope.AllTime;
            board.range = new UnityEngine.SocialPlatforms.Range(from, count);

            board.LoadScores(ok => done(ok && board.scores != null ? board : null));
        }

        static void resolveNames(IScore[] scores, IScore mine, Action<Dictionary<string, IUserProfile>> done)
        {
            List<string> ids = new List<string>();
            foreach (IScore s in scores)
            {
                if (!ids.Contains(s.userID))
                    ids.Add(s.userID);
            }

            if (mine != null && !ids.Contains(mine.userID))
                ids.Add(mine.userID);

            Social.LoadUsers(ids.ToArray(), users =>
            {
                Dictionary<string, IUserProfile> names = new Dictionary<string, IUserProfile>();
                if (users != null)
                {
                    foreach (IUserProfile u in users)
                        names[u.id] = u;
                }

                done(names);
            });
        }

        static List<LeaderboardEntry> toEntries(IScore[] scores, IScore mine, Dictionary<string, IUserProfile> names)
        {
            string myId = Social.localUser.id;
            List<LeaderboardEntry> list = new List<LeaderboardEntry>();
            HashSet<int> ranks = new HashSet<int>();

            foreach (IScore s in scores)
            {
                if (ranks.Add(s.rank))
                    list.Add(entry(s, names, myId));
            }

            if (mine != null && ranks.Add(mine.rank))
                list.Add(entry(mine, names, myId));

            return list;
        }
#endif
    }

    // Ждёт, пока стор подгрузит картинку профиля игрока (она приходит асинхронно и не сразу)
    public sealed class ProfileImageWaiter : MonoBehaviour
    {
        const float Timeout = 4f;
        const float Step = 0.25f;

        Action<string, Texture2D> done;

        public static void Wait(Action<string, Texture2D> done)
        {
            ProfileImageWaiter w = new GameObject("ProfileImageWaiter").AddComponent<ProfileImageWaiter>();
            w.done = done;
            w.StartCoroutine(w.run());
        }

        System.Collections.IEnumerator run()
        {
            float waited = 0f;

            while (Social.localUser.image == null && waited < Timeout)
            {
                yield return new WaitForSecondsRealtime(Step);
                waited += Step;
            }

            string name = Social.localUser.userName;
            done(string.IsNullOrEmpty(name) ? null : name, Social.localUser.image);
            Destroy(gameObject);
        }
    }
}
