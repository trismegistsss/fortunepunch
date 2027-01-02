using System;
using com.FortunePunch.Core;
using com.FortunePunch.Data;
using com.FortunePunch.Progress;
using com.FortunePunch.UI;
using UnityEngine.UI;

namespace com.FortunePunch.Wheel
{
    // Кнопка колеса на главной видна, только пока есть бесплатное вращение или билеты (GDD).
    // Платные вращения доступны в уже открытом окне.
    public sealed class WheelController : IInitializable, ITickable, IDisposable
    {
        private static readonly string[] PerkNames = { "обычный", "редкий", "эпический", "легендарный" };

        private readonly Window<WheelView> _window;
        private readonly Button _open;
        private readonly WheelService _wheel;

        private readonly TaskService _tasks;

        public WheelController(WheelView view, Button open, WheelService wheel, TaskService tasks)
        {
            _tasks = tasks;
            _window = new Window<WheelView>(view, window =>
            {
                window.SpinClicked += Spin;
                window.CloseClicked += Close;
                window.SetSectors(_wheel.Sectors);
                window.ShowResult("");
            });
            _open = open;
            _wheel = wheel;
        }

        public void Initialize()
        {
            _open.onClick.AddListener(Open);
            _open.gameObject.SetActive(_wheel.HasFreeSpins);
        }

        public void Dispose()
        {
            if (_open != null) _open.onClick.RemoveListener(Open);
        }

        public void Tick()
        {
            if (_open == null) return;

            if (_open.gameObject.activeSelf != _wheel.HasFreeSpins) _open.gameObject.SetActive(_wheel.HasFreeSpins);
            if (_window.IsOpen) Refresh();
        }

        private void Open()
        {
            _window.Open();
            Refresh();
        }

        private void Close()
        {
            if (!_window.View.Spinning) _window.Close();
        }

        private void Spin()
        {
            var view = _window.View;
            if (view == null || view.Spinning || !_wheel.TrySpin(out var sector)) return;

            var prize = _wheel.Sectors[sector];
            view.ShowResult("");
            view.Spin(sector, () =>
            {
                _wheel.Claim();
                _tasks.Track(TaskMetric.WheelSpins);
                view.ShowResult("Выигрыш: " + Describe(prize));
            });
        }

        private void Refresh()
        {
            var left = _wheel.UntilFree;
            var status = _wheel.FreeAvailable ? "Бесплатное вращение!"
                : _wheel.Tickets > 0 ? $"Билетов: {_wheel.Tickets}"
                : $"Бесплатное через {(int)left.TotalHours}:{left.Minutes:00}:{left.Seconds:00}";
            _window.View.Show(status, _wheel.HasFreeSpins ? "КРУТИТЬ" : $"КРУТИТЬ: {_wheel.Price}", _wheel.CanSpin);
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
