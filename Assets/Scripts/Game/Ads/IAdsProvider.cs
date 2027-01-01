using System;

namespace com.FortunePunch.Ads
{
    // Источник рекламы для AdsManager (Appodeal или эмуляция). Провайдер сам грузит рекламу и подгружает
    // следующую после каждого показа, так что вызывающему достаточно проверить IsReady и вызвать Show.
    internal interface IAdsProvider
    {
        bool IsInterstitialReady { get; }
        bool IsRewardedReady { get; }

        void Initialize();

        // Окно согласия на рекламу (Google UMP) завершило работу: форму закрыли, она не требуется или запрос не удался.
        // Заставка при первом запуске ждёт этого, прежде чем показать игру
        bool ConsentDone { get; }

        // Ответ на запрос состояния согласия пришёл (успех или ошибка): если его нет слишком долго, заставка не ждёт форму
        bool ConsentInfoReceived { get; }

        // onClosed(true) - реклама была на экране и закрыта, onClosed(false) - показать не удалось
        void ShowInterstitial(string placement, Action<bool> onClosed);

        // onClosed(true) только если награда получена
        void ShowRewarded(string placement, Action<bool> onClosed);

        void ShowBanner();
        void HideBanner();

        // когда реклама реально появилась на экране
        event Action<AdType> AdDisplayed;
    }
}
