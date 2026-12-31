using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace com.Modules.UIModule
{
    public class UISubstrate : MonoBehaviour
    {
        [Header("Elements")]
        [SerializeField] private Image _blackImage;

        private Tween _tween;
        private bool _initialized;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void InitializeIfNeeded()
        {
            if (_initialized) return;

            if (_blackImage == null) _blackImage = GetComponent<Image>();

            SetImageAlpha(1f);
            _initialized = true;
        }

        private void OnDestroy()
        {
            _tween?.Kill();
        }

        public void ResetView()
        {
            SetImageAlpha(0f);
        }

        public void ShowSubstrate(bool show, bool alphaZero = false)
        {
            _tween?.Kill();

            if (show)
            {
                float targetAlpha = alphaZero ? 0f : 0.5f;
                _tween = _blackImage.DOFade(targetAlpha, 0.25f).SetEase(Ease.Linear).Play();
            }
            else
            {
                _tween = _blackImage.DOFade(0f, 0.25f).SetEase(Ease.Linear).Play();
            }
        }

        public void BlackSubstrate(bool show, Action onComplete = null)
        {
            InitializeIfNeeded();

            if (_blackImage == null)
            {
                Debug.LogError("[UISubstrate] BlackSubstrate: _blackImage is still null after init attempt.");
                onComplete?.Invoke();
                return;
            }

            _tween?.Kill();

            if (show)
            {
                _tween = _blackImage.DOFade(1f, 0.5f).SetEase(Ease.Linear)
                    .OnComplete(() => onComplete?.Invoke()).Play();
            }
            else
            {
                _tween = _blackImage.DOFade(0f, 0.5f).SetEase(Ease.Linear)
                    .OnComplete(() => onComplete?.Invoke()).Play();
            }
        }

        /// <summary>
        /// Вспышка цветом на весь экран — молния сценария, а не затемнение сцены.
        ///
        /// Подложка на сцене одна, и ею же гасят экран на переходах, поэтому по окончании
        /// вспышки цвет и альфа возвращаются к исходному чёрному прозрачному: иначе
        /// следующий <see cref="BlackSubstrate"/> затемнил бы экран не в чёрный, а в цвет вспышки.
        /// </summary>
        /// <param name="color">Цвет вспышки. Альфа берётся из <paramref name="peakAlpha"/>.</param>
        /// <param name="duration">Общая длительность вспышки, секунды.</param>
        /// <param name="flashes">Сколько раз мигнуть за эту длительность. Меньше 1 — один раз.</param>
        /// <param name="peakAlpha">Насколько плотно закрывать экран на пике каждого мига.</param>
        /// <param name="onComplete">Вызывается после последнего мига.</param>
        public void Flash(Color color, float duration, int flashes = 3, float peakAlpha = 1f,
            Action onComplete = null)
        {
            InitializeIfNeeded();

            if (_blackImage == null)
            {
                Debug.LogError("[UISubstrate] Flash: _blackImage is still null after init attempt.");
                onComplete?.Invoke();
                return;
            }

            _tween?.Kill();

            int count = Mathf.Max(1, flashes);
            // Один миг = вспышка + затухание. Затухание длиннее: так миг читается молнией,
            // а не ровным морганием.
            float slot = Mathf.Max(0.01f, duration) / count;
            float peak = Mathf.Clamp01(peakAlpha);

            color.a = 0f;
            _blackImage.color = color;

            Sequence sequence = DOTween.Sequence();

            for (int i = 0; i < count; i++)
            {
                sequence.Append(_blackImage.DOFade(peak, slot * 0.35f).SetEase(Ease.OutQuad));
                sequence.Append(_blackImage.DOFade(0f, slot * 0.65f).SetEase(Ease.InQuad));
            }

            sequence.OnComplete(() =>
            {
                // Возвращаем чёрный прозрачный — состояние, в котором подложку ждут все
                // остальные её пользователи.
                SetImageAlpha(0f);
                onComplete?.Invoke();
            });

            _tween = sequence.Play();
        }

        public void SetBlackInstant()
        {
            _tween?.Kill();
            SetImageAlpha(1f);
        }

        public void SetCamera()
        {
            if (!UIConfig.IS_CAMERA_SPACE) return;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = UIInfo.UICamera;
        }

        public void SetSortOrder(int order)
        {
            GetComponent<Canvas>().sortingOrder = order;
        }

        private void SetImageAlpha(float alpha)
        {
            if (_blackImage != null)
                _blackImage.color = new Color(0, 0, 0, alpha);
        }
    }
}
