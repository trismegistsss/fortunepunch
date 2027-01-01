using com.FortunePunch.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Heroes
{
    // Картинка выбранного героя: фигура на главной странице или аватар в верхней панели.
    public sealed class SelectedHeroView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [Tooltip("Фон главного экрана за фигурой героя")]
        [SerializeField] private Image background;

        private Sprite _defaultBackground;
        private bool _backgroundRemembered;
        [SerializeField] private bool icon;          // аватар вместо фигуры в полный рост
        [SerializeField] private Animator animator;  // пусто - картинка неподвижна
        [Tooltip("В кадрах анимации вокруг фигуры больше пустого поля, чем в картинке героя")]
        [SerializeField] private float animationScale = 1.33f;
        [Tooltip("Подъём, чтобы ноги остались на месте, в долях высоты")]
        [SerializeField] private float animationLift = 0.04f;

        private Vector2 _position;
        private Vector3 _scale;
        private bool _remembered;
        private bool _awake;

        private void Awake()
        {
            _awake = true;
            Remember();
        }

        // герой может прийти раньше Awake (установщик сцены просыпается первым)
        private void Remember()
        {
            if (_remembered) return;
            _remembered = true;
            _position = image.rectTransform.anchoredPosition;
            _scale = image.rectTransform.localScale;
        }

        public void Show(CharacterConfig hero)
        {
            if (!icon && background != null)
            {
                if (!_backgroundRemembered)
                {
                    _defaultBackground = background.sprite;
                    _backgroundRemembered = true;
                }
                background.sprite = hero.mainBackground != null ? hero.mainBackground : _defaultBackground;
            }
            image.sprite = icon ? hero.icon : hero.image;
            image.preserveAspect = true;
            if (animator == null) return;
            Remember();

            animator.runtimeAnimatorController = hero.animator;
            var animated = hero.animator != null;
            animator.enabled = animated;

            var rect = image.rectTransform;
            rect.localScale = animated ? _scale * animationScale : _scale;
            rect.anchoredPosition = animated ? _position + Vector2.up * (rect.rect.height * animationLift) : _position;
            if (_awake) PlayMainIdle();
        }

        private void PlayMainIdle()
        {
            if (icon || animator == null || !animator.isActiveAndEnabled ||
                animator.runtimeAnimatorController == null) return;

            animator.Update(0f);
            var state = Animator.StringToHash("Base Layer.idle_main");
            if (animator.HasState(0, state))
            {
                animator.Play(state, 0, 0f);
                animator.Update(0f);
            }
        }

        private void OnEnable()
        {
            PlayMainIdle();
        }
    }
}
