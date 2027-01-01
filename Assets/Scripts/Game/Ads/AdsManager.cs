using System;
using UnityEngine;

namespace com.FortunePunch.Ads
{
    // Точка входа для рекламы. Самосоздающийся синглтон (как SoundManager), живёт между сценами.
    // Настройки берутся из Resources/AdsConfig.asset; AdsConfig.mode выбирает настоящую рекламу Appodeal,
    // эмуляцию или отсутствие рекламы.
    public sealed class AdsManager : MonoBehaviour
    {
        static AdsManager instance;

        public static AdsManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("AdsManager", typeof(AdsManager));
                    instance = go.GetComponent<AdsManager>();
                }

                return instance;
            }
        }

        // реклама появилась на экране
        public event Action<AdType> AdStarted;

        // реклама закрылась
        public event Action<AdType> AdFinished;

        public AdsConfig Config { get; private set; }
        public AdsMode Mode { get; private set; }

        // пока показывается реклама, второй запрос отклоняется
        public bool IsShowingAd { get; private set; }

        // Окно согласия на рекламу завершило работу (или его нет): заставка при первом запуске ждёт этого перед игрой
        public bool ConsentFlowDone { get { return provider == null || provider.ConsentDone; } }

        // Ответ на запрос состояния согласия пришёл (успех или ошибка)
        public bool ConsentInfoReceived { get { return provider == null || provider.ConsentInfoReceived; } }

        public bool IsInterstitialReady { get { return provider != null && provider.IsInterstitialReady; } }
        public bool IsRewardedReady { get { return provider != null && provider.IsRewardedReady; } }

        IAdsProvider provider;

        // Лимит показа: пауза между любыми двумя рекламами (время реальное, не игровое) и счётчик выходов в меню
        float lastAdTime = float.NegativeInfinity;   // когда закрылась последняя реклама
        int exitsSinceAd;                            // выходов в меню с прошлой рекламы при выходе (за этот запуск)
        bool exitAdShown;                            // за этот запуск реклама при выходе уже показывалась
        bool firstLaunch;                            // самый первый запуск игры на этом устройстве
        bool audioPausedByAd;

        const string LaunchesKey = "ads_launches";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void resetStatics()
        {
            instance = null;
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            Config = AdsConfig.Load();

            // первый запуск: счётчика запусков ещё нет и оценку ещё не запрашивали (у игроков прошлых версий счётчика нет,
            // но оценку у них уже запрашивали - для них это не первый запуск)
            firstLaunch = !PlayerPrefs.HasKey(LaunchesKey);
            PlayerPrefs.SetInt(LaunchesKey, PlayerPrefs.GetInt(LaunchesKey, 0) + 1);
            PlayerPrefs.Save();

            // экранный лог рекламы и согласия: только в Development-сборке в тестовом режиме Appodeal и если включён в AdsConfig
            if (Debug.isDebugBuild && !Application.isEditor && Config.appodealTestMode && Config.appodealShowDebugLog)
                gameObject.AddComponent<AdsDebugOverlay>();
            Mode = Config.EffectiveMode;

            switch (Mode)
            {
                case AdsMode.Emulation: provider = new EmulatedAdsProvider(this, Config); break;
                case AdsMode.Appodeal: provider = new AppodealAdsProvider(this, Config); break;
                default: provider = null; break;
            }

            if (provider == null)
            {
                Debug.Log("[Ads] Реклама выключена на этой платформе / в AdsConfig.");
                return;
            }

            provider.AdDisplayed += onAdDisplayed;

            try
            {
                provider.Initialize();

                if (Config.showBanner)
                    provider.ShowBanner();
            }
            catch (Exception e)
            {
                // сбой рекламного SDK не должен ломать запуск игры
                Debug.LogWarning("[Ads] Инициализация рекламы не удалась: " + e);
                provider = null;
            }
        }

        // ------------------------------------------------------------------------------------
        // Межстраничная реклама при выходе (Replay / Home) с лимитом по времени
        // ------------------------------------------------------------------------------------

        // Выход в меню без рекламы, который всё равно считается (на нём открылось окно оценки Google Play)
        public void CountExitWithoutAd()
        {
            exitsSinceAd++;
        }

        // Сколько выходов нужно до рекламы: первая за запуск - на firstLaunchAdExit-м выходе в самый первый запуск игры
        // и на laterLaunchAdExit-м в следующие запуски; дальше - на каждом adEveryExits-м выходе с прошлой рекламы
        int exitsNeeded
        {
            get
            {
                if (exitAdShown)
                    return Config.adEveryExits;

                return firstLaunch ? Config.firstLaunchAdExit : Config.laterLaunchAdExit;
            }
        }

        // Показывает рекламу перед выходом, только если это разрешают лимиты:
        // 1) это не меньше чем exitsNeeded-й выход (первый запуск - 2-й, следующие запуски - 1-й, после рекламы - каждый 3-й);
        // 2) с закрытия прошлой рекламы (любой) прошло не меньше adCooldown секунд.
        // Время реальное. onFinished вызывается ровно один раз: после закрытия рекламы или сразу, если показывать нельзя.
        public void ShowExitInterstitial(Action onFinished)
        {
            exitsSinceAd++;

            string reason;
            if (!isExitInterstitialDue(out reason))
            {
                Debug.Log("[Ads] Реклама при выходе пропущена: " + reason + ".");

                if (onFinished != null)
                    onFinished();

                return;
            }

            ShowInterstitial(AdPlacements.Exit, shown =>
            {
                if (shown)
                {
                    exitsSinceAd = 0;
                    exitAdShown = true;
                }

                if (onFinished != null)
                    onFinished();
            });
        }

        bool isExitInterstitialDue(out string reason)
        {
            reason = null;

            if (!Config.showInterstitialOnGameOver)
            {
                reason = "выключена в AdsConfig";
                return false;
            }

            int needed = exitsNeeded;
            if (exitsSinceAd < needed)
            {
                reason = "выход " + exitsSinceAd + " из " + needed;
                return false;
            }

            float elapsed = Time.realtimeSinceStartup - lastAdTime;
            if (elapsed < Config.adCooldown)
            {
                reason = "прошло " + elapsed.ToString("0") + " с из " + Config.adCooldown.ToString("0");
                return false;
            }

            return true;
        }

        // ------------------------------------------------------------------------------------
        // Показ рекламы
        // ------------------------------------------------------------------------------------

        // Показывает межстраничную рекламу. onFinished(true) - показана и закрыта, onFinished(false) - показывать было нечего.
        public void ShowInterstitial(string placement, Action<bool> onFinished = null)
        {
            if (provider == null || IsShowingAd)
            {
                if (onFinished != null) onFinished(false);
                return;
            }

            if (!provider.IsInterstitialReady)
            {
                Debug.Log("[Ads] Межстраничная '" + placement + "' пропущена: ещё не загружена.");

                if (onFinished != null) onFinished(false);
                return;
            }

            IsShowingAd = true;
            provider.ShowInterstitial(placement, shown =>
            {
                if (shown)
                    lastAdTime = Time.realtimeSinceStartup;

                endAd(AdType.Interstitial);

                if (onFinished != null) onFinished(shown);
            });
        }

        // Показывает рекламу с наградой. onFinished(true) только если игрок получил награду.
        public void ShowRewarded(string placement, Action<bool> onFinished)
        {
            if (provider == null || IsShowingAd || !provider.IsRewardedReady)
            {
                Debug.Log("[Ads] Реклама с наградой '" + placement + "' недоступна.");

                if (onFinished != null) onFinished(false);
                return;
            }

            IsShowingAd = true;
            provider.ShowRewarded(placement, rewarded =>
            {
                lastAdTime = Time.realtimeSinceStartup;   // после рекламы с наградой пауза до следующей рекламы тоже действует
                endAd(AdType.Rewarded);

                if (onFinished != null) onFinished(rewarded);
            });
        }

        public void ShowBanner()
        {
            if (provider != null)
                provider.ShowBanner();
        }

        public void HideBanner()
        {
            if (provider != null)
                provider.HideBanner();
        }

        void onAdDisplayed(AdType type)
        {
            if (Config.muteAudioDuringAd && !AudioListener.pause)
            {
                audioPausedByAd = true;
                AudioListener.pause = true;
            }

            if (AdStarted != null)
                AdStarted(type);
        }

        void endAd(AdType type)
        {
            if (!IsShowingAd)
                return;

            IsShowingAd = false;

            if (audioPausedByAd)
            {
                audioPausedByAd = false;
                AudioListener.pause = false;
            }

            if (AdFinished != null)
                AdFinished(type);
        }
    }
}
