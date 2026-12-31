using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace com.Modules.SoundModule
{
    /// <summary>
    /// Кладёт AudioClip'ы своей сцены в плейлисты SoundManager'а и забирает их обратно,
    /// когда сцена выгружается (если не стоит Load Once). Рядом регистрирует общие
    /// банки (<see cref="SoundBank"/>) — их клипы нужны везде и из плейлиста не уходят.
    ///
    /// Клипы регистрируются от имени сцены этого объекта. Это важно, потому что плейлист
    /// один на всю игру, а сцены накладываются: у каждого уровня и каждой комнаты может
    /// быть свой набор звуков, в том числе с теми же именами. Плейлист отдаёт клип самой
    /// свежей зарегистрировавшейся сцены — то есть той, что сейчас загружена, а не
    /// предыдущей (см. <see cref="PlayList"/>).
    ///
    /// Execution order -100: клипы обязаны попасть в плейлист раньше, чем кто-либо попросит
    /// их проиграть по имени. Со стандартным порядком Start() сценового контроллера и
    /// Start() того, кто заводит музыку (StartGameController, LevelController), не определён,
    /// и трек через раз не находился бы в плейлисте.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SoundController : MonoBehaviour
    {
        [Tooltip("Необязательно: менеджер этой сцены. Пусто — берётся SoundManager.Instance " +
                 "(единственный переживший сцены синглтон).")]
        [SerializeField] private SoundManager _soundManager;

        [Header("Клипы этой сцены")]
        [Tooltip("Уходят из плейлиста вместе с выгрузкой сцены (если не стоит Load Once).")]
        [SerializeField] private List<AudioClip> _sfxClips = new List<AudioClip>();
        [SerializeField] private List<AudioClip> _musicClips = new List<AudioClip>();

        [Header("Общие банки")]
        [Tooltip("Наборы клипов, нужных на всех сценах. Регистрируются навсегда — выгрузка " +
                 "сцены их не забирает, Load Once на них не влияет. Один и тот же банк можно " +
                 "прописать в нескольких сценах: повторная регистрация ничего не дублирует. " +
                 "При совпадении имён клип этой сцены имеет приоритет над клипом банка.")]
        [SerializeField] private List<SoundBank> _sharedBanks = new List<SoundBank>();

        [Tooltip("Клипы не привязываются к сцене и остаются в плейлисте после её выгрузки. " +
                 "Только для действительно общих на всю игру звуков: одноимённый клип из " +
                 "загруженной сцены всё равно будет иметь приоритет над ними.")]
        public bool LoadOnce;

        // Менеджер, в чьи плейлисты реально легли клипы. Кэшируется на Start, чтобы OnDisable
        // снимал их с того же менеджера: сериализованная ссылка могла указывать на дубликат
        // SoundManager, который его же Awake уничтожил как лишний.
        private SoundManager _resolved;

        // Сцена, от имени которой зарегистрированы клипы. Запоминаем на Start: в OnDisable
        // объект уже может быть оторван от сцены, и gameObject.scene вернёт не то.
        private Scene _ownerScene;

        private void Start()
        {
            _resolved = ResolveManager();
            if (_resolved == null)
            {
                Debug.LogError("[SoundController] SoundManager reference is missing.", this);
                return;
            }

            // Общие банки — всегда без владельца и без снятия в OnDisable: они на то и общие.
            foreach (var bank in _sharedBanks)
                _resolved.RegisterSharedBank(bank);

            // Load Once — регистрация без владельца: такие клипы переживают выгрузку сцены.
            _ownerScene = LoadOnce ? default : gameObject.scene;

            foreach (var clip in _sfxClips)
                if (clip != null) _resolved.SFXPlaylist.Add(clip, _ownerScene);

            foreach (var clip in _musicClips)
                if (clip != null) _resolved.MusicPlaylist.Add(clip, _ownerScene);
        }

        private void OnDisable()
        {
            if (_resolved == null || LoadOnce) return;

            // Снимаем ровно свои регистрации: тот же клип мог зарегистрировать и другой
            // SoundController в другой (ещё живой) сцене — у него запись отдельная.
            foreach (var clip in _sfxClips)
                if (clip != null) _resolved.SFXPlaylist.Remove(clip, _ownerScene);

            foreach (var clip in _musicClips)
                if (clip != null) _resolved.MusicPlaylist.Remove(clip, _ownerScene);
        }

        /// <summary>
        /// Ссылка из инспектора — только подсказка. Пережившим сцены синглтоном может оказаться
        /// не она (SoundManager.Awake убивает дубликаты), поэтому берём Instance: к моменту
        /// Start он уже выставлен любым сценовым менеджером в его Awake.
        /// </summary>
        private SoundManager ResolveManager()
        {
            if (_soundManager != null && SoundManager.Instance == _soundManager)
                return _soundManager;

            return SoundManager.Instance;
        }
    }
}
