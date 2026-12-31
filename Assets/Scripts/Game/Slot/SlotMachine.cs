using System;
using System.Collections;
using UnityEngine;

namespace com.FortunePunch.Slot
{
    // Три барабана: символы выбираются заранее, барабаны останавливаются по очереди, в конце возвращается результат.
    // Ставки, награды и звуки сюда не входят: подписчики используют события.
    public sealed class SlotMachine : MonoBehaviour
    {
        [SerializeField] private SlotConfig config;
        [SerializeField] private ReelView[] reels;          // 3 штуки
        [SerializeField] private float firstStopDelay = 0.9f;
        [SerializeField] private float stopInterval = 0.45f;
        [SerializeField] private float resultDelay = 0.15f;

        private System.Random _rng = new();
        private bool _ready;
        private SlotSymbolConfig[] _line;

        public event Action SpinStarted;
        public event Action<int> ReelStopped;
        public event Action<SlotResult> SpinCompleted;

        public bool IsSpinning { get; private set; }
        public SlotConfig Config => config;

        private void Start() => EnsureReady();

        public void Setup(SlotConfig slotConfig, System.Random rng = null)
        {
            if (IsSpinning) return;
            config = slotConfig;
            if (rng != null) _rng = rng;
            _ready = false;
            EnsureReady();
        }

        // forced позволяет задать исход заранее (туториал, сервер, тесты)
        public bool Spin(Action<SlotResult> done = null, SlotSymbolConfig[] forced = null)
        {
            if (IsSpinning || !isActiveAndEnabled) return false;
            if (forced != null && forced.Length != reels.Length)
                throw new ArgumentException("Число символов должно совпадать с числом барабанов", nameof(forced));

            EnsureReady();
            _line = new SlotSymbolConfig[reels.Length];
            for (var i = 0; i < reels.Length; i++) _line[i] = forced != null ? forced[i] : config.RandomSymbol(_rng);

            IsSpinning = true;
            StartCoroutine(Run(done));
            return true;
        }

        private IEnumerator Run(Action<SlotResult> done)
        {
            foreach (var reel in reels) reel.Spin();
            SpinStarted?.Invoke();
            yield return new WaitForSeconds(firstStopDelay);

            var stopped = 0;
            for (var i = 0; i < reels.Length; i++)
            {
                var index = i;
                reels[i].Stop(_line[i], () =>
                {
                    stopped++;
                    ReelStopped?.Invoke(index);
                });
                yield return new WaitForSeconds(stopInterval);
            }

            while (stopped < reels.Length) yield return null;
            yield return new WaitForSeconds(resultDelay);

            IsSpinning = false;
            var result = SlotEvaluator.Evaluate(config, _line);
            done?.Invoke(result);
            SpinCompleted?.Invoke(result);
        }

        // выключение объекта обрывает корутину: ставим барабаны заново, чтобы автомат не завис в IsSpinning
        private void OnDisable()
        {
            if (!IsSpinning) return;
            StopAllCoroutines();
            IsSpinning = false;
            _ready = false;
        }

        private void OnEnable()
        {
            if (config != null && !_ready) EnsureReady();
        }

        private void EnsureReady()
        {
            if (_ready) return;
            foreach (var reel in reels) reel.Setup(config, _rng);
            _ready = true;
        }
    }
}
