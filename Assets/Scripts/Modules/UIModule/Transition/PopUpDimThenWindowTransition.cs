using DG.Tweening;
using UnityEngine;

namespace com.Modules.UIModule
{
    /// <summary>
    /// Переход для попапов, у которых внутри Content лежат ОТДЕЛЬНО затемнение и окно:
    ///
    ///     Content
    ///     ├── Dim      — затемнение на весь экран
    ///     └── Window   — само окно
    ///
    /// Базовый <see cref="PopUpTransition"/> двигает и гасит Content ЦЕЛИКОМ, поэтому
    /// затемнение выезжает снизу вместе с окном — выглядит как прыгающая чёрная плашка.
    /// Здесь Dim и Window ведутся раздельно: сначала на месте проявляется затемнение,
    /// затем (с небольшим перекрытием, чтобы не читалось как две отдельные анимации)
    /// снизу выезжает окно. Закрытие зеркальное — окно уезжает первым, затемнение гаснет
    /// последним.
    ///
    /// Необязательный третий участник — <see cref="BlurVolumeName"/>: объект с компонентом Volume
    /// (URP), вес которого поднимается вместе с затемнением. Так фон за окном не только темнеет,
    /// но и уходит в расфокус. Если такого объекта в Content нет, переход просто работает без
    /// размытия — это штатный случай, ошибок в лог не пишется.
    ///
    /// ВАЖНО: имена дочерних объектов значимы (<see cref="DimName"/>, <see cref="WindowName"/>).
    /// Переименование Dim или Window в префабе сломает переход — он напишет ошибку в консоль
    /// и отработает тем, что нашёл, но анимация будет неполной.
    /// </summary>
    public class PopUpDimThenWindowTransition : TransitionBase
    {
        private const string DimName = "Dim";
        private const string WindowName = "Window";

        /// <summary>Необязательный объект с URP Volume: размытие фона. Может отсутствовать.</summary>
        private const string BlurVolumeName = "BlurVolume";

        /// <summary>Насколько ниже конечной позиции окно стартует при показе, в пикселях Canvas.</summary>
        private const float WinOffset = 500f;

        // --- Тайминги показа (секунды, unscaled) ---
        private const float DimShowTime     = 0.20f;
        private const float WindowShowDelay = 0.15f;   // перекрытие с затемнением
        private const float WindowShowTime  = 0.50f;
        private const float WindowFadeIn    = 0.20f;

        // --- Тайминги скрытия ---
        private const float WindowHideTime = 0.35f;
        private const float DimHideDelay   = 0.15f;    // чернота уходит последней
        private const float DimHideTime    = 0.20f;

        private CanvasGroup _dim;
        private CanvasGroup _windowGroup;
        private RectTransform _window;
        private BlurVolume _blur;
        private float _windowHomeY;

        public override void Init(GameObject content)
        {
            base.Init(content);

            // Тот же сброс геометрии Content, что и у остальных переходов.
            SetScalePosition(Vector3.one, Vector3.zero);
            SetSizeDelta(Vector2.one);
            SetOffset(Vector2.zero, Vector2.zero);

            // Content целиком мы больше не гасим — прозрачностью теперь управляют Dim и Window
            // по отдельности. Но CanvasGroup на Content мог остаться с alpha 0 от предыдущего
            // показа этого же префаба, поэтому явно возвращаем единицу: иначе окно просто
            // не будет видно, сколько бы мы ни анимировали его детей.
            InsertCGroup(1f);
            if (CGroup != null) CGroup.alpha = 1f;

            _dim = ResolveGroup(DimName);
            _windowGroup = ResolveGroup(WindowName);
            _window = _windowGroup != null ? _windowGroup.transform as RectTransform : null;

            if (_window != null)
                _windowHomeY = _window.anchoredPosition.y;

            // Между Initialize() и Show() может пройти кадр — прячем всё заранее,
            // иначе попап успеет мигнуть готовой картинкой.
            if (_dim != null) _dim.alpha = 0f;
            if (_windowGroup != null) _windowGroup.alpha = 0f;

            _blur = ResolveVolume(BlurVolumeName);
            if (_blur != null) _blur.weight = 0f;
        }

        public override Tweener DOTransition(UITransitionType trType)
        {
            switch (trType)
            {
                case UITransitionType.Show:
                    return DoShow();

                case UITransitionType.Hide:
                    return DoHide();

                default:
                    Debug.LogError($"[{nameof(PopUpDimThenWindowTransition)}] Unexpected transition type: {trType}");
                    return null;
            }
        }

