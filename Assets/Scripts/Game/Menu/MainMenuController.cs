using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Главное меню (по образцу PuzzleArena): страницы стоят в ряд и выезжают из-за края экрана,
    // рамка выделения переезжает к выбранной кнопке нижней панели, её значок приподнимается.
    // Листать можно и свайпом. Висит на корне UI: туда всплывают перетаскивания со всех элементов.
    public sealed class MainMenuController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Serializable]
        public sealed class Tab
        {
            public Button button;
            public RectTransform page;   // пусто - раздел пока закрыт
        }

        [SerializeField] private Tab[] tabs;                 // слева направо, как кнопки
        [SerializeField] private int startTab = 2;
        [SerializeField] private Button[] homeButtons;       // "назад" на страницах
        [SerializeField] private int shopTab;
        [SerializeField] private int heroesTab = 1;
        [SerializeField] private Button[] shopButtons;       // "+" у монет
        [SerializeField] private RectTransform topPanel;     // видна только на главной (startTab)

        [Header("Анимация")]
        [SerializeField] private float pageTime = 0.3f;
        [SerializeField] private float selectTime = 0.25f;
        [SerializeField] private float iconLift = 22f;
        [SerializeField] private float iconScale = 1.12f;
        [SerializeField, Range(0.05f, 0.5f)] private float swipeThreshold = 0.18f;   // доля ширины экрана

        private RectTransform _root;
        private RectTransform _select;
        private RectTransform[] _icons;
        private float[] _pageX;          // положение страниц из сцены
        private float[] _iconY;
        private float _topPanelY;
        private float _position;         // какая страница в центре; дробное - между страницами
        private float _dragStart;
        private bool _dragging;
        private Tween _pageTween;

        public int Current { get; private set; } = -1;

        public event Action PageChanged;

        private void Start()
        {
            _root = (RectTransform)transform;
            Canvas.ForceUpdateCanvases();   // раскладка нижней панели должна быть посчитана

            BuildSelect();
            if (topPanel != null) _topPanelY = topPanel.anchoredPosition.y;

            _pageX = new float[tabs.Length];
            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                var tab = tabs[i];
                if (tab.page == null)
                {
                    tab.button.interactable = false;
                    _icons[i].GetComponent<Image>().color = new Color(0.6f, 0.6f, 0.6f, 1f);
                    continue;
                }

                _pageX[i] = tab.page.anchoredPosition.x;
                tab.button.onClick.AddListener(() => Open(index));

                // вложенные списки забирают перетаскивание себе: отдаём горизонтальное обратно меню
                foreach (var scroll in tab.page.GetComponentsInChildren<ScrollRect>(true))
                {
                    scroll.horizontal = false;
                    scroll.gameObject.AddComponent<MenuSwipeRelay>().Menu = this;
                }
            }

            foreach (var button in homeButtons)
                if (button != null) button.onClick.AddListener(() => Open(startTab));
            foreach (var button in shopButtons)
                if (button != null) button.onClick.AddListener(() => Open(shopTab));

            Open(startTab, true);
        }

        private void OnDestroy() => _pageTween?.Kill();

        public void OpenShop() => Open(shopTab);
        public void OpenHeroes() => Open(heroesTab);

        public void Open(int index, bool instant = false)
        {
            if (index < 0 || index >= tabs.Length || tabs[index].page == null) return;

            Select(index, instant);
            SlideTo(index, instant);
        }

        // ---------------------------------------------------------------- страницы

        private void SlideTo(float target, bool instant)
        {
            _pageTween?.Kill();
            if (instant)
            {
                Place(target);
                return;
            }

            _pageTween = DOTween.To(() => _position, Place, target, pageTime).SetEase(Ease.OutCubic).SetLink(gameObject);
        }

        // ставит все страницы относительно центра; те, что за краем, выключены
        private void Place(float position)
        {
            _position = position;
            var width = _root.rect.width;
            PlaceTopPanel(Mathf.Clamp01(Mathf.Abs(position - startTab)));
            for (var i = 0; i < tabs.Length; i++)
            {
                var page = tabs[i].page;
                if (page == null) continue;

                var offset = i - position;
                page.gameObject.SetActive(Mathf.Abs(offset) < 0.999f);
                page.anchoredPosition = new Vector2(_pageX[i] + offset * width, page.anchoredPosition.y);
            }
        }

        // уезжает за верхний край вместе с уходом с главной: hidden 0 - на месте, 1 - спрятана
        private void PlaceTopPanel(float hidden)
        {
            if (topPanel == null) return;

            var travel = -_topPanelY + topPanel.rect.height;
            topPanel.anchoredPosition = new Vector2(topPanel.anchoredPosition.x, _topPanelY + travel * hidden);
            topPanel.gameObject.SetActive(hidden < 0.999f);
        }

        // ---------------------------------------------------------------- нижняя панель

        // Общая рамка, которая переезжает между кнопками. Значки переносятся поверх неё.
        private void BuildSelect()
        {
            var panel = (RectTransform)tabs[0].button.transform.parent;
            var template = (RectTransform)tabs[0].button.transform.Find("SectionOn");

            _select = new GameObject("Select", typeof(RectTransform), typeof(Image), typeof(LayoutElement)).GetComponent<RectTransform>();
            _select.gameObject.layer = panel.gameObject.layer;
            _select.SetParent(panel, false);
            _select.GetComponent<LayoutElement>().ignoreLayout = true;
            var image = _select.GetComponent<Image>();
            image.sprite = template.GetComponent<Image>().sprite;
            image.type = template.GetComponent<Image>().type;
            image.raycastTarget = false;

            var first = (RectTransform)tabs[0].button.transform;
            _select.sizeDelta = first.rect.size + template.sizeDelta;
            _select.position = first.TransformPoint(first.rect.center);
            _select.anchoredPosition += new Vector2(0f, template.anchoredPosition.y);

            _icons = new RectTransform[tabs.Length];
            _iconY = new float[tabs.Length];
            for (var i = 0; i < tabs.Length; i++)
            {
                var button = tabs[i].button.transform;
                var on = button.Find("SectionOn");
                var off = button.Find("SectionOff");
                if (on != null) on.gameObject.SetActive(false);
                if (off != null) off.gameObject.SetActive(true);

                var icon = (RectTransform)button.Find("Icon");
                icon.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                icon.SetParent(panel, true);
                icon.SetAsLastSibling();
                icon.GetComponent<Image>().raycastTarget = false;
                _icons[i] = icon;
                _iconY[i] = icon.anchoredPosition.y;
            }
        }

        private void Select(int index, bool instant)
        {
            if (index == Current) return;

            if (Current >= 0) AnimateIcon(Current, false, instant);
            Current = index;
            PageChanged?.Invoke();
            AnimateIcon(index, true, instant);

            var button = (RectTransform)tabs[index].button.transform;
            var x = button.TransformPoint(button.rect.center).x;
            _select.DOKill();
            if (instant) _select.position = new Vector3(x, _select.position.y, _select.position.z);
            else _select.DOMoveX(x, selectTime).SetEase(Ease.OutBack, 1.1f).SetLink(gameObject);
        }

        private void AnimateIcon(int index, bool selected, bool instant)
        {
            var icon = _icons[index];
            var y = _iconY[index] + (selected ? iconLift : 0f);
            var scale = selected ? iconScale : 1f;
            icon.DOKill();

            if (instant)
            {
                icon.anchoredPosition = new Vector2(icon.anchoredPosition.x, y);
                icon.localScale = Vector3.one * scale;
                return;
            }

            icon.DOAnchorPosY(y, selectTime).SetEase(Ease.OutBack).SetLink(gameObject);
            icon.DOScale(scale, selectTime).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        // ---------------------------------------------------------------- свайп

        public void OnBeginDrag(PointerEventData data)
        {
            var delta = data.position - data.pressPosition;
            _dragging = Mathf.Abs(delta.x) > Mathf.Abs(delta.y);
            if (!_dragging) return;

            _pageTween?.Kill();
            _dragStart = _position;
        }

        public void OnDrag(PointerEventData data)
        {
            if (!_dragging) return;

            var shift = (data.position.x - data.pressPosition.x) / Screen.width;
            var min = Mathf.Max(0, Current - 1);
            var max = Current + 1 < tabs.Length && tabs[Current + 1].page != null ? Current + 1 : Current;
            Place(Mathf.Clamp(_dragStart - shift, min, max));
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (!_dragging) return;
            _dragging = false;

            var shift = (data.position.x - data.pressPosition.x) / Screen.width;
            var target = Mathf.Abs(shift) < swipeThreshold ? Current : Current - (int)Mathf.Sign(shift);
            if (target < 0 || target >= tabs.Length || tabs[target].page == null) target = Current;

            Select(target, false);
            SlideTo(target, false);
        }
    }
}
