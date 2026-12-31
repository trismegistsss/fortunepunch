using System;
using com.Modules.SoundModule;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace com.Modules.UIModule
{
    public class UIViewer : MonoBehaviour, IUIViewer
    {
        [Header("Base Settings")]
        [SerializeField] protected GameObject Content;
        [SerializeField] private bool _undestroy;
        [SerializeField] private UIPositionType _uiPositionType;
        [SerializeField] private int _startAlpha = 0;

        [Header("Substrate Button")]
        [SerializeField] private Button _substrateButton;

        public event Action OnInitializeCompleteEvent;
        public event Action OnShowCompleteEvent;
        public event Action OnHideStartEvent;
        public event Action OnHideCompleteEvent;
        public event Action<bool> OnFocusEvent;

        public delegate void OnApproveDestroyAction(UIViewer viewer);
        public event OnApproveDestroyAction OnApproveDestroy;

        public delegate void OnApproveShowAction(UIViewer viewer);
        public event OnApproveShowAction OnApproveShow;

        public int ViewId { get; private set; }
        public int SortOrder { get; private set; }
        public bool IsFocused { get; private set; }
        public virtual bool IsUseSubstrate { get; }
        public virtual bool IsAlphaZeroSubstrate { get; }
        public virtual bool IsAlphaFullSubstrate { get; }
        public virtual bool IsUseXButton { get; }
        public virtual UIType UiType => UIType.Default;
        public virtual UIPositionType UIPositionType => _uiPositionType;
        public virtual bool IsUndestroy => _undestroy;

        /// <summary>
        /// Закрывается ли окно кнопкой «назад» (Escape в ReturnManager). Окна, у которых
        /// выход только через собственные кнопки (UIGameOver), переопределяют это на false:
        /// иначе Escape убрал бы окно и оставил игру в состоянии, из которого нет выхода.
        /// </summary>
        public virtual bool IsCloseByReturn => true;

        /// <summary>Звук открытия окна. Пусто = без звука; окна с особым звуком переопределяют.</summary>
        protected virtual string ShowSound => UISoundKeys.PanelOpen;

        /// <summary>Звук закрытия окна. Пусто = без звука.</summary>
        protected virtual string HideSound => UISoundKeys.PanelClose;

        protected object[] Parameters;
        protected Action[] Actions;
        protected TransitionBase Transition;
        protected virtual Type TransitionType => typeof(TransitionBase);

        private bool _isDestroying;

        public GameObject GetGameObject => gameObject;
        public Transform GetContent => Content.transform;

        // -------------------------------------------------------------------------

        public virtual void Initialize(int id, object[] param = null, Action[] actions = null)
        {
            ViewId = id;
            Actions = actions;
            Parameters = param;

            SetParent();
            SetCamera();
            ApplySorting();

            Transition = gameObject.AddComponent(TransitionType) as TransitionBase;
            Transition.StartAlpha = _startAlpha;
            Transition.Init(Content);

            ConfigureSubstrateButton();

            OnInitializeCompleteEvent?.Invoke();
        }

        public virtual void Show()
        {
            SoundManager.Instance.PlaySFXOneShot(ShowSound);

            PlayTransition(UITransitionType.Show, () =>
            {
                OnApproveShow?.Invoke(this);
                OnShowCompleteEvent?.Invoke();
            });
        }

        public virtual void Destroy(bool quick = false, bool onHideComplete = true)
        {
            // Close-кнопка и Back/Escape могут вызвать DestroyItem дважды за один кадр (или до
            // завершения первой анимации закрытия) — без гейта это переигрывало бы звук закрытия
            // и запускало второй твин поверх первого на том же CanvasGroup/Transform.
            if (_isDestroying) return;
            _isDestroying = true;

            if (quick)
            {
                if (onHideComplete)
                    OnHideCompleteEvent?.Invoke();
                ClearAndNotify();
            }
            else
            {
                Hide();
            }
        }

        public virtual void SetSortOrder(int order)
        {
            SortOrder = order;
            var canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.sortingOrder = order;
        }

        /// <summary>
        /// Устанавливает фокус вьюера. В фокусе может быть только верхний (по SortOrder) вьюер —
        /// только он обрабатывает управление. Вызывается из UIManager при изменении набора окон.
        /// </summary>
        public void SetFocus(bool focus)
        {
            if (IsFocused == focus) return;
            IsFocused = focus;
            OnFocusEvent?.Invoke(focus);
        }

        // -------------------------------------------------------------------------

        private void Hide()
        {
            // Звук только на анимированное закрытие: quick-путь Destroy() — это молчаливый
            // снос окна (выгрузка сцены, DestroyAllItems), озвучивать там нечего.
            SoundManager.Instance.PlaySFXOneShot(HideSound);

            OnHideStartEvent?.Invoke();
            PlayTransition(UITransitionType.Hide, () =>
            {
                OnHideCompleteEvent?.Invoke();
                ClearAndNotify();
            });
        }

        /// <summary>
        /// Проигрывает переход и доводит окно до конца в onKill — как бы переход ни завершился.
        ///
        /// SetLink нужен потому, что твин живёт дольше кадра, а окно за это время может уехать
        /// вместе со сценой. Катсцена делала ровно так: DestroyItem заводил твин закрытия, сцена
        /// Cutscene выгружалась раньше, чем DOTween успевал твин стартовать, и тот падал на
        /// уничтоженном CanvasGroup — «Tween startup failed (NULL target/property)» в логе.
        /// Со связкой твин умирает вместе с объектом, а OnKill всё равно отрабатывает.
        ///
        /// Null от DOTransition — законный ответ (ветка default у переходов) и раньше ронял
        /// цепочку .SetUpdate(...) прямо здесь. Теперь окно просто закрывается без анимации.
        /// </summary>
        private void PlayTransition(UITransitionType type, TweenCallback onKill)
        {
            var tween = Transition != null ? Transition.DOTransition(type) : null;

            if (tween == null)
            {
                onKill();
                return;
            }

            tween.SetUpdate(true)
                 .SetLink(gameObject)
                 .OnKill(onKill);
        }

        private void ClearAndNotify()
        {
            OnInitializeCompleteEvent = null;
            OnShowCompleteEvent = null;
            OnHideCompleteEvent = null;
            OnHideStartEvent = null;
            OnFocusEvent = null;
            Actions = null;
            Parameters = null;
            Transition = null;

            OnApproveDestroy?.Invoke(this);
            OnApproveDestroy = null;
        }

        private void SetParent()
        {
            if (UIInfo.HUD == null) return;

            // worldPositionStays = false: the viewer is created at the scene root with scale 1, and keeping its world
            // transform would stretch it by the inverse of the HUD canvas scale.
            transform.SetParent(UIInfo.HUD, false);

            // When the HUD is itself a Canvas (this project's "UI" object) the viewer becomes a nested canvas, whose
            // RectTransform is not driven by anything - make it fill the HUD.
            if (transform is RectTransform rect && UIInfo.HUD.GetComponentInParent<Canvas>() != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.localScale = Vector3.one;
                rect.localPosition = new Vector3(rect.localPosition.x, rect.localPosition.y, 0f);
            }
        }

        /// <summary>
        /// Sort order is assigned before the viewer gets its parent (UIManager.RecalculateOrder), so a nested canvas has to
        /// re-apply it afterwards: it overrides sorting and sits above the HUD canvas it lives in.
        /// </summary>
        private void ApplySorting()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas == null || canvas.isRootCanvas) return;

            var root = canvas.rootCanvas;
            canvas.overrideSorting = true;
            canvas.sortingLayerID = root.sortingLayerID;
            canvas.sortingOrder = SortOrder + root.sortingOrder;
        }

        private void SetCamera()
        {
            if (!UIConfig.IS_CAMERA_SPACE) return;
            var canvas = GetComponent<Canvas>();
            if (canvas == null) return;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = UIInfo.UICamera;
        }

        private void ConfigureSubstrateButton()
        {
            if (_substrateButton == null) return;

            var img = _substrateButton.GetComponent<Image>();
            if (img != null)
            {
                img.color = IsAlphaFullSubstrate ? new Color(0, 0, 0, 1f)
                          : IsAlphaZeroSubstrate ? new Color(0, 0, 0, 0f)
                          : new Color(0, 0, 0, 0.5f);
            }

            _substrateButton.gameObject.SetActive(IsUseSubstrate);

            if (IsUseSubstrate && IsUseXButton)
                _substrateButton.onClick.AddListener(OnSubstrateButtonClicked);
        }

        private void OnSubstrateButtonClicked()
        {
            if (ThrottleButtonManager.IsBusyFor(this)) return;
            ThrottleButtonManager.SetBusy(this);
            UIManager.Instance.DestroyItem(this);
        }
    }
}
