using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AppodealAds.Unity.Api;
using AppodealAds.Unity.Common;
using AppodealStack.Cmp;
using UnityEngine;
using com.FortunePunch.Legal;

namespace com.FortunePunch.Ads
{
    // Настоящая реклама через Appodeal. Инициализирует SDK ключом приложения из AdsConfig, автокэш Appodeal держит
    // загруженными межстраничную и рекламу с наградой (баннер - если включён в AdsConfig).
    // Колбэки Appodeal приходят из нативного потока Android/iOS, поэтому все они складываются в очередь и разбираются
    // в основном потоке Unity (иначе нельзя трогать UI и Unity API).
    internal sealed class AppodealAdsProvider : IAdsProvider,
        IAppodealInitializationListener, IInterstitialAdListener, IRewardedVideoAdListener, IBannerAdListener
    {
        const string DefaultPlacement = "default";

        readonly MonoBehaviour host;
        readonly AdsConfig config;
        readonly ConcurrentQueue<Action> mainThread = new ConcurrentQueue<Action>();

        bool initialized;
        bool sdkStarted;
        string appKey;
        bool bannerWanted;
        bool bannerShown;

        Action<bool> interstitialClosed;
        Action<bool> rewardedClosed;
        bool rewardEarned;

        public event Action<AdType> AdDisplayed;

        // Окно согласия завершило работу (форму закрыли, она не нужна или запрос не удался): см. IAdsProvider.ConsentDone
        public bool ConsentDone { get; private set; }
        public bool ConsentInfoReceived { get; private set; }

        public bool IsInterstitialReady { get { return initialized && Appodeal.isLoaded(Appodeal.INTERSTITIAL); } }
        public bool IsRewardedReady { get { return initialized && Appodeal.isLoaded(Appodeal.REWARDED_VIDEO); } }

        public AppodealAdsProvider(MonoBehaviour host, AdsConfig config)
        {
            this.host = host;
            this.config = config;
        }

    public void Initialize()
        {
            string key = config.AppodealAppKey;

            if (string.IsNullOrEmpty(key))
            {
                Debug.LogWarning("[Ads] Appodeal: в AdsConfig не задан ключ приложения (App Key) - реклама не запущена.");
                ConsentDone = true;
                ConsentInfoReceived = true;
                return;
            }

            host.StartCoroutine(pump());
            startConsent(key);

            // Ответ игрока нужно передать до initialize. При первом запуске его ещё нет (наше окно открывается после заставки):
            // реклама ждёт ответа. Позже ответ меняют кнопкой PRIVACY.
            appKey = key;
            AdConsent.Changed += onConsentChanged;

            if (AdConsent.IsDecided)
                startSdk();
            else
                AdsDebugOverlay.Add("Appodeal: ждём ответ игрока");
        }

    void onConsentChanged()
        {
            if (sdkStarted)
                applyPersonalization();
            else
                startSdk();
        }

        void startSdk()
        {
            sdkStarted = true;

            Appodeal.setTesting(config.appodealTestMode);
            Appodeal.setLogLevel(config.appodealVerboseLogging ? Appodeal.LogLevel.Verbose : Appodeal.LogLevel.None);

            Appodeal.setInterstitialCallbacks(this);
            Appodeal.setRewardedVideoCallbacks(this);
            Appodeal.setBannerCallbacks(this);

            applyPersonalization();

            int types = Appodeal.INTERSTITIAL | Appodeal.REWARDED_VIDEO;
            if (config.showBanner)
                types |= Appodeal.BANNER;

            AdsDebugOverlay.Add("Appodeal: initialize");
            Appodeal.initialize(appKey, types, this);
        }

        // Отказ в нашем окне ("No personalized ads") - реклама без персонализации. В плагине Unity такого метода нет,
        // вызываем нативный Appodeal.setNonPersonalized (есть с SDK 4.3.0)
        static void applyPersonalization()
        {
            bool nonPersonalized = !AdConsent.IsGranted;
            AdsDebugOverlay.Add("Appodeal: персонализация " + (nonPersonalized ? "выключена" : "разрешена"));

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var appodeal = new AndroidJavaClass("com.appodeal.ads.Appodeal"))
                    appodeal.CallStatic("setNonPersonalized", nonPersonalized);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ads] Appodeal: setNonPersonalized не выполнен: " + e.Message);
            }
