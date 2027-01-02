using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;

namespace com.FortunePunch.MainMenu
{
    // Держит верхнюю панель в соответствии с PlayerBalance.
    public sealed class TopPanelController : IInitializable, IDisposable
    {
        private readonly TopPanelView _view;
        private readonly PlayerBalance _balance;
        private readonly EventBus _bus;
        private readonly DisposableBag _disposables = new();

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
        }

        public void Dispose() => _disposables.Dispose();

        private void Refresh()
        {
            var next = _balance.ExperienceToNextLevel;        // 0 - уровень максимальный
            _view.ShowLevel(_balance.Level, next > 0 ? (float)_balance.Experience / next : 1f);
            _view.ShowCoins(_balance.Coins);
            _view.ShowGems(_balance.Gems);
        }
    }
}
