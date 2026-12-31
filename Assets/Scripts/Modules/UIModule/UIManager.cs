using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace com.Modules.UIModule
{
    public class UIManager : MonoBehaviour, IUIManager
    {
        private static UIManager _instance;
        public static UIManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("UIManager", typeof(UIManager));
                    _instance = go.GetComponent<UIManager>();
                }
                return _instance;
            }
        }

        private int _currentId;
        private readonly Dictionary<UIPositionType, List<UIViewer>> _itemsPool = new Dictionary<UIPositionType, List<UIViewer>>();

        private int _underSortOrder;
        private int _defSortOrder;
        private bool _initManager;
        private StaticUIPanel _staticPanel;
        private UISubstrate _sceneSubstrate;

        // Окна, открытые сейчас: от регистрации до начала закрытия. Отдельно от _itemsPool:
        // пул чистится только в DestroyItem, а окна, снесённые через DestroyAllItems или вместе
        // со сценой, остаются в нём мёртвыми ссылками.
        private readonly HashSet<UIViewer> _openViewers = new HashSet<UIViewer>();

        // Тёмная подложка под полноэкранными окнами (см. UIBackdrop). Флаг переживает перезагрузку сцены,
        // сама подложка создаётся заново под HUD новой сцены.
        private UIBackdrop _backdrop;
        private bool _backdropVisible;

        public StaticUIPanel GetStaticPanel => _staticPanel;
        public bool IsInitManager => _initManager;
        public IUIViewer[] GetViewers => ReturnManager.Instance.GetViewers;

        /// <summary>Открыто ли сейчас хоть одно окно.</summary>
        public bool HasOpenViewers => _openViewers.Count > 0;

        /// <summary>
        /// Фаерится только на переходах «нет окон ↔ есть окна» (аргумент — HasOpenViewers).
        /// Модуль не знает, зачем это игре: HUD прячет подписчик на стороне игры.
        /// </summary>
        public event Action<bool> OnOpenViewersChanged;

        // -------------------------------------------------------------------------
        #region Lifecycle

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            foreach (var type in EnumUtils.EnumToList<UIPositionType>())
                _itemsPool[type] = new List<UIViewer>();

            ResetParameters();
            Reinstall();

            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;

            foreach (var list in _itemsPool.Values)
                foreach (var viewer in list)
                    viewer?.Destroy(quick: true, onHideComplete: false);

            _itemsPool.Clear();
            _openViewers.Clear();
            RemoveStaticPanel();
        }

        // Окна живут под HUD сцены и уходят вместе с ней без OnApproveDestroy —
        // без этой чистки они навсегда числились бы открытыми.
        private void OnSceneUnloaded(Scene scene) => PruneDeadViewers();

        public void Reinstall()
        {
#if UNITY_EDITOR
            LogSceneDiagnostics();
#endif

            var scene = FindTopSceneWithHUD(out var hud);

            if (hud == null) { Debug.LogError($"[UIManager] GameObject '{UIConfig.HUD}' not found in any loaded scene."); return; }

            var cam = FindInScene(scene, UIConfig.CAMERA_NAME);
            Camera uiCamera = cam != null ? cam.GetComponent<Camera>() : null;

            if (uiCamera == null)
            {
                // No dedicated UICamera in this scene: render popups through whatever camera the HUD canvas already uses.
                var hudCanvas = hud.GetComponent<Canvas>();
                uiCamera = hudCanvas != null && hudCanvas.worldCamera != null ? hudCanvas.worldCamera : Camera.main;

                if (uiCamera == null) { Debug.LogError($"[UIManager] GameObject '{UIConfig.CAMERA_NAME}' not found in scene '{scene.name}' and there is no fallback camera."); return; }

                Debug.LogWarning($"[UIManager] '{UIConfig.CAMERA_NAME}' not found in scene '{scene.name}' - using camera '{uiCamera.name}' for UI.");
            }

            Debug.Log($"[UIManager] Reinstall bound HUD & UICamera to scene '{scene.name}' (index {scene.buildIndex}).");

            UIInfo.AddHUD(hud.transform);
            UIInfo.AddUICamera(uiCamera);

            _sceneSubstrate = FindSubstrateInScene(scene);

            // Подложка старой сцены ушла вместе с её HUD: новая сразу в том же состоянии, без мигания игрового поля.
            if (_backdrop != null) Destroy(_backdrop.gameObject);
            _backdrop = UIBackdrop.Create(hud.transform, _backdropVisible);

            _initManager = true;
        }

        /// <summary>
        /// ДИАГНОСТИКА: выводит все загруженные сцены (в порядке scene list, сверху вниз по индексу),
        /// их активность и наличие в каждой объектов UI / UICamera. Удалить после отладки катсцены.
        /// </summary>
        private static void LogSceneDiagnostics()
        {
            var active = SceneManager.GetActiveScene();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"[UIManager] Reinstall diagnostics. sceneCount={SceneManager.sceneCount}, active='{active.name}'. Scan order — от большего индекса к меньшему:");

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                bool hasHud = FindInScene(scene, UIConfig.HUD) != null;
                bool hasCam = FindInScene(scene, UIConfig.CAMERA_NAME) != null;
                bool isActive = scene == active;
                sb.AppendLine($"  [{i}] '{scene.name}' loaded={scene.isLoaded} active={isActive} | UI={hasHud} UICamera={hasCam}");
            }

            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// Проходит по сценам сверху вниз (от последней загруженной, что в фокусе поверх остальных)
        /// и возвращает первую, где найден HUD.
        /// </summary>
        private static Scene FindTopSceneWithHUD(out GameObject hud)
        {
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                hud = FindInScene(scene, UIConfig.HUD);
                if (hud != null)
                    return scene;
            }
            hud = null;
            return default;
        }

        /// <summary>Ищет объект по имени только внутри указанной сцены (включая неактивные).</summary>
        private static GameObject FindInScene(Scene scene, string name)
        {
            // Без проверки isLoaded: в момент Awake сцена ещё грузится (isLoaded == false),
            // но корневые объекты уже доступны через GetRootGameObjects.
            if (!scene.IsValid()) return null;

            var roots = GetRootsSafe(scene);
            if (roots == null) return null;

            foreach (var root in roots)
            {
                if (root.name == name) return root;

                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name == name)
                        return child.gameObject;
            }
            return null;
        }

        /// <summary>
        /// GetRootGameObjects бросает, если сцена ещё не начала загружаться. Такую сцену пропускаем.
        /// </summary>
        private static GameObject[] GetRootsSafe(Scene scene)
        {
            try { return scene.GetRootGameObjects(); }
            catch { return null; }
        }

        /// <summary>
        /// Проявляет/скрывает сценовую подложку UISubstrate средствами DOTween.
        /// show=true — затемняем (fade in), show=false — открываем (fade out).
        /// onComplete вызывается после завершения анимации (или сразу, если подложки нет на сцене).
        /// </summary>
        public void ShowSceneSubstrate(bool show = true, Action onComplete = null)
        {
            var substrate = ResolveSceneSubstrate();
            if (substrate == null)
            {
                Debug.LogWarning($"[UIManager] ShowSceneSubstrate: '{UIConfig.SUBSTRATE_NAME}' not found in scene.");
                onComplete?.Invoke();
                return;
            }

            substrate.BlackSubstrate(show, onComplete);
        }

        /// <summary>
        /// Вспышка цветом на сценовой подложке. Тем же путём, что и затемнение сцены:
        /// подложка на сцене одна, отдельного слоя под вспышку заводить не нужно.
        /// </summary>
        public void FlashSceneSubstrate(Color color, float duration, int flashes = 3,
            float peakAlpha = 1f, Action onComplete = null)
        {
            var substrate = ResolveSceneSubstrate();
            if (substrate == null)
            {
                Debug.LogWarning($"[UIManager] FlashSceneSubstrate: '{UIConfig.SUBSTRATE_NAME}' not found in scene.");
                onComplete?.Invoke();
                return;
            }

            substrate.Flash(color, duration, flashes, peakAlpha, onComplete);
        }

        /// <summary>Мгновенно затемняет сценовую подложку (без анимации).</summary>
        public void SetSceneSubstrateBlackInstant()
        {
            ResolveSceneSubstrate()?.SetBlackInstant();
        }

        /// <summary>
        /// Проявляет/скрывает подложку конкретной сцены средствами DOTween.
        /// Нужно, когда в памяти несколько сцен с подложкой (напр. Preloader + уровень при переходе).
        /// </summary>
        public void ShowSubstrateOnScene(Scene scene, bool show, Action onComplete = null)
        {
            var substrate = FindSubstrateInScene(scene);
            if (substrate == null)
            {
                onComplete?.Invoke();
                return;
            }

            _sceneSubstrate = substrate;
            substrate.BlackSubstrate(show, onComplete);
        }

        /// <summary>
        /// Передаёт затемнение на подложку указанной сцены: мгновенно делает её чёрной,
        /// затем плавно убирает (fade out). Используется при переходе Preloader → сцена уровня.
        /// </summary>
        public void RevealSubstrateOnScene(Scene scene, Action onComplete = null)
        {
            var substrate = FindSubstrateInScene(scene);
            if (substrate == null)
            {
                onComplete?.Invoke();
                return;
            }

            _sceneSubstrate = substrate;
            substrate.SetBlackInstant();
            substrate.BlackSubstrate(false, onComplete);
        }

        private UISubstrate ResolveSceneSubstrate()
        {
            if (_sceneSubstrate == null)
            {
                // Сверху вниз до первой сцены, где есть подложка.
                for (int i = SceneManager.sceneCount - 1; i >= 0 && _sceneSubstrate == null; i--)
                    _sceneSubstrate = FindSubstrateInScene(SceneManager.GetSceneAt(i));
            }
            return _sceneSubstrate;
        }

        private static UISubstrate FindSubstrateInScene(Scene scene)
        {
            if (!scene.IsValid()) return null;

            var roots = GetRootsSafe(scene);
            if (roots == null) return null;

            foreach (var root in roots)
            {
                var substrate = root.GetComponentInChildren<UISubstrate>(true);
                if (substrate != null)
                {
                    // Гарантируем инициализацию (вызов Awake, если ещё не был).
                    if (substrate.gameObject.activeInHierarchy == false)
                        substrate.gameObject.SetActive(true);
                    return substrate;
                }
            }
            return null;
        }

        public void BlockManager() => _initManager = false;

        private void ResetParameters()
        {
            _currentId = 0;
            _underSortOrder = UIConfig.MIN_UNDER_SORT_ORDER;
            _defSortOrder = UIConfig.MIN_DEFAULT_SORT_ORDER;
        }

        #endregion

        // -------------------------------------------------------------------------
        #region Static Panel

        public StaticUIPanel AddStaticPanel<T>(T prefab) where T : StaticUIPanel
        {
            if (prefab == null) { Debug.LogError("[UIManager] AddStaticPanel: prefab is null."); return null; }

            _staticPanel = Instantiate(prefab);
            UIModuleHooks.RaiseItemCreated(_staticPanel.gameObject);

            _staticPanel.transform.SetParent(UIInfo.HUD);
            var canvas = _staticPanel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = UIInfo.UICamera;
            return _staticPanel;
        }

        public void RemoveStaticPanel()
        {
            if (_staticPanel != null)
                Destroy(_staticPanel.gameObject);
            _staticPanel = null;
        }

        #endregion

        // -------------------------------------------------------------------------
        #region Add / Destroy Items

        public virtual IUIViewer AddItem<T>(T prefab, object[] prms = null, Action[] actions = null) where T : UIViewer
        {
            if (prefab == null) { Debug.LogError("[UIManager] AddItem: prefab is null."); return null; }

            UIViewer viewer = Instantiate(prefab);
            UIModuleHooks.RaiseItemCreated(viewer.gameObject);

            RecalculateOrder(viewer, add: true);
            ShowBackdropFor(viewer);

            // Падение Initialize (обычно NRE в дочерней панели) не должно обрывать регистрацию:
            // иначе viewer остаётся в _itemsPool с занятым sort order, но без подписки на
            // OnApproveDestroy и без ReturnManager — Escape такое окно уже не закроет, а фокус
            // залипнет на предыдущей панели. Снаружи это выглядит как «весь UI сломался».
            TryInitialize(viewer, prms, actions);

            viewer.OnApproveDestroy += OnViewerDestroyed;
            ReturnManager.Instance.AddUIViewer(viewer);

            SetViewerOpen(viewer, open: true);
            UpdateFocus();
            return viewer;
        }

        public void AddItem(UIQueueContent content)
        {
            UIModuleHooks.RaiseItemCreated(content.UIViewer.gameObject);
            content.UIViewer.gameObject.SetActive(true);
            RecalculateOrder(content.UIViewer, add: true);
            ShowBackdropFor(content.UIViewer);

            // То же, что и в перегрузке выше: сломанная панель всё равно должна дойти до
            // ReturnManager, иначе очередь UIManagerQueue останется с _isShowing = true.
            TryInitialize(content.UIViewer, content.Parameters, content.Actions);

            content.UIViewer.OnApproveDestroy += OnViewerDestroyed;
            ReturnManager.Instance.AddUIViewer(content.UIViewer);
            content.UIViewer.Show();

            SetViewerOpen(content.UIViewer, open: true);
            UpdateFocus();
        }

        // Инициализация под защитой: ошибка видна в логе, но регистрация панели доводится до конца.
        private void TryInitialize(UIViewer viewer, object[] prms, Action[] actions)
        {
            try
            {
                viewer.Initialize(_currentId++, prms, actions);
            }
            catch (Exception e)
            {
                Debug.LogException(e, viewer);
            }
        }

        public virtual void DestroyItem(IUIViewer item = null, bool quick = false, bool onHideComplete = true)
        {
            if (item == null) return;

            var viewer = item as UIViewer;
            if (viewer == null) { Debug.LogError("[UIManager] DestroyItem: item is not a UIViewer."); return; }

            RecalculateOrder(viewer, add: false);
            // Закрытым окно считается с начала анимации закрытия, а не с её конца:
            // HUD возвращается вместе с исчезающим окном, без паузы на пустом экране.
            SetViewerOpen(viewer, open: false);
            viewer.Destroy(quick, onHideComplete);
            UpdateFocus();
        }

        /// <summary>
        /// Плавно (или сразу) закрывает игровое поле тёмной подложкой. Полноэкранные окна делают это сами при открытии;
        /// вызывать вручную — для экранов вне UIManager, которые уходят перед открытием окна.
        /// </summary>
        public void ShowBackdrop(bool instant = false)
        {
            _backdropVisible = true;
            if (_backdrop != null) _backdrop.Show(instant);
        }

        /// <summary>Плавно (или сразу) убирает тёмную подложку — когда начинается игра.</summary>
        public void HideBackdrop(bool instant = false)
        {
            _backdropVisible = false;
            if (_backdrop != null) _backdrop.Hide(instant);
        }

        // Полноэкранное окно проявляется на тёмной подложке, а не на игровом поле.
        private void ShowBackdropFor(UIViewer viewer)
        {
            if (viewer != null && viewer.UiType == UIType.FullScreenPanel)
                ShowBackdrop();
        }

        public virtual void DestroyAllItems()
        {
            foreach (var list in _itemsPool.Values)
                foreach (var viewer in list)
                    viewer?.Destroy(quick: true, onHideComplete: false);

            ResetParameters();
            PruneDeadViewers();
            UpdateFocus();
        }

        public virtual void DestroyItems()
        {
            foreach (var list in _itemsPool.Values)
                foreach (var viewer in list)
                    if (viewer != null && !viewer.IsUndestroy)
                        viewer.Destroy(quick: true, onHideComplete: false);

            UpdateOrderOverPanels();
            PruneDeadViewers();
            UpdateFocus();
        }

        private void SetViewerOpen(UIViewer viewer, bool open)
        {
            var had = HasOpenViewers;

            if (open) _openViewers.Add(viewer);
            else      _openViewers.Remove(viewer);

            NotifyOpenViewers(had);
        }

        /// <summary>Выкидывает окна, уничтоженные в обход OnApproveDestroy (== null ловит уничтоженный объект).</summary>
        private void PruneDeadViewers()
        {
            var had = HasOpenViewers;
            _openViewers.RemoveWhere(v => v == null);
            NotifyOpenViewers(had);
        }

        private void NotifyOpenViewers(bool had)
        {
            if (had != HasOpenViewers)
                OnOpenViewersChanged?.Invoke(HasOpenViewers);
        }

        /// <summary>
        /// Фокус получает только верхний (максимальный SortOrder) интерактивный вьюер —
        /// он один обрабатывает управление. Пул UnderAll (фон/подложки) в борьбе за фокус не участвует.
        /// </summary>
        private void UpdateFocus()
        {
            UIViewer top = null;

            foreach (var pair in _itemsPool)
            {
                if (pair.Key == UIPositionType.UnderAll) continue;

                foreach (var viewer in pair.Value)
                {
                    if (viewer == null) continue;
                    if (top == null || viewer.SortOrder > top.SortOrder)
                        top = viewer;
                }
            }

            // Сначала снимаем фокус со всех прочих, затем ставим верхнему.
            foreach (var pair in _itemsPool)
            {
                if (pair.Key == UIPositionType.UnderAll) continue;

                foreach (var viewer in pair.Value)
                {
                    if (viewer == null || viewer == top) continue;
                    viewer.SetFocus(false);
                }
            }

            top?.SetFocus(true);
        }

        private void OnViewerDestroyed(UIViewer viewer)
        {
            if (viewer == null) return;

            viewer.OnApproveDestroy -= OnViewerDestroyed;
            // Окно могли закрыть мимо DestroyItem (DestroyAllItems, прямой Destroy у вьюера).
            SetViewerOpen(viewer, open: false);
            // Only if the queue exists: Instance would create it, and this also runs while the scene is being torn down
            // ("Some objects were not cleaned up when closing the scene"). No queue - nothing was queued, nothing to release.
            if (UIManagerQueue.HasInstance)
                UIManagerQueue.Instance.DestroyView(viewer);

            if (viewer.gameObject != null)
                Destroy(viewer.gameObject);
        }

        #endregion

        // -------------------------------------------------------------------------
        #region Sort Order

        private void RecalculateOrder(UIViewer viewer, bool add)
        {
            switch (viewer.UIPositionType)
            {
                case UIPositionType.UnderAll:
                    if (add)
                    {
                        viewer.SetSortOrder(_underSortOrder++);
                        _itemsPool[UIPositionType.UnderAll].Add(viewer);
                    }
                    else
                    {
                        _itemsPool[UIPositionType.UnderAll].Remove(viewer);
                        _underSortOrder = Mathf.Max(UIConfig.MIN_UNDER_SORT_ORDER, _underSortOrder - 1);
                    }
                    break;

                case UIPositionType.Default:
                    if (add)
                    {
                        viewer.SetSortOrder(_defSortOrder++);
                        _itemsPool[UIPositionType.Default].Add(viewer);
                    }
                    else
                    {
                        _itemsPool[UIPositionType.Default].Remove(viewer);
                        _defSortOrder = Mathf.Max(UIConfig.MIN_DEFAULT_SORT_ORDER, _defSortOrder - 1);
                    }
                    UpdateOrderOverPanels();
                    break;

                case UIPositionType.OverPanels:
                    if (add)
                    {
                        var list = _itemsPool[UIPositionType.OverPanels];
                        int order = list.Count > 0 ? list[^1].SortOrder + 1 : _defSortOrder;
                        viewer.SetSortOrder(order);
                        list.Add(viewer);
                    }
                    else
                    {
                        _itemsPool[UIPositionType.OverPanels].Remove(viewer);
                    }
                    UpdateOrderOverAll();
                    break;

                case UIPositionType.OverAll:
                    if (add)
                    {
                        var list = _itemsPool[UIPositionType.OverAll];
                        int order = list.Count > 0 ? list[^1].SortOrder + 1 : _defSortOrder;
                        viewer.SetSortOrder(order);
                        list.Add(viewer);
                    }
                    else
                    {
                        _itemsPool[UIPositionType.OverAll].Remove(viewer);
                    }
                    UpdateOrderOverAll();
                    break;
            }
        }

        private void UpdateOrderOverPanels()
        {
            var panels = _itemsPool[UIPositionType.OverPanels];
            for (int i = 0; i < panels.Count; i++)
                panels[i].SetSortOrder(_defSortOrder + i);
            UpdateOrderOverAll();
        }

        private void UpdateOrderOverAll()
        {
            var panels = _itemsPool[UIPositionType.OverPanels];
            int baseOrder = panels.Count > 0 ? panels[^1].SortOrder + 1 : _defSortOrder;

            var overAll = _itemsPool[UIPositionType.OverAll];
            for (int i = 0; i < overAll.Count; i++)
            {
                if (overAll[i] == null) continue;
                overAll[i].SetSortOrder(baseOrder + i);
            }
        }

        #endregion
    }
}
