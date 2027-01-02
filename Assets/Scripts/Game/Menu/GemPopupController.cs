using System;
using com.FortunePunch.Ads;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using com.FortunePunch.UI;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Пополнение кристаллов: реклама с наградой (не больше трёх раз за запуск и не чаще раза в 10 минут)
    // и обмен монет.
    public sealed class GemPopupController : IInitializable, ITickable, IDisposable
    {
        private const int MaxPerLaunch = 3;
        private const float MinInterval = 600f;

        private static int _watched;
        private static float _lastWatch = -MinInterval;

        private readonly Window<GemPopupView> _window;
        private readonly Button _openButton;
        private readonly PlayerBalance _balance;
        private readonly BalanceConfig _config;
        private readonly EventBus _bus;
        private readonly DisposableBag _disposables = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLimits()
        {
            _watched = 0;
            _lastWatch = -MinInterval;
        }

        public GemPopupController(GemPopupView view, Button openButton, PlayerBalance balance, BalanceConfig config,
            EventBus bus)
        {
            _window = new Window<GemPopupView>(view, window =>
            {
                window.WatchClicked += Watch;
                window.CloseClicked += Close;
                window.ExchangeClicked += Exchange;
            });
            _openButton = openButton;
            _balance = balance;
            _config = config;
            _bus = bus;
        }

        public void Initialize()
        {
            _openButton.onClick.AddListener(Open);
            _bus.Subscribe<BalanceChangedSignal>(_ => Tick()).AddTo(_disposables);
        }

        public void Dispose()
        {
            if (_openButton != null) _openButton.onClick.RemoveListener(Open);
            _disposables.Dispose();
        }

        public void Open()
        {
            _window.Open();
            Tick();
        }

        public void Tick()
        {
            var view = _window.View;
            if (view == null) return;

            var wait = _lastWatch + MinInterval - Time.realtimeSinceStartup;
            var limit = _watched >= MaxPerLaunch;
            var left = _balance.ExchangesLeft;

            var text = limit ? "Лимит рекламы исчерпан"
                : wait > 0f ? $"Следующая реклама через {(int)wait / 60}:{(int)wait % 60:00}"
                : "Кристаллы нужны для ставок в бою";
            text += left > 0 ? $"\nОбменов на сегодня: {left}" : "\nОбмен будет доступен завтра";

            view.Show(text, $"+{_config.rewardedGems} ЗА РЕКЛАМУ", !limit && wait <= 0f);
            for (var i = 0; i < view.ExchangeCount; i++)
            {
                var shown = i < _config.exchange.Count;
                var offer = shown ? _config.exchange[i] : default;
                view.ShowExchange(i, shown ? $"{offer.coins} МОНЕТ  →  {offer.gems}" : null,
                    left > 0 && _balance.Coins >= offer.coins);
            }
        }

        private void Watch()
        {
            AdsManager.Instance.ShowRewarded(AdPlacements.Gems, rewarded =>
            {
                if (!rewarded) return;
                _watched++;
                _lastWatch = Time.realtimeSinceStartup;
                _balance.Add(CurrencyType.Gems, _config.rewardedGems);
                Close();
            });
        }

        private void Exchange(int index)
        {
            if (index < _config.exchange.Count) _balance.TryExchange(_config.exchange[index]);
        }

        private void Close() => _window.Close();
    }
}
