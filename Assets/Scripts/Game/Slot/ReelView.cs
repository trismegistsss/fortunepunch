using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Slot
{
    // Один барабан: ячейки идут по кругу внутри маски, видна центральная. Вращение вниз; при остановке нужный символ
    // выходит сверху и встаёт в центр с небольшим отскоком.
    public sealed class ReelView : MonoBehaviour
    {
        [SerializeField] private RectTransform strip;
        [SerializeField] private Image[] cells;             // минимум 4
        [SerializeField] private float pitch = 230f;
        [SerializeField] private float speed = 2600f;
        [SerializeField] private float punch = 28f;

        private SlotConfig _config;
        private System.Random _rng;
        private float _position;                            // сдвиг ленты вниз
        private bool _stopRequested;
        private SlotSymbolConfig _forced;
        private int _forcedCell = -1;
        private Action _onStopped;
        private float[] _before;

        public bool IsSpinning { get; private set; }

        public void Setup(SlotConfig config, System.Random rng)
        {
            _config = config;
            _rng = rng;
            _position = 0f;
            IsSpinning = false;
            foreach (var cell in cells) cell.sprite = config.RandomSymbol(rng).sprite;
            Layout();
        }

        public void Spin()
        {
            if (_config == null) throw new InvalidOperationException($"{name}: сначала вызовите Setup");
            IsSpinning = true;
            _stopRequested = false;
            _forcedCell = -1;
        }

        // result появится в ячейке, которая следующей уйдёт на верх ленты
        public void Stop(SlotSymbolConfig result, Action stopped)
        {
            if (!IsSpinning) return;
            _forced = result;
            _stopRequested = true;
            _onStopped = stopped;
        }

        private void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            // шаг не больше ячейки, иначе на просадке кадра можно проскочить нужный символ
            var distance = speed * deltaTime;
            while (IsSpinning && distance > 0f)
            {
                var step = Mathf.Min(distance, pitch * 0.5f);
                distance -= step;
                Step(step);
            }
        }

        private void Step(float step)
        {
            if (_before == null || _before.Length != cells.Length) _before = new float[cells.Length];
            for (var i = 0; i < cells.Length; i++) _before[i] = CellY(i);
            _position += step;

            for (var i = 0; i < cells.Length; i++)
            {
                if (CellY(i) <= _before[i] + pitch) continue;       // ячейка не перескочила наверх

                if (_stopRequested && _forcedCell < 0)
                {
                    cells[i].sprite = _forced.sprite;
                    _forcedCell = i;
                }
                else cells[i].sprite = _config.RandomSymbol(_rng).sprite;
            }

            if (_forcedCell >= 0 && CellY(_forcedCell) <= 0f) Finish();
            else Layout();
        }

        // ячейка i лежит на y = ((i*pitch - position) mod span) - 2*pitch
        private float CellY(int i) =>
            Mathf.Repeat(i * pitch - _position + 2f * pitch, cells.Length * pitch) - 2f * pitch;

        private void Layout()
        {
            for (var i = 0; i < cells.Length; i++)
                cells[i].rectTransform.anchoredPosition = new Vector2(0f, CellY(i));
        }

        private void Finish()
        {
            _position += CellY(_forcedCell);        // ровно в центр
            IsSpinning = false;
            Layout();

            if (Application.isPlaying && strip != null)
            {
                strip.DOKill();
                strip.anchoredPosition = Vector2.zero;
                strip.DOPunchAnchorPos(new Vector2(0f, -punch), 0.3f, 8, 0.6f).SetLink(gameObject);
            }

            var callback = _onStopped;
            _onStopped = null;
            callback?.Invoke();
        }
    }
}
