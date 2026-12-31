using UnityEngine;
using UnityEngine.InputSystem;

namespace com.ktlot.Managers
{
    /// <summary>
    /// Прячет курсор и глушит мышь там, где она не нужна. Сам ничего не решает: сцены
    /// просят об этом сами, а дальше мышь включает/выключает <c>ReturnManager</c> (очередь
    /// окон UIViewer — меню, пауза, гейм-овер...) и <see cref="com.Modules.UIModule.UIModalRegistry"/>
    /// (модалки вроде UIDialogBox, которые в очередь ReturnManager не входят). Сцены без них
    /// мышь сохраняют.
    ///
    /// Игра ходит по геймпаду и клавиатуре: меню и HUD листаются навигацией
    /// (NavigableButton / UINavigationController), и мышь ей только мешает — наведение
    /// курсора перебивает выделение, поставленное стиком, а сам курсор поверх картинки
    /// не нужен. Но пока на экране висит окно или диалог, кликнуть по кнопке мышью удобнее —
    /// поэтому мышь снова включается, пока хоть один из двух источников её просит.
    ///
    /// Глушится САМО устройство (InputSystem.DisableDevice), а не биндинги Point/Click
    /// в карте UI. Карта общая, вырезание из неё задело бы всех её читателей и переживало
    /// бы только до следующей правки ассета, а выключенное устройство просто перестаёт
    /// слать события — разом и в UI, и в геймплей.
    ///
    /// Самостоятельно поднимается при старте игры и переживает смену сцен — уже выключенный
    /// курсор не загорается заново на каждой загрузке.
    /// </summary>
    public sealed class MouseInputManager : MonoBehaviour
    {
        private static MouseInputManager _instance;
        public static MouseInputManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject(nameof(MouseInputManager), typeof(MouseInputManager));
                    _instance = go.GetComponent<MouseInputManager>();
                }
                return _instance;
            }
        }

        /// <summary>
        /// Мастер-тумблер отладки: пока true, просьбы сцен выключить мышь игнорируются,
        /// а включить — проходят. Меняй до первого обращения к <see cref="Instance"/>.
        /// </summary>
        /// <remarks>
        /// В The Kyiv Regime true: игра идёт мышью/тачем (кнопка Start, свайпы по Pointer), поэтому закрытие окна
        /// (UIIntroPanel и т.д.) не должно ни глушить мышь, ни прятать курсор.
        /// </remarks>
        public static bool AllowMouseControl = true;

        /// <summary>
        /// Поднимается при старте игры: если мышь осталась выключенной с прошлой сессии (устройство отключается
        /// на уровне InputSystem и в редакторе переживает выход из Play), при разрешённой мыши она включается заново.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (AllowMouseControl)
                _ = Instance;
        }

        private bool _applied;

        /// <summary>Открыто ли сейчас окно из очереди ReturnManager (меню/пауза/гейм-овер/...).</summary>
        private bool _uiQueueVisible;

        /// <summary>Открыт ли сейчас модальный диалог (UIModalRegistry), например UIDialogBox.</summary>
        private bool _modalVisible;

        /// <summary>Разрешена ли мышь прямо сейчас.</summary>
        public bool IsMouseEnabled => !_applied;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            // Мышь могли воткнуть уже после старта — новое устройство приходит включённым.
            InputSystem.onDeviceChange += OnDeviceChange;

            // Windows возвращает курсор при потере и возврате фокуса окна, так что одного
            // Cursor.visible = false мало.
            Application.focusChanged += OnFocusChanged;

            if (AllowMouseControl)
                SetMouseEnabled(true);

            // Модалки — статический реестр, поэтому слушаем его событием.
            com.Modules.UIModule.UIModalRegistry.OnModalStateChanged += OnModalStateChanged;
        }

        private void OnDestroy()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            Application.focusChanged -= OnFocusChanged;
            com.Modules.UIModule.UIModalRegistry.OnModalStateChanged -= OnModalStateChanged;
        }

        /// <summary>Зовёт ReturnManager: очередь окон (меню/пауза/гейм-овер/...) стала видна или опустела.</summary>
        public void SetUiQueueVisible(bool visible)
        {
            _uiQueueVisible = visible;
            ApplyUiVisibility();
        }

        private void OnModalStateChanged(bool hasModal)
        {
            _modalVisible = hasModal;
            ApplyUiVisibility();
        }

        /// <summary>Мышь нужна, пока виден хоть один из двух источников — окно очереди или модалка.</summary>
        private void ApplyUiVisibility() => SetMouseEnabled(_uiQueueVisible || _modalVisible);

        /// <summary>
        /// Включает и выключает мышь. Курсор ведём вместе с устройством: видимая, но мёртвая
        /// стрелка хуже, чем её отсутствие.
        /// </summary>
        public void SetMouseEnabled(bool enabled)
        {
            // Пока мастер-тумблер взведён, просьбы сцен выключить мышь игнорируются, а включить — проходят.
            if (!enabled && AllowMouseControl)
                return;

            _applied = !enabled;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (enabled) InputSystem.EnableDevice(mouse);
                else InputSystem.DisableDevice(mouse);
            }

            Cursor.visible = enabled;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!_applied || device is not Mouse)
                return;

            if (change is InputDeviceChange.Added or InputDeviceChange.Reconnected or InputDeviceChange.Enabled)
                InputSystem.DisableDevice(device);
        }

        private void OnFocusChanged(bool focused)
        {
            if (_applied && focused)
                Cursor.visible = false;
        }
    }
}
