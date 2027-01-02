using System;
using com.FortunePunch.Core;
using com.FortunePunch.Data;
using UnityEngine.UI;

namespace com.FortunePunch.Wheel
{
    // Кнопка колеса на главной видна, только пока есть бесплатное вращение или билеты (GDD).
    // Платные вращения доступны в уже открытом окне.
    public sealed class WheelController : IInitializable, ITickable, IDisposable
    {
        private static readonly string[] PerkNames = { "обычный", "редкий", "эпический", "легендарный" };

        private readonly WheelView _view;
        private readonly Button _open;
        private readonly WheelService _wheel;

        public WheelController(WheelView view, Button open, WheelService wheel)
        {
            _view = view;
            _open = open;
            _wheel = wheel;
        }

        public void Initialize()
        {
            _open.onClick.AddListener(Open);
            _view.SpinClicked += Spin;
            _view.CloseClicked += Close;
            _view.SetSectors(_wheel.Sectors);
            _open.gameObject.SetActive(_wheel.HasFreeSpins);
        }

        public void Dispose()
        {
            if (_open != null) _open.onClick.RemoveListener(Open);
            _view.SpinClicked -= Spin;
            _view.CloseClicked -= Close;
        }

        public void Tick()
        {
            if (_open == null || _view == null) return;

            if (_open.gameObject.activeSelf != _wheel.HasFreeSpins) _open.gameObject.SetActive(_wheel.HasFreeSpins);
            if (_view.IsOpen) Refresh();
        }

        private void Open()
        {
            _view.ShowResult("");
            _view.SetOpen(true);
            Refresh();
        }

        private void Close()
        {
            if (!_view.Spinning) _view.SetOpen(false);
        }

        private void Spin()
        {
            if (_view.Spinning || !_wheel.TrySpin(out var sector)) return;

            var prize = _wheel.Sectors[sector];
            _view.ShowResult("");
            _view.Spin(sector, () =>
            {
                _wheel.Claim();
                _view.ShowResult("Выигрыш: " + Describe(prize));
            });
        }

        private void Refresh()
        {
            var left = _wheel.UntilFree;
            var status = _wheel.FreeAvailable ? "Бесплатное вращение!"
                : _wheel.Tickets > 0 ? $"Билетов: {_wheel.Tickets}"
                : $"Бесплатное через {(int)left.TotalHours}:{left.Minutes:00}:{left.Seconds:00}";
            _view.Show(status, _wheel.HasFreeSpins ? "КРУТИТЬ" : $"КРУТИТЬ: {_wheel.Price}", _wheel.CanSpin);
        }

        private static string Describe(WheelSector prize)
        {
            var rarity = WheelService.PerkRarity(prize.itemId);
            if (rarity >= 0) return $"перк ({PerkNames[rarity]})";
            if (prize.itemId.StartsWith("coin")) return $"{prize.amount} монет";
            if (prize.itemId.StartsWith("gem")) return $"{prize.amount} кристаллов";
            return "зелье восстановления";
        }
    }
}
