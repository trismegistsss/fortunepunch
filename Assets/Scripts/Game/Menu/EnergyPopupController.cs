using System;
using com.FortunePunch.Ads;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using UnityEngine;

namespace com.FortunePunch.MainMenu
{
    // Деление энергии за рекламу с наградой: не больше трёх раз за запуск и не чаще раза в 10 минут.
    public sealed class EnergyPopupController : IInitializable, ITickable, IDisposable
    {
        private const int MaxPerLaunch = 3;
        private const float MinInterval = 600f;

        private static int _watched;
        private static float _lastWatch = -MinInterval;

        private readonly EnergyPopupView _view;
        private readonly PlayerBalance _balance;
        private readonly int _segment;
        private readonly int _secondsPerUnit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLimits()
        {
            _watched = 0;
            _lastWatch = -MinInterval;
        }

        public EnergyPopupController(EnergyPopupView view, PlayerBalance balance, int segment, int secondsPerUnit)
        {
            _view = view;
            _balance = balance;
            _segment = segment;
            _secondsPerUnit = secondsPerUnit;
        }

        public void Initialize()
        {
            _view.WatchClicked += Watch;
            _view.CloseClicked += Close;
        }

        public void Dispose()
        {
            _view.WatchClicked -= Watch;
            _view.CloseClicked -= Close;
        }

        public void Open()
        {
            _view.SetOpen(true);
            Tick();
        }

        public void Tick()
        {
            if (!_view.IsOpen) return;

            var left = _balance.TimeToNextEnergy;
            // до целого деления, а не до следующей единицы
            var full = left + TimeSpan.FromSeconds((_segment - 1 - _balance.Energy % _segment) * _secondsPerUnit);
            var text = left > TimeSpan.Zero
                ? $"Деление через {(int)full.TotalMinutes}:{full.Seconds:00}"
                : "Энергия восстановлена";

            var wait = _lastWatch + MinInterval - Time.realtimeSinceStartup;
            var limit = _watched >= MaxPerLaunch;
            if (limit) text += "\nЛимит рекламы исчерпан";
            else if (wait > 0f) text += $"\nСледующая реклама через {(int)wait / 60}:{(int)wait % 60:00}";

            _view.Show(text, !limit && wait <= 0f && _balance.Energy < _balance.MaxEnergy);
        }

        private void Watch()
        {
            AdsManager.Instance.ShowRewarded(AdPlacements.Energy, rewarded =>
            {
                if (!rewarded) return;
                _watched++;
                _lastWatch = Time.realtimeSinceStartup;
                _balance.AddEnergy(_segment);
                Close();
            });
        }

        private void Close()
        {
            if (_view != null) _view.SetOpen(false);
        }
    }
}
