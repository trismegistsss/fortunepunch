using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;

namespace com.FortunePunch.MainMenu
{
    // Держит верхнюю панель в соответствии с PlayerBalance.
    public sealed class TopPanelController : IInitializable, ITickable, IDisposable
    {
        private readonly TopPanelView _view;
        private readonly PlayerBalance _balance;
        private readonly EventBus _bus;
        private readonly DisposableBag _disposables = new();
        private int _shownSeconds = -1;

        public TopPanelController(TopPanelView view, PlayerBalance balance, EventBus bus)
        {
            _view = view;
            _balance = balance;
            _bus = bus;
        }

        public void Initialize()
        {
            _bus.Subscribe<BalanceChangedSignal>(_ => Refresh()).AddTo(_disposables);
            Refresh();
            Tick();
        }

        // таймер перерисовывается раз в секунду
        public void Tick()
        {
            var left = _balance.TimeToNextEnergy;
            var seconds = (int)Math.Ceiling(left.TotalSeconds);
            if (seconds == _shownSeconds) return;

            _shownSeconds = seconds;
            _view.ShowTimer(left);
        }

        public void Dispose() => _disposables.Dispose();

        private void Refresh()
        {
            var next = _balance.ExperienceToNextLevel;        // 0 - уровень максимальный
            _view.ShowLevel(_balance.Level, next > 0 ? (float)_balance.Experience / next : 1f);
            _view.ShowCoins(_balance.Coins);
            _view.ShowEnergy(_balance.Energy, _balance.MaxEnergy);
        }
    }
}
