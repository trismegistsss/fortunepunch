using System.Collections.Generic;
using com.KTLOT.Config.InputActions;
using com.ktlot.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace com.Modules.UIModule
{
    /// <summary>
    /// Кнопка «назад»: закрывает верхнее открытое окно.
    ///
    /// Сценами не управляет. Раньше здесь был ещё стек сцен: если открытых окон не осталось,
    /// «назад» снимал с него верхний buildIndex и звал SceneManager.LoadSceneAsync(index) —
    /// то есть Single-загрузку, сносящую вообще всё загруженное. Стек при этом наполнялся
    /// переходами между комнатами (комната выгружается, активной становится следующая),
    /// так что после нескольких переходов нажатие «назад» в игре выгружало L01_Test вместе
    /// с HUD, UICamera и AudioListener и оставляло в памяти одну комнату. Механикой никто
    /// не пользовался: все меню проекта — панели UIViewer, а не отдельные сцены.
    /// </summary>
    public sealed class ReturnManager : MonoBehaviour
    {
        private static ReturnManager _instance;
        public static ReturnManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject(nameof(ReturnManager), typeof(ReturnManager));
                    _instance = go.GetComponent<ReturnManager>();
                }
                return _instance;
            }
        }

        /// <summary>Имя вьюера главного меню: оно закрытию по «назад» не подлежит.</summary>
        private const string MainMenuPanelName = "UIMainMenuPanel";

        private InputActionAsset _inputAsset;

        private InputActionMap _uiMap;
        private InputAction _back;

        private List<UIViewer> _uiViewers;

        /// <summary>Была ли очередь окон непустой на момент последнего изменения — чтобы не дёргать мышь на каждый чих.</summary>
        private bool _hadVisibleWindow;

        public IUIViewer[] GetViewers => _uiViewers.ToArray();

        public void LoadPrevious()
        {
            // Модальные диалоги (UIDialogBox) не входят в список окон: они лежат под
            // UIDialogManager. Пока такой диалог открыт, «назад» отменяет его, а не окно
            // под ним — иначе окно закрывалось бы, а диалог оставался висеть.
            if (UIModalRegistry.ConsumedBackThisFrame) return;
            if (UIModalRegistry.TryCancelTop()) return;

            if (_uiViewers.Count == 0) return;

            if (!_uiViewers[^1]) return;

            // MainMenu can't be hidden
            if (_uiViewers[^1].name == MainMenuPanelName) return;

            // Окно само решает, закрывается ли оно кнопкой «назад» (UIGameOver — нет).
            if (!_uiViewers[^1].IsCloseByReturn) return;

            UIManager.Instance.DestroyItem(_uiViewers[^1]);
        }

        public void AddUIViewer(UIViewer viewer)
        {
            viewer.OnApproveShow += OnUIViewerAdd;
            viewer.OnApproveDestroy += OnUIViewerDestroy;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _uiViewers = new List<UIViewer>();

            // Без InputActionIconProvider в сцене конфига нет (в The Kyiv Regime его нет) - берём проектный ассет действий.
            var config = InputActionIconProvider.GetConfig();
            _inputAsset = config != null && config.inputActionsAsset != null ? config.inputActionsAsset : InputSystem.actions;

            if (_inputAsset == null)
            {
                Debug.LogWarning("[ReturnManager] InputActionAsset не назначен - кнопка «назад» отключена.");
                return;
            }

            _uiMap = _inputAsset.FindActionMap("UI", throwIfNotFound: false);
            if (_uiMap == null)
            {
                Debug.LogError("[ReturnManager] Карта 'UI' не найдена в InputActionAsset.");
                return;
            }

            _back = _uiMap.FindAction("Back");
        }

        private void OnDestroy()
        {
            _uiViewers?.Clear();
        }

        private void Update()
        {
            if (_back != null && _back.WasPressedThisFrame())
                LoadPrevious();
        }

        private void OnUIViewerAdd(UIViewer viewer)
        {
            _uiViewers.Add(viewer);
            viewer.OnApproveShow -= OnUIViewerAdd;
            UpdateMouseState();
        }

        private void OnUIViewerDestroy(UIViewer viewer)
        {
            _uiViewers.Remove(viewer);
            UpdateMouseState();
        }

        private void UpdateMouseState()
        {
            bool hasVisibleWindow = _uiViewers.Count > 0;
            if (hasVisibleWindow == _hadVisibleWindow) return;

            // Раньше здесь глушили мышь, пока окон нет. Игра идёт мышью/тачем и клавиатурой одновременно,
            // поэтому мышь больше не прячется и не отключается ни при каких окнах.
            _hadVisibleWindow = hasVisibleWindow;
        }
    }
}
