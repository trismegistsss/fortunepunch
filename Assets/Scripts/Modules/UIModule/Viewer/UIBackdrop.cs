using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace com.Modules.UIModule
{
    /// <summary>
    /// Общая тёмная подложка под полноэкранными окнами: закрывает игровое поле, пока на экране UI, и окна появляются и
    /// исчезают на её фоне, а не на фоне игры. Проявляется вместе с первым полноэкранным окном и держится, пока игра
    /// не начнётся (UIManager.HideBackdrop), — между окнами поле не видно.
    ///
    /// Живёт под HUD сцены, как и окна, на порядок ниже их (UIConfig.MIN_DEFAULT_SORT_ORDER - 1). При перезагрузке
    /// сцены UIManager создаёт её заново в том же состоянии (видна / скрыта).
    /// </summary>
    public class UIBackdrop : MonoBehaviour
    {
        private static readonly Color BackdropColor = new Color(0.03f, 0.04f, 0.07f, 1f);

        private CanvasGroup _group;
        private Tween _fade;

        public bool IsVisible { get; private set; }

        public static UIBackdrop Create(Transform hud, bool visible)
        {
            var go = new GameObject("UIBackdrop", typeof(RectTransform));
            go.layer = hud.gameObject.layer;
            go.transform.SetParent(hud, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;

            // Свой канвас с порядком прямо под окнами: выше HUD сцены и игрового поля, ниже любого окна.
            var canvas = go.AddComponent<Canvas>();
            var root = hud.GetComponentInParent<Canvas>();
            if (root != null)
            {
                // HUD — канвас: подложка вложена в него, как и окна (см. UIViewer.ApplySorting).
                canvas.overrideSorting = true;
                canvas.sortingLayerID = root.rootCanvas.sortingLayerID;
                canvas.sortingOrder = root.rootCanvas.sortingOrder + UIConfig.MIN_DEFAULT_SORT_ORDER - 1;
            }
            else
            {
                // HUD — просто контейнер: каждое окно — свой канвас на камере UI (см. UIViewer.SetCamera), подложка тоже.
                if (UIConfig.IS_CAMERA_SPACE && UIInfo.UICamera != null)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = UIInfo.UICamera;
                }
                else
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                canvas.sortingOrder = UIConfig.MIN_DEFAULT_SORT_ORDER - 1;
            }
            go.AddComponent<GraphicRaycaster>();

            var image = go.AddComponent<Image>();
            image.color = BackdropColor;
            image.raycastTarget = true;

            var backdrop = go.AddComponent<UIBackdrop>();
            backdrop._group = go.AddComponent<CanvasGroup>();
            backdrop.SetInstant(visible);
            return backdrop;
        }

        private void OnDestroy()
        {
            _fade?.Kill();
        }

        /// <summary>Плавно (или сразу) закрывает игровое поле.</summary>
        public void Show(bool instant = false) => FadeTo(true, instant);

        /// <summary>Плавно (или сразу) открывает игровое поле.</summary>
        public void Hide(bool instant = false) => FadeTo(false, instant);

        private void FadeTo(bool visible, bool instant)
        {
            // Уже видна / скрыта или уже плавно идёт туда.
            if (visible == IsVisible)
            {
                return;
            }

            IsVisible = visible;
            _fade?.Kill();
            _fade = null;

            // Пока видна, клики не проходят в игру под ней (окна выше получают их как обычно).
            _group.blocksRaycasts = visible;

            if (instant)
            {
                SetInstant(visible);
                return;
            }

            _fade = _group.DOFade(visible ? 1f : 0f, UIConfig.VISUALISATION_TIME)
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() => _fade = null);
        }

        private void SetInstant(bool visible)
        {
            IsVisible = visible;
            _group.alpha = visible ? 1f : 0f;
            _group.blocksRaycasts = visible;
            _group.interactable = false;
        }
    }
}
