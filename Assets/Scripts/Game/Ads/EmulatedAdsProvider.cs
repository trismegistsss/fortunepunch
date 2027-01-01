using System;
using System.Collections;
using UnityEngine;

namespace com.FortunePunch.Ads
{
    // Фальшивая реклама для проверки без сети: "загружает" рекламу за emulatedLoadTime с шансом emulatedFillRate
    // и показывает её полноэкранной заглушкой EmulatedAdView. Работает в реальном времени - игра при показе обычно на паузе.
    internal sealed class EmulatedAdsProvider : IAdsProvider
    {
        const float RetryDelay = 3f;

        readonly MonoBehaviour host;
        readonly AdsConfig config;

        public bool IsInterstitialReady { get; private set; }
        public bool IsRewardedReady { get; private set; }

        // у фальшивой рекламы нет окна согласия
        public bool ConsentDone { get { return true; } }
        public bool ConsentInfoReceived { get { return true; } }

        public event Action<AdType> AdDisplayed;

        public EmulatedAdsProvider(MonoBehaviour host, AdsConfig config)
        {
            this.host = host;
            this.config = config;
        }

        public void Initialize()
        {
            Debug.Log("[Ads] Режим эмуляции - реклама это фальшивая заглушка TEST AD.");
            host.StartCoroutine(load(AdType.Interstitial));
            host.StartCoroutine(load(AdType.Rewarded));
        }

        public void ShowInterstitial(string placement, Action<bool> onClosed)
        {
            if (!IsInterstitialReady)
            {
                if (onClosed != null) onClosed(false);
                return;
            }

            IsInterstitialReady = false;
            show(AdType.Interstitial, placement, config.emulatedInterstitialDuration, config.emulatedInterstitialSkipAfter, onClosed);
        }

        public void ShowRewarded(string placement, Action<bool> onClosed)
        {
            if (!IsRewardedReady)
            {
                if (onClosed != null) onClosed(false);
                return;
            }

            IsRewardedReady = false;
            // с наградой: крестик закрывает в любой момент, но награда - только после полного просмотра
            show(AdType.Rewarded, placement, config.emulatedRewardedDuration, 0f, onClosed);
        }

        public void ShowBanner() { }
        public void HideBanner() { }

        void show(AdType type, string placement, float duration, float skipAfter, Action<bool> onClosed)
        {
            // AdDisplayed раньше открытия окна: заглушка закрывается синхронно, и если сообщить о показе после, AdsManager
            // ставил звук на паузу уже после закрытия и никто её не снимал (после рекламы за энергию пропадал звук).
            Debug.Log("[Ads] Фальшивая реклама " + type + " '" + placement + "' показана.");

            if (AdDisplayed != null)
                AdDisplayed(type);

            EmulatedAd.Open(type, placement, duration, skipAfter, completed =>
            {
                Debug.Log("[Ads] Фальшивая реклама " + type + " '" + placement + "' закрыта (досмотрена: " + completed + ").");
                host.StartCoroutine(load(type));

                // межстраничная считается показанной как бы её ни закрыли; с наградой - только если досмотрена
                if (onClosed != null)
                    onClosed(type == AdType.Interstitial || completed);
            });
        }

        IEnumerator load(AdType type)
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(config.emulatedLoadTime);

                if (UnityEngine.Random.value <= config.emulatedFillRate)
                {
                    if (type == AdType.Interstitial) IsInterstitialReady = true;
                    else IsRewardedReady = true;

                    Debug.Log("[Ads] Фальшивая реклама " + type + " загружена.");
                    yield break;
                }

                Debug.Log("[Ads] Фальшивая реклама " + type + " не загрузилась (нет показа), повтор через " + RetryDelay + " с.");
                yield return new WaitForSecondsRealtime(RetryDelay);
            }
        }
    }

    // Фальшивая реклама для редактора: пишет в лог и сразу считается досмотренной.
    internal static class EmulatedAd
    {
        public static void Open(AdType type, string placement, float duration, float skipAfter, Action<bool> onClosed)
        {
            Debug.Log("[EmulatedAd] " + type + " '" + placement + "'");
            onClosed?.Invoke(true);
        }
    }
}
