using com.Modules.SoundModule;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace com.Modules.UIModule.Navigation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class NavigableButton : MonoBehaviour, IPointerEnterHandler
    {
        [Header("Parameters")]
        [SerializeField] private bool _interactable = true;
        [SerializeField] private Vector3 _focusScale = new(1.08f, 1.08f, 1f);
        [SerializeField] private float _animDuration = 0.12f;
        [SerializeField] private bool _isScalable;
        [SerializeField] private Transform _animTarget;

        [Header("Button")]
        [SerializeField] private Button _button;

        [Header("Sound")]
        [Tooltip("Озвучивать выделение и нажатие этой кнопки.")]
        [SerializeField] private bool _useSounds = true;
        [Tooltip("Клип на перевод выделения. Пусто = без звука.")]
        [SerializeField] private string _focusSound = UISoundKeys.Focus;
        [Tooltip("Клип на нажатие. Пусто = без звука.")]
        [SerializeField] private string _submitSound = UISoundKeys.Submit;

        public int ID { get; set; }

        public delegate void OnSubmitAction(int id);
        public event OnSubmitAction OnSubmit;

        public delegate void OnFocusAction();
        public event OnFocusAction OnFocus;

        public delegate void OnUnfocusAction();
        public event OnUnfocusAction OnUnfocus;

        private Vector3 _defaultScale;
        private Tween _scaleTween;
        private bool _initialized;

        protected virtual void OnDestroy()
        {
            OnSubmit = null;
            OnFocus = null;
            OnUnfocus = null;

            if (_button != null)
                _button.onClick.RemoveAllListeners();

            _scaleTween?.Kill();
        }

        public bool Interactable
        {
            get => _interactable && isActiveAndEnabled
                   && (_button == null || _button.interactable);
            set => _interactable = value;
        }

        public bool IsFocused { get; private set; }


        protected virtual void Awake()
        {
            if (_button == null)
                _button = GetComponent<Button>();
            
            if (_animTarget == null)
                _animTarget = transform;
                
            _button.onClick.AddListener(OnClick);

            EnsureInit();
        }

        private void EnsureInit()
        {
            if (_initialized) return;
            _initialized = true;
            
            _defaultScale = transform.localScale;
        }

        public virtual void Focus()
        {
            EnsureInit();

            // Звук — только на реальный переход выделения. Focus() зовут и повторно
            // (наведение мышью поверх уже выделенной кнопки, возврат фокуса окну),
            // и без этой проверки кнопка щёлкала бы каждый кадр под курсором.
            bool focusChanged = !IsFocused;

            IsFocused = true;

            if (focusChanged)
                PlaySound(_focusSound);

            if (_isScalable)
            {
                _scaleTween?.Kill();
                _scaleTween = _animTarget.DOScale(_focusScale, _animDuration)
                                       .SetUpdate(true)
                                       .SetEase(Ease.OutBack);
            }

            OnFocus?.Invoke();
        }

        public virtual void Unfocus()
        {
            EnsureInit();
            IsFocused = false;

            if (_isScalable)
            {
                _scaleTween?.Kill();
                _scaleTween = _animTarget.DOScale(_defaultScale, _animDuration)
                                       .SetUpdate(true)
                                       .SetEase(Ease.OutQuad);
            }

            OnUnfocus?.Invoke();
        }

        private void OnClick()
        {
            if (!Interactable) return;

            // _button.onClick уже гарантирует, что PointerDown/PointerUp прошли именно по
            // этой кнопке (EventSystem проверил raycast сам) — проверка IsFocused здесь
            // лишняя и молча съедала клик, если он приходил раньше, чем OnPointerEnter
            // успевал выставить фокус тем же кадром (например, курсор мышью впервые
            // появился уже поверх кнопки, зашёл на неё через дочерний Graphic, или клик
            // случился раньше, чем стик/клавиатура ранее сняли фокус с другой кнопки).
            // Submit() сам вызывает Focus() перед сабмитом, так что мышь просто становится
            // источником выбора наравне со стиком/клавиатурой.
            Submit();
        }

        public virtual void Submit()
        {
            if (!Interactable) return;
            Focus();
            PlaySound(_submitSound);
            OnSubmit?.Invoke(ID);
        }


        protected void PlaySound(string clipName)
        {
            if (!_useSounds) return;

            SoundManager.Instance.PlaySFXOneShot(clipName);
        }

        public void OnPointerEnter(PointerEventData eventData) => Focus();
    }
}
