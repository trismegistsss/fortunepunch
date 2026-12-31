using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace com.Modules.UIModule
{
    /// <summary>
    /// Держит включённой ровно одну EventSystem на все загруженные сцены.
    ///
    /// Комнаты, уровень, катсцена и главное меню — каждая сцена носит свою EventSystem,
    /// чтобы её можно было запустить в редакторе отдельно. В игре они грузятся аддитивно
    /// и оказываются в памяти одновременно: уровень плюс комната — уже две, плюс катсцена —
    /// три. Unity в этом случае каждый кадр пишет «There can be only one active Event System»
    /// и обслуживает только первую, а какая окажется первой — зависит от порядка загрузки.
    ///
    /// Убирать EventSystem из сцен нельзя — тогда сцена перестанет открываться сама по себе.
    /// Поэтому лишние гасятся в рантайме.
    ///
    /// ГЛАВНОЕ ПРАВИЛО: ноль включённых систем хуже, чем несколько. Дубли — это
    /// предупреждение в логе, а вот отсутствие <see cref="EventSystem.current"/> роняет
    /// NullReferenceException у всех, кто её читает не проверяя, — например у кнопки
    /// «дальше» в диалогах Pixel Crushers (StandardUIContinueButtonFastForward). Поэтому
    /// выбранная система обязана быть на живом и включённом объекте, а если такой нет —
    /// не гасим никого и оставляем как есть.
    ///
    /// Самостоятельно поднимается при старте игры (см. Bootstrap) — привязывать вручную
    /// в сцене или где-либо ещё не нужно.
    /// </summary>
    public sealed class EventSystemGuard : MonoBehaviour
    {
        /// <summary>Как часто проверять, что текущая система вообще есть. Раз в кадр — лишний поиск по сцене.</summary>
        private const float RecheckInterval = 0.25f;

        private EventSystem _keeper;
        private float _nextRecheckTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var go = new GameObject(nameof(EventSystemGuard), typeof(EventSystemGuard));
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;

            Enforce();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        /// <summary>
        /// Страховка на пути, о которых мы не знаем: систему могли выключить или уничтожить
        /// не через загрузку сцены (пул, скрипт сцены, DestroyItem у окна). Сама Unity
        /// обратно ничего не включит, поэтому как только текущей системы не стало —
        /// возвращаем одну. Пока она есть, здесь не делается ничего.
        /// </summary>
        private void Update()
        {
            if (EventSystem.current != null)
            {
                _nextRecheckTime = 0f;
                return;
            }

            if (Time.unscaledTime < _nextRecheckTime)
                return;

            // Чинить пробуем сразу в тот же кадр, в котором заметили пропажу: окно без
            // EventSystem.current и есть то время, когда падают её читатели. Интервал
            // тормозит только повторные попытки — когда систем в сценах нет вовсе
            // (загрузочный экран) и чинить нечего.
            Enforce();

            if (EventSystem.current == null)
                _nextRecheckTime = Time.unscaledTime + RecheckInterval;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Enforce();

        private void OnSceneUnloaded(Scene scene) => Enforce();

        private void Enforce()
        {
            // Include: гасим и те, что лежат на выключенных объектах — иначе включённая
            // позже сцена принесёт вторую активную систему уже мимо нас.
            var systems = UnityEngine.Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (systems.Length == 0)
            {
                _keeper = null;
                return;
            }

            // Проверяем не только «жива ли», но и «на включённом ли объекте»: выбранная
            // система на выключенном объекте не станет current, и мы остались бы с нулём.
            if (!IsUsable(_keeper))
            {
                _keeper = PickKeeper(systems);

                if (_keeper != null)
                    Debug.Log($"[EventSystemGuard] Active EventSystem: '{_keeper.name}' " +
                              $"in scene '{_keeper.gameObject.scene.name}' ({systems.Length} in memory).");
            }

            // Ни одной пригодной — не трогаем вообще ничего. Лучше предупреждение о дублях,
            // чем сцена без EventSystem.
            if (_keeper == null)
                return;

            for (var i = 0; i < systems.Length; i++)
                Apply(systems[i], keep: systems[i] == _keeper);
        }

        /// <summary>Система существует и лежит на включённом объекте — значит её можно сделать текущей.</summary>
        private static bool IsUsable(EventSystem system) =>
            system != null && system.gameObject.activeInHierarchy;

        /// <summary>
        /// Выбирает, кого оставить. Приоритет у той, что Unity уже считает текущей: если
        /// сцены успели поработать до нас, менять фокус ввода на ходу незачем.
        /// null = пригодных нет, звать Apply нельзя.
        /// </summary>
        private static EventSystem PickKeeper(EventSystem[] systems)
        {
            var current = EventSystem.current;

            if (IsUsable(current))
            {
                for (var i = 0; i < systems.Length; i++)
                {
                    if (systems[i] == current)
                        return current;
                }
            }

            for (var i = 0; i < systems.Length; i++)
            {
                if (IsUsable(systems[i]))
                    return systems[i];
            }

            return null;
        }

        /// <summary>
        /// Гасит саму систему и модуль ввода рядом с ней. Компонентами, а не объектом целиком:
        /// на объекте EventSystem в чужой сцене может висеть что-то ещё, и выключать это
        /// заодно мы не вправе. Выключенная EventSystem не тикает и снимает себя с учёта —
        /// предупреждение уходит, а модуль без своей системы не обрабатывает ввод.
        /// </summary>
        private static void Apply(EventSystem system, bool keep)
        {
            if (system == null)
                return;

            if (system.enabled != keep)
                system.enabled = keep;

            if (system.TryGetComponent<BaseInputModule>(out var module) && module.enabled != keep)
                module.enabled = keep;
        }
    }
}
