using System;
using System.Collections;
using com.FortunePunch.Ads;
using com.FortunePunch.Core;
using com.FortunePunch.Leaderboards;
using com.FortunePunch.Legal;
using com.FortunePunch.MetaSdk;
using com.FortunePunch.Splash;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace com.FortunePunch.Startup
{
    // Сцена Start (сразу после Splash): все проверки внешних сервисов, затем переход в Main.
    //  1. есть ли интернет;
    //  2. Google Play: новая версия (ставится до начала игры);
    //  3. политика конфиденциальности и согласие на рекламу (только первый запуск, без ответа дальше не идём);
    //  4. реклама (Appodeal) и окно согласия Google в ЕС;
    //  5. Facebook SDK (только с согласием);
    //  6. вход в Google Play Games.
    // Каждая сетевая проверка ограничена по времени: без сети или при сбое игра всё равно открывается.
    public sealed class StartController : MonoBehaviour
    {
        [SerializeField] private LegalPopUp legalPopUp;
        [SerializeField] private string nextScene = "Main";
        [SerializeField, Min(0)] private float minShowTime = 1.5f;

        private const string ConsentSeenKey = "start_consent_seen";   // окно Google уже проходили: его не ждём
        private const float ConsentInfoTimeout = 15f;                 // сервер согласия не ответил
        private const float ConsentTimeout = 90f;                     // форма согласия зависла
        private const float FacebookTimeout = 10f;
        private const float PlayGamesTimeout = 8f;

        public static bool IsOnline { get; private set; }

        private IEnumerator Start()
        {
            var shownAt = Time.realtimeSinceStartup;

            yield return CheckInternetService.CheckOnce(online => IsOnline = online);
            Debug.Log("[Start] Интернет: " + (IsOnline ? "есть" : "нет"));

            if (IsOnline) yield return AppUpdater.CheckAndUpdate();

            if (!AdConsent.IsDecided)
            {
                Instantiate(legalPopUp);
                while (!AdConsent.IsDecided) yield return null;
            }

            var ads = AdsManager.Instance;
            FacebookService.Launch();

            if (IsOnline)
            {
                yield return WaitAdsConsent(ads);
                yield return WaitUntil(() => !FacebookService.IsPending, FacebookTimeout);
                yield return SignInPlayGames();
            }

            while (Time.realtimeSinceStartup - shownAt < minShowTime) yield return null;

            SceneManager.LoadScene(nextScene);
        }

        private static IEnumerator WaitAdsConsent(AdsManager ads)
        {
            if (PlayerPrefs.GetInt(ConsentSeenKey, 0) != 0) yield break;

            var waited = 0f;
            while (!ads.ConsentFlowDone && waited < ConsentTimeout)
            {
                if (!ads.ConsentInfoReceived && waited > ConsentInfoTimeout) yield break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            PlayerPrefs.SetInt(ConsentSeenKey, 1);
            PlayerPrefs.Save();
        }

        private static IEnumerator SignInPlayGames()
        {
            var done = false;
            try
            {
                StoreLeaderboard.SignInIfConfigured(() => done = true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Start] Вход в Play Games не удался: " + e.Message);
                yield break;
            }

            yield return WaitUntil(() => done, PlayGamesTimeout);
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float timeout)
        {
            var until = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
        }
    }
}