        /// <summary>
        /// Затемнение проявляется сразу, окно стартует чуть позже и снизу.
        /// Возвращаем твин ОКНА — он заканчивается последним, а UIViewer вешает на возвращённый
        /// твин OnKill и считает по нему момент «показ завершён».
        /// </summary>
        private Tweener DoShow()
        {
            Tweener dimTween = null;

            // Размытие фона идёт ровно в темп затемнения — это одно движение, а не два эффекта.
            TweenBlur(1f, DimShowTime, 0f);

            if (_dim != null)
            {
                _dim.alpha = 0f;
                dimTween = _dim.DOFade(1f, DimShowTime)
                               .SetEase(Ease.Linear)
                               .SetUpdate(true)
                               .SetLink(gameObject);
                dimTween.Play();
            }

            if (_window == null || _windowGroup == null)
                return dimTween;

            // Ставим окно ниже конечной позиции и проявляем его одновременно с выездом:
            // если окно окажется выше экрана (очень длинный текст), сдвига одного не хватит,
            // чтобы спрятать его за краем.
            _window.anchoredPosition = new Vector2(_window.anchoredPosition.x, _windowHomeY - WinOffset);
            _windowGroup.alpha = 0f;

            _windowGroup.DOFade(1f, WindowFadeIn)
                        .SetDelay(WindowShowDelay)
                        .SetEase(Ease.Linear)
                        .SetUpdate(true)
                        .SetLink(gameObject)
                        .Play();

            return _window.DOAnchorPosY(_windowHomeY, WindowShowTime)
                          .SetDelay(WindowShowDelay)
                          .SetEase(Ease.OutBack)
                          .SetUpdate(true)
                          .SetLink(gameObject)
                          .Play();
        }

        /// <summary>
        /// Зеркально: окно уезжает вниз сразу, затемнение гаснет с задержкой — чернота
        /// пропадает последней, а не одновременно с окном.
        /// </summary>
        private Tweener DoHide()
        {
            Tweener dimTween = null;

            TweenBlur(0f, DimHideTime, DimHideDelay);

            if (_dim != null)
            {
                dimTween = _dim.DOFade(0f, DimHideTime)
                               .SetDelay(DimHideDelay)
                               .SetEase(Ease.Linear)
                               .SetUpdate(true)
                               .SetLink(gameObject);
                dimTween.Play();
            }

            // Окна нет — ведущим становится затемнение, иначе UIViewer не дождётся конца
            // анимации и не закроет вьюер.
            if (_window == null)
                return dimTween;

            _windowGroup?.DOFade(0f, WindowHideTime)
                         .SetEase(Ease.Linear)
                         .SetUpdate(true)
                         .SetLink(gameObject)
                         .Play();

            return _window.DOAnchorPosY(_windowHomeY - WinOffset, WindowHideTime)
                          .SetEase(Ease.InBack)
                          .SetUpdate(true)
                          .SetLink(gameObject)
                          .Play();
        }

        /// <summary>
        /// Гонит вес Volume к целевому значению. Возвращаемый твин никому не нужен: ведущим
        /// всегда остаётся окно, размытие идёт фоном и заведомо успевает раньше.
        /// </summary>
        private void TweenBlur(float target, float duration, float delay)
        {
            if (_blur == null) return;

            DOTween.To(() => _blur.weight, value => _blur.weight = value, target, duration)
                   .SetDelay(delay)
                   .SetEase(Ease.Linear)
                   .SetUpdate(true)
                   .SetLink(gameObject)
                   .Play();
        }

        /// <summary>
        /// Ищет необязательный объект с Volume. Отсутствие — норма (попап без размытия),
        /// поэтому в лог ничего не пишем. А вот объект без компонента Volume — это уже
        /// опечатка в префабе, про неё сказать стоит.
        /// </summary>
        private BlurVolume ResolveVolume(string childName)
        {
            var child = Content.transform.Find(childName);
            if (child == null) return null;

            var volume = child.GetComponent<BlurVolume>();
            if (volume == null)
            {
                Debug.LogError($"[{nameof(PopUpDimThenWindowTransition)}] На объекте '{childName}' нет " +
                               "компонента Volume — размытие фона работать не будет.", child.gameObject);
            }

            return volume;
        }

        /// <summary>
        /// Находит дочерний объект по имени и гарантирует на нём CanvasGroup
        /// (её может не быть в префабе — тогда добавляем в рантайме).
        /// </summary>
        private CanvasGroup ResolveGroup(string childName)
        {
            var child = Content.transform.Find(childName);
            if (child == null)
            {
                Debug.LogError($"[{nameof(PopUpDimThenWindowTransition)}] В Content не найден дочерний объект " +
                               $"'{childName}'. Переход рассчитан на структуру Content -> Dim + Window.", Content);
                return null;
            }

            var group = child.GetComponent<CanvasGroup>();
            if (group == null) group = child.gameObject.AddComponent<CanvasGroup>();
            return group;
        }
    }

    /// <summary>
    /// Заглушка URP Volume: в проекте нет Universal RP, размытие фона не используется.
    /// Если URP будет подключён, этот класс можно заменить на UnityEngine.Rendering.Volume.
    /// </summary>
    public class BlurVolume : MonoBehaviour
    {
        public float weight;
    }
}