#endif
        }


        // Хэш этого устройства для тестового режима Google UMP: MD5 от Android ID в верхнем регистре
        static string thisDeviceHash()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (AndroidJavaClass secure = new AndroidJavaClass("android.provider.Settings$Secure"))
                {
                    string id = secure.CallStatic<string>("getString", resolver, "android_id");

                    if (string.IsNullOrEmpty(id))
                        return null;

                    using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
                    {
                        byte[] hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(id));
                        System.Text.StringBuilder sb = new System.Text.StringBuilder();

                        foreach (byte b in hash)
                            sb.Append(b.ToString("X2"));

                        return sb.ToString();
                    }
                }
            }
            catch (Exception)
            {
                return null;
            }
#else
            return null;
#endif
        }

        // Окно согласия (Google UMP через CMP Appodeal): явно запрашиваем состояние и показываем форму, если она нужна
        // (только ЕС / Великобритания / Швейцария). Для проверки из других стран в Development-сборке можно имитировать ЕС.
        // Все шаги пишутся в лог и в экранный лог Development-сборки.
        void startConsent(string key)
        {
            if (Application.isEditor)
            {
                ConsentDone = true;
                ConsentInfoReceived = true;
                return;
            }

            try
            {
                IConsentManager manager = ConsentManager.Instance;

                if (config.appodealForceEeaConsent && Debug.isDebugBuild)
                {
                    // Google UMP применяет имитацию региона только к тестовым устройствам: добавляем это устройство
                    // (хэш = MD5 от Android ID, верхний регистр, тот же, что UMP пишет в системный лог)
                    List<string> devices = new List<string>(config.appodealConsentTestDeviceIds ?? new string[0]);
                    string self = thisDeviceHash();

                    if (!string.IsNullOrEmpty(self) && !devices.Contains(self))
                        devices.Add(self);

                    manager.SetDebugSettings(new ConsentDebugSettings
                    {
                        Geography = ConsentDebugGeography.Eea,
                        TestDeviceIds = devices
                    });
                    AdsDebugOverlay.Add("CMP: имитация ЕС включена, устройство " + (string.IsNullOrEmpty(self) ? "?" : self));
                }

                manager.OnConsentInfoUpdateSucceeded += (s, e) => post(() =>
                {
                    ConsentInfoReceived = true;
                    AdsDebugOverlay.Add("CMP: данные получены, статус " + manager.ConsentStatus);
                    manager.LoadAndShowConsentFormIfRequired();

                    // форма не требуется (не ЕС или ответ уже есть) - ждать нечего; иначе ждём, пока её закроют
                    if (manager.ConsentStatus != ConsentStatus.Required)
                        ConsentDone = true;
                });
                manager.OnConsentInfoUpdateFailed += (s, e) => post(() =>
                {
                    AdsDebugOverlay.Add("CMP: ОШИБКА запроса " + e.Cause);
                    ConsentInfoReceived = true;
                    ConsentDone = true;
                });
                manager.OnConsentFormLoadFailed += (s, e) => post(() =>
                {
                    AdsDebugOverlay.Add("CMP: форма не загрузилась");
                    ConsentDone = true;
                });
                manager.OnConsentFormLoadSucceeded += (s, e) => post(() => AdsDebugOverlay.Add("CMP: форма загружена"));
                manager.OnConsentFormDismissed += (s, e) => post(() =>
                {
                    AdsDebugOverlay.Add("CMP: форма закрыта, статус " + manager.ConsentStatus + (e.Error.HasValue ? ", ошибка " + e.Error : ""));
                    ConsentDone = true;
                });

                manager.RequestConsentInfoUpdate(new ConsentInfoParameters
                {
                    AppKey = key,
                    IsUnderAgeToConsent = false,
                    Sdk = "Appodeal",
                    SdkVersion = Appodeal.getNativeSDKVersion()
                });
                AdsDebugOverlay.Add("CMP: запрос отправлен");
            }
            catch (Exception e)
            {
                ConsentDone = true;
                ConsentInfoReceived = true;
                AdsDebugOverlay.Add("CMP: исключение " + e.Message);
                Debug.LogWarning("[Ads] CMP: " + e);
            }
        }

        // Разбор очереди колбэков в основном потоке
        IEnumerator pump()
        {
            while (true)
            {
                Action action;
                while (mainThread.TryDequeue(out action))
                    action();

                yield return null;
            }
        }

        void post(Action action)
        {
            mainThread.Enqueue(action);
        }

        string placementName(string placement)
        {
            return config.appodealUsePlacements && !string.IsNullOrEmpty(placement) ? placement : DefaultPlacement;
        }

        // ------------------------------------------------------------------------------------
        // Показ
        // ------------------------------------------------------------------------------------

        public void ShowInterstitial(string placement, Action<bool> onClosed)
        {
            if (!IsInterstitialReady)
            {
                if (onClosed != null) onClosed(false);
                return;
            }

            interstitialClosed = onClosed;

            if (!Appodeal.show(Appodeal.INTERSTITIAL, placementName(placement)))
                finishInterstitial(false);
        }

        public void ShowRewarded(string placement, Action<bool> onClosed)
        {
            if (!IsRewardedReady)
            {
                if (onClosed != null) onClosed(false);
                return;
            }

            rewardedClosed = onClosed;
            rewardEarned = false;

            if (!Appodeal.show(Appodeal.REWARDED_VIDEO, placementName(placement)))
                finishRewarded(false);
        }

        public void ShowBanner()
        {
            bannerWanted = true;
            showBannerIfPossible();
        }

        public void HideBanner()
        {
            bannerWanted = false;

            if (initialized && bannerShown)
            {
                Appodeal.hide(Appodeal.BANNER);
                bannerShown = false;
            }
        }

        void showBannerIfPossible()
        {
            if (!initialized || !bannerWanted || bannerShown || !config.showBanner)
                return;

            bannerShown = Appodeal.show(Appodeal.BANNER_BOTTOM, placementName(AdPlacements.GameOver));
        }

        void finishInterstitial(bool shown)
        {
            Action<bool> callback = interstitialClosed;
            interstitialClosed = null;

            if (callback != null)
                callback(shown);
        }

        void finishRewarded(bool rewarded)
        {
            Action<bool> callback = rewardedClosed;
            rewardedClosed = null;
            rewardEarned = false;

            if (callback != null)
                callback(rewarded);
        }

        void raiseDisplayed(AdType type)
        {
            if (AdDisplayed != null)
                AdDisplayed(type);
        }

        // ------------------------------------------------------------------------------------
        // Колбэки Appodeal (нативный поток): только кладём работу в очередь основного потока
        // ------------------------------------------------------------------------------------

        public void onInitializationFinished(List<string> errors)
        {
            post(() =>
            {
                initialized = true;
                AdsDebugOverlay.Add("Appodeal: инициализирован");

                if (errors != null && errors.Count > 0)
                    Debug.LogWarning("[Ads] Appodeal: инициализация с ошибками: " + string.Join("; ", errors));
                else
                    Debug.Log("[Ads] Appodeal инициализирован.");

                showBannerIfPossible();
            });
        }

        public void onInterstitialLoaded(bool isPrecache) { post(() => AdsDebugOverlay.Add("Appodeal: межстраничная загружена")); }
        public void onInterstitialFailedToLoad() { post(() => AdsDebugOverlay.Add("Appodeal: межстраничная НЕ загрузилась")); }
        public void onInterstitialShowFailed() { post(() => finishInterstitial(false)); }
        public void onInterstitialShown() { post(() => raiseDisplayed(AdType.Interstitial)); }
        public void onInterstitialClosed() { post(() => finishInterstitial(true)); }
        public void onInterstitialClicked() { }
        public void onInterstitialExpired() { }

        public void onRewardedVideoLoaded(bool precache) { post(() => Debug.Log("[Ads] Appodeal: реклама с наградой загружена.")); }
        public void onRewardedVideoFailedToLoad() { post(() => Debug.Log("[Ads] Appodeal: реклама с наградой не загрузилась.")); }
        public void onRewardedVideoShowFailed() { post(() => finishRewarded(false)); }
        public void onRewardedVideoShown() { post(() => raiseDisplayed(AdType.Rewarded)); }
        public void onRewardedVideoFinished(double amount, string name) { post(() => rewardEarned = true); }
        public void onRewardedVideoClosed(bool finished) { post(() => finishRewarded(finished || rewardEarned)); }
        public void onRewardedVideoExpired() { }
        public void onRewardedVideoClicked() { }

        public void onBannerLoaded(int height, bool isPrecache) { }
        public void onBannerFailedToLoad() { }
        public void onBannerShown() { }
        public void onBannerShowFailed() { post(() => bannerShown = false); }
        public void onBannerClicked() { }
        public void onBannerExpired() { }
    }
}
