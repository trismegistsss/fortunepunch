using System;
using System.Collections.Generic;
using com.KTLOT.Config.InputActions;
using com.Modules.SoundModule;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace com.Modules.UIModule.Navigation {
    public enum NavAxis {
        LeftRight,
        UpDown
    }

    /// <summary>
    /// Вешается на префаб UI рядом с UIViewer.
    /// Слушает карту "UI" из GameInputSystem (InputActionAsset по имени),
    /// управляет навигацией Tabs → Groups → Items.
    /// </summary>
    [DisallowMultipleComponent]
    public class UINavigationController : MonoBehaviour {
        // ---- Модель данных ---------------------------------------------------

        [Serializable]
        public class NavGroup {
            [Tooltip("Контейнер для автосбора (если Items пуст) — прямые дети")]
            public Transform container;

            [Tooltip(
                "Явный список объектов. Если на GameObject'е есть NavigableButton — добавляется напрямую. Если есть layout-группа (Grid/Horizontal/Vertical) — добавляются все прямые дети с NavigableButton")]
            public List<GameObject> items = new();

            [System.NonSerialized] public List<NavigableButton> resolvedItems = new();
        }

        [Serializable]
        public class Tab {
            [Tooltip("Корневой объект таба (активируется при выборе таба)")]
            public GameObject root;

            public List<NavGroup> groups = new();
        }

        // ---- Инспектор -------------------------------------------------------

        [Header("Input")] private InputActionAsset _inputAsset;

        [Header("Tabs")]
        [Tooltip("Если пусто — создаётся один виртуальный таб, кнопки переключения табов не слушаются")]
        [SerializeField]
        private List<Tab> _tabs = new();

        [Header("Navigation Axes (выбираем сами; должны различаться)")] [SerializeField]
        private NavAxis _itemAxis = NavAxis.LeftRight;

        [SerializeField] private NavAxis _groupAxis = NavAxis.UpDown;
        [SerializeField] private bool _wrapItems = true;
        [SerializeField] private bool _wrapGroups = true;

        [Header("Repeat")] [SerializeField] private float _repeatDelay = 0.40f;
        [SerializeField] private float _repeatInterval = 0.15f;

        [Header("Scroll")]
        [Tooltip("ScrollRect, в котором лежат навигируемые элементы (опционально)")]
        [SerializeField] private ScrollRect _scrollRect;
        [Tooltip("Если включено — при выборе элемента ScrollRect автоматически скроллится так, чтобы выбранный элемент был виден")]
        [SerializeField] private bool _scrollToSelectedItem;

        // ---- Экшены ----------------------------------------------------------

        private InputActionMap _uiMap;
        private InputAction _navigate, _submit, _cancel, _back, _tabLeft, _tabRight, _groupLeft, _groupRight, _delete;

        [SerializeField] private List<Toggle> toggles;

        // ---- Состояние -------------------------------------------------------

        private UIViewer _viewer;
        private int _tab, _group, _item;
        private NavigableButton _selected;

        private Vector2 _lastDir;
        private float _nextRepeat;
        private bool _hasTabs;
        private bool _hasGroups;
        private bool _enabled;
        private bool _hasFocus;

        public event Action OnDeletePressed;

        // =====================================================================

        #region Lifecycle

        private void Awake() {
            _viewer = GetComponent<UIViewer>();
            var config = InputActionIconProvider.GetConfig();
            _inputAsset = config != null && config.inputActionsAsset != null ? config.inputActionsAsset : UnityEngine.InputSystem.InputSystem.actions;
            ResolveActions();

            if (_viewer != null)
            {
                _viewer.OnShowCompleteEvent += Activate;
                _viewer.OnHideStartEvent += Deactivate;
                _viewer.OnFocusEvent += OnFocusChanged;
            }
            else
            {
                // Без UIViewer контроллер работает автономно и всегда в фокусе.
                _hasFocus = true;
            }

            foreach (var selectable in toggles)
            {
                selectable.onValueChanged.AddListener((value) => { if (value) SwitchTo(toggles.IndexOf(selectable)); });
            }
        }

        private void OnDestroy() {
            if (_viewer != null)
            {
                _viewer.OnShowCompleteEvent -= Activate;
                _viewer.OnHideStartEvent -= Deactivate;
                _viewer.OnFocusEvent -= OnFocusChanged;
            }

            if (_navigate != null)
            {
                _navigate.performed -= OnNavigateChanged;
                _navigate.canceled -= OnNavigateChanged;
            }

            Deactivate();
        }

        /// <summary>
        /// Реакция на смену фокуса. Только вьюер в фокусе (верхний по SortOrder) читает управление.
        /// Потеря фокуса лишь приостанавливает ввод — выбранный элемент и состояние навигации сохраняются.
        /// </summary>
        private void OnFocusChanged(bool focus) {
            _hasFocus = focus;
            if (focus)
            {
                _uiMap?.Enable();
                _selected?.Focus();
            }
        }

        // Если контроллер используется без UIViewer — активируем сами.
        private void OnEnable() {
            if (_viewer == null) Activate();
        }

        private void OnDisable() {
            if (_viewer == null) Deactivate();
        }

        #endregion

        // =====================================================================

        #region Activation

        public void Activate() {
            // Activate() часто зовут из отложенных колбэков (диалоги подтверждения, твины),
            // которые могут пережить своё окно. Работать с уничтоженным компонентом нельзя:
            // SelectDefault() полез бы в transform и упал бы с MissingReferenceException.
            if (this == null) return;

            if (_enabled) return;

            BuildTabsIfEmpty();
            RefreshGroups();

            _uiMap?.Enable();
            _enabled = true;
            _lastDir = Vector2.zero;
            _nextRepeat = 0f;

            ShowActiveTab();
            SelectDefault();
        }

        public void Deactivate() {
            if (!_enabled) return;
            // Карту ввода не выключаем здесь: она общая, и закрытие верхнего окна
            // не должно лишать управления окно под ним. Реальный гейт — _enabled/_hasFocus.
            _enabled = false;
            _lastDir = Vector2.zero;
            _selected?.Unfocus();
            _selected = null;
        }

        #endregion

        // =====================================================================

        #region Setup

        private void ResolveActions() {
            if (_inputAsset == null)
            {
                Debug.LogError("[UINavigationController] InputActionAsset не назначен.");
                return;
            }

            _uiMap = _inputAsset.FindActionMap("UI", throwIfNotFound: false);
            if (_uiMap == null)
            {
                Debug.LogError("[UINavigationController] Карта 'UI' не найдена в InputActionAsset.");
                return;
            }

            _navigate = _uiMap.FindAction("Navigate");
            if (_navigate != null)
            {
                _navigate.performed += OnNavigateChanged;
                _navigate.canceled += OnNavigateChanged;
            }
            _submit = _uiMap.FindAction("Submit");
            _cancel = _uiMap.FindAction("Cancel");
            _back = _uiMap.FindAction("Back");
            _tabLeft = _uiMap.FindAction("TabLeft");
            _tabRight = _uiMap.FindAction("TabRight");
            _delete = _uiMap.FindAction("Delete");
            _groupLeft = _uiMap.FindAction("GroupLeft");
            _groupRight = _uiMap.FindAction("GroupRight");
        }

        private void BuildTabsIfEmpty() {
            if (_tabs.Count == 0)
            {
                _tabs.Add(new Tab {
                    root = gameObject,
                    groups = new List<NavGroup> { new() { container = transform } }
                });
            }

            _hasTabs = _tabs.Count > 1;
        }

        /// <summary>
        /// Пересобрать элементы групп. Вызывать после динамического наполнения окна.
        /// Разворачивает GameObject'ы из items в плоский список NavigableButton (resolvedItems).
        /// </summary>
        public void RefreshGroups() {
            foreach (var tab in _tabs)
            foreach (var g in tab.groups)
            {
                g.resolvedItems.Clear();

                // Если items пусто — собрать из container
                var source = g.items.Count > 0 ? g.items : CollectDirectChildren(g.container);

                // Разворачиваем каждый GameObject
                foreach (var go in source)
                {
                    if (go == null) continue;

                    // 1) Есть NavigableButton на самом объекте
                    var btn = go.GetComponent<NavigableButton>();
                    if (btn != null)
                    {
                        g.resolvedItems.Add(btn);
                        continue;
                    }

                    // 2) Есть layout-группа — добавить все прямые дети с NavigableButton
                    if (go.GetComponent<GridLayoutGroup>() != null ||
                        go.GetComponent<HorizontalLayoutGroup>() != null ||
                        go.GetComponent<VerticalLayoutGroup>() != null)
                    {
                        foreach (Transform child in go.transform)
                        {
                            var childBtn = child.GetComponent<NavigableButton>();
                            if (childBtn != null)
                                g.resolvedItems.Add(childBtn);
                        }
                    }
                }
            }

            UpdateHasGroups();
        }

        // Иначе вызов только RefreshGroups() (как и задокументировано — "после динамического
        // наполнения окна", без переключения таба) оставлял бы _hasGroups по старому значению,
        // и Update() читал бы ось групп по устаревшему состоянию.
        private void UpdateHasGroups() {
            var tab = CurrentTab;
            _hasGroups = tab != null && tab.groups.Count > 1;
        }

        private List<GameObject> CollectDirectChildren(Transform container) {
            var result = new List<GameObject>();
            if (container == null) return result;
            foreach (Transform child in container)
                result.Add(child.gameObject);
            return result;
        }

        #endregion

        // =====================================================================

        #region Update / Input

        private void Update() {
            if (!_enabled || !_hasFocus || _uiMap == null) return;

            ReadNavigateRepeat();
            ReadButtons();
            if (_hasTabs) ReadTabs();
            if (_hasGroups) ReadGroups();
        }

        private void ReadNavigateRepeat() {
            Vector2 raw = _navigate?.ReadValue<Vector2>() ?? Vector2.zero;
            ProcessNavigate(raw, isPoll: true);
        }


        private void OnNavigateChanged(InputAction.CallbackContext ctx) {
            if (!_enabled || !_hasFocus) return;
            ProcessNavigate(ctx.ReadValue<Vector2>());
        }
        
        private void ProcessNavigate(Vector2 raw, bool isPoll = false) {
            if (raw.sqrMagnitude < 0.25f)
            {
                _lastDir = Vector2.zero;
                return;
            }

            Vector2 snapped = SnapAxis(raw);

            if (snapped != _lastDir)
            {
                _lastDir = snapped;
                _nextRepeat = Time.unscaledTime + _repeatDelay;
                Move(snapped);
            }
            else if (isPoll && Time.unscaledTime >= _nextRepeat)
            {
                _nextRepeat = Time.unscaledTime + _repeatInterval;
                Move(snapped);
            }
        }

        private void ReadButtons() {
            if (_submit != null && _submit.WasPressedThisFrame())
                _selected?.Submit();

            if (_delete != null && _delete.WasPressedThisFrame())
                OnDeletePressed?.Invoke();
        }

        private void ReadTabs() {
            if (_tabLeft != null && _tabLeft.WasPressedThisFrame()) SwitchTab(-1);
            if (_tabRight != null && _tabRight.WasPressedThisFrame()) SwitchTab(+1);
        }

        private void ReadGroups() {
            if (_groupLeft != null && _groupLeft.WasPressedThisFrame()) MoveGroup(-1);
            if (_groupRight != null && _groupRight.WasPressedThisFrame()) MoveGroup(+1);
        }

        #endregion

        // =====================================================================

        #region Navigation

        private void Move(Vector2 dir) {
            int itemStep = AxisStep(dir, _itemAxis);
            int groupStep = AxisStep(dir, _groupAxis);

            if (itemStep != 0) MoveItem(itemStep);
            else if (groupStep != 0) MoveGroup(groupStep);
        }

        private void MoveItem(int step) {
            var items = CurrentGroup?.resolvedItems;
            if (items == null || items.Count == 0) return;

            int next = Step(_item, step, items.Count, _wrapItems);
            // пропускаем неинтерактивные
            int guard = items.Count;
            while (guard-- > 0 && (items[next] == null || !items[next].Interactable))
            {
                int n = Step(next, step, items.Count, _wrapItems);
                if (n == next) break;
                next = n;
            }

            if (next == _item) return;
            _item = next;
            FocusItem(items[_item]);
        }

        private void MoveGroup(int step) {
            var groups = CurrentTab?.groups;
            if (groups == null || groups.Count <= 1) return;

            int next = Step(_group, step, groups.Count, _wrapGroups);
            if (next == _group) return;

            _group = next;
            _item = 0;
            SelectFirstInGroup();
        }
        
        // Switch to concrete tab
        private void SwitchTo(int index) {
            if (index == _tab) return;

            _tab = index;
            SoundManager.Instance.PlaySFXOneShot(UISoundKeys.TabSwitch);
            ShowActiveTab();
            SelectDefault();
        }

        private void SwitchTab(int step) {
            int next = Step(_tab, step, _tabs.Count, wrap: true);
            if (next == _tab) return;

            _tab = next;
            SoundManager.Instance.PlaySFXOneShot(UISoundKeys.TabSwitch);
            _group = 0;
            _item = 0;
            ShowActiveTab();
            SelectDefault();
        }

        private void ShowActiveTab() {
            if (!_hasTabs) return;
            for (int i = 0; i < _tabs.Count; i++)
                if (_tabs[i].root != null)
                    _tabs[i].root.SetActive(i == _tab);

            // toggles — отдельный, вручную заполняемый список в инспекторе: он может не совпадать
            // по длине с _tabs (забыли добавить тоггл под новый таб, либо список вовсе пуст).
            if (_tab >= 0 && _tab < toggles.Count)
                toggles[_tab].isOn = true;
        }

        private void SelectDefault() {
            var tab = CurrentTab;
            if (tab == null) return;

            // 1) NavigableSelect в активном табе
            var root = tab.root != null ? tab.root.transform : transform;
            var mark = root.GetComponentInChildren<NavigableSelect>(includeInactive: false);
            if (mark != null)
            {
                var btn = mark.GetComponent<NavigableButton>();
                if (TryLocate(btn))
                {
                    FocusItem(btn);
                    return;
                }
            }

            // 2) первый валидный элемент первой группы
            SelectFirstInGroup();

            UpdateHasGroups();
        }

        private void SelectFirstInGroup() {
            var items = CurrentGroup?.resolvedItems;
            if (items == null) return;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].Interactable)
                {
                    _item = i;
                    FocusItem(items[i]);
                    return;
                }
            }
        }

        private void FocusItem(NavigableButton btn) {
            if (btn == _selected)
            {
                btn?.Focus();
                ScrollToSelected(btn);
                return;
            }

            _selected?.Unfocus();
            _selected = btn;
            _selected?.Focus();
            ScrollToSelected(btn);
        }

        /// <summary>
        /// Если _scrollToSelectedItem включён и назначен _scrollRect — подскроллить
        /// содержимое так, чтобы выбранный элемент оказался в пределах вьюпорта.
        /// Ничего не делает, если элемент уже полностью виден.
        /// </summary>
        private void ScrollToSelected(NavigableButton btn) {
            if (!_scrollToSelectedItem || _scrollRect == null || btn == null) return;

            var content = _scrollRect.content;
            var viewport = _scrollRect.viewport != null ? _scrollRect.viewport : _scrollRect.transform as RectTransform;
            var target = btn.transform as RectTransform;
            if (content == null || viewport == null || target == null) return;

            Canvas.ForceUpdateCanvases();

            var targetCorners = new Vector3[4];
            target.GetWorldCorners(targetCorners);
            var viewportCorners = new Vector3[4];
            viewport.GetWorldCorners(viewportCorners);

            // Переводим углы в локальное пространство content — тогда сдвиг по нему
            // напрямую применим к content.anchoredPosition.
            for (int i = 0; i < 4; i++)
            {
                targetCorners[i] = content.InverseTransformPoint(targetCorners[i]);
                viewportCorners[i] = content.InverseTransformPoint(viewportCorners[i]);
            }

            Vector2 offset = Vector2.zero;

            if (_scrollRect.vertical)
            {
                float targetTop = targetCorners[1].y;
                float targetBottom = targetCorners[0].y;
                float viewTop = viewportCorners[1].y;
                float viewBottom = viewportCorners[0].y;

                if (targetTop > viewTop) offset.y = targetTop - viewTop;
                else if (targetBottom < viewBottom) offset.y = targetBottom - viewBottom;
            }

            if (_scrollRect.horizontal)
            {
                float targetLeft = targetCorners[0].x;
                float targetRight = targetCorners[2].x;
                float viewLeft = viewportCorners[0].x;
                float viewRight = viewportCorners[2].x;

                if (targetLeft < viewLeft) offset.x = targetLeft - viewLeft;
                else if (targetRight > viewRight) offset.x = targetRight - viewRight;
            }

            if (offset == Vector2.zero) return;

            content.anchoredPosition -= offset;
        }

        // Найти индексы группы/элемента для конкретной кнопки в текущем табе
        private bool TryLocate(NavigableButton btn) {
            var tab = CurrentTab;
            if (btn == null || tab == null) return false;

            for (int g = 0; g < tab.groups.Count; g++)
            {
                int idx = tab.groups[g].resolvedItems.IndexOf(btn);
                if (idx >= 0)
                {
                    _group = g;
                    _item = idx;
                    return true;
                }
            }

            return false;
        }

        #endregion

        // =====================================================================

        #region Helpers

        private Tab CurrentTab => (_tab >= 0 && _tab < _tabs.Count) ? _tabs[_tab] : null;

        private NavGroup CurrentGroup {
            get {
                var t = CurrentTab;
                return (t != null && _group >= 0 && _group < t.groups.Count) ? t.groups[_group] : null;
            }
        }

        private static Vector2 SnapAxis(Vector2 raw) =>
            Mathf.Abs(raw.x) >= Mathf.Abs(raw.y)
                ? (raw.x > 0 ? Vector2.right : Vector2.left)
                : (raw.y > 0 ? Vector2.up : Vector2.down);

        // +1 / -1 / 0 шаг вдоль заданной оси (вниз/вправо = +1)
        private static int AxisStep(Vector2 dir, NavAxis axis) {
            if (axis == NavAxis.LeftRight)
                return dir.x > 0.5f ? 1 : dir.x < -0.5f ? -1 : 0;
            return dir.y < -0.5f ? 1 : dir.y > 0.5f ? -1 : 0;
        }

        private static int Step(int current, int step, int count, bool wrap) {
            if (count <= 0) return 0;
            int next = current + step;
            if (wrap) return ((next % count) + count) % count;
            return Mathf.Clamp(next, 0, count - 1);
        }

        #endregion
    }
}