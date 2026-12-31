using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace com.Modules.SoundModule
{
    public class SoundManager : MonoBehaviour, ISoundManager
    {
        private static SoundManager _instance;
        public static SoundManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("SoundManager", typeof(SoundManager));
                    _instance = go.GetComponent<SoundManager>();
                }
                return _instance;
            }
        }

        /// <summary>True while the singleton exists - check it where Instance must not create one (OnDestroy, quitting).</summary>
        public static bool HasInstance => _instance != null;

        [Header("Pool")]
        [Tooltip("Pre-allocated AudioSource count. Should cover max concurrent sounds.")]
        public int PoolSize = 16;
        [Tooltip("Allow pool to grow beyond PoolSize at runtime.")]
        public bool PoolCanExpand = true;

        [Header("Mixer")]
        public AudioMixer AudioMixer;

        public IPlaylist SFXPlaylist { get; private set; }
        public IPlaylist MusicPlaylist { get; private set; }

        public float MusicVolume { get; set; }
        public float SFXVolume { get; set; }
        public bool IsMuteMusic => SoundConfig.MUTE_MUSIC;
        public bool IsMuteSfx => SoundConfig.MUTE_SFX;

        private SoundAudioPool _pool;
        private List<SoundEntry> _sounds;

        // Источники, которые гаснут в тишину и по концу фейда будут остановлены. Пока фейд
        // идёт, запись в _sounds ещё жива — но это уже уходящий звук, а не то, что «играет».
        private readonly HashSet<AudioSource> _stoppingSources = new HashSet<AudioSource>();

        // -------------------------------------------------------------------------
        #region Lifecycle

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                // Сносим ТОЛЬКО лишний компонент, а не объект.
                //
                // Объект "SoundManager" копируется из сцены в сцену целиком, и на нём же
                // висит SoundController со списком клипов ИМЕННО ЭТОЙ сцены. Destroy(gameObject)
                // забирал список вместе с объектом: Start контроллера уже не выполнялся, клипы
                // сцены никогда не попадали в плейлист, и играть продолжало то, что осталось от
                // предыдущей сцены. Компонент убираем — контроллер живёт дальше и регистрирует
                // свои клипы в переживший сцены синглтон (он же SoundManager.Instance).
                Destroy(this);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            AudioMixer = AudioMixer ?? Resources.Load<AudioMixer>("GameAM");
            MusicVolume = SoundConfig.MUSIC_VOLUME;
            SFXVolume = SoundConfig.SFX_VOLUME;

            MusicPlaylist = new PlayList();
            SFXPlaylist = new PlayList();

            _sounds = new List<SoundEntry>();
            _pool = new SoundAudioPool();
            _pool.FillPool(PoolSize, transform);

            // Общий банк игры (Resources/GameSoundBank): все SFX и голоса, доступные на любой сцене по имени.
            RegisterSharedBank(Resources.Load<SoundBank>(SoundConfig.SHARED_BANK_RESOURCE));

            SceneManager.activeSceneChanged += OnSceneChanged;
            SceneManager.sceneUnloaded += OnSceneUnloaded;

            MuteAll(SoundConfig.MUTE_MUSIC, SoundConfig.MUTE_SFX);
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        /// <summary>
        /// Настоящая приостановка приложения (сворачивание на мобильных, пауза плеймода
        /// в редакторе) — звук глушим: система ждёт, что фоновое приложение молчит.
        ///
        /// Возврат безопасен: ResumeAllSounds сам молчит, пока держится тишина, — иначе
        /// возврат посреди катсцены вернул бы музыку поверх видео.
        ///
        /// На потерю фокуса (OnApplicationFocus) не реагируем сознательно. В Player Settings
        /// стоит Run In Background, игра за окном продолжает жить — и глушить ей звук значит
        /// получить работающую, но немую игру. Alt-tab музыку больше не обрывает.
        /// </summary>
        private void OnApplicationPause(bool pause)
        {
            if (pause) PauseAllSounds(); else ResumeAllSounds();
        }

        /// <summary>
        /// Сцена выгружена — её клипы больше не часть плейлиста. Обычно их уже снял
        /// OnDisable своего SoundController, но полагаться только на него нельзя: объект могли
        /// выключить или уничтожить раньше. Без этой уборки чужой одноимённый клип продолжил
        /// бы находиться поиском и заглушать звук текущей сцены.
        /// </summary>
        private void OnSceneUnloaded(Scene scene)
        {
            MusicPlaylist?.RemoveScene(scene);
            SFXPlaylist?.RemoveScene(scene);
        }

        private void OnSceneChanged(Scene prev, Scene next)
        {
            if (_sounds == null) return;
            for (int i = _sounds.Count - 1; i >= 0; i--)
            {
                var e = _sounds[i];
                if (!e.Persistent && (e.Source == null || !e.Source.isPlaying))
                {
                    _pool.FreeSound(e.Source);
                    _sounds.RemoveAt(i);
                }
            }
        }

        #endregion

        // -------------------------------------------------------------------------
        #region Music

        public void PlayMusic(string clipName, bool loop = true, bool persistent = false)
            => PlayMusic(clipName, MusicVolume, loop, persistent);

        public void PlayMusic(string clipName, float volume, bool loop = true, bool persistent = false)
        {
            AudioClip clip = MusicPlaylist.FindByName(clipName);
            if (clip == null)
            {
                Debug.LogWarning($"[SoundManager] Music clip '{clipName}' not found in playlist.");
                return;
            }
            PlayMusicInternal(clip, volume, loop, persistent);
        }

        public void PlayMusic(AudioClip clip, float volume, bool loop = true)
        {
            if (clip == null) return;
            PlayMusicInternal(clip, volume, loop, false);
        }

        /// <summary>
        /// Заводит трек с нуля громкости и плавно выводит его на MusicVolume. Если трек уже
        /// играет (в том числе как раз затухает), просто возвращает его на полную громкость —
        /// повторный запрос той же темы не рвёт звук.
        /// </summary>
        public void PlayMusicFadeIn(string clipName, float duration, bool loop = true, bool persistent = false)
        {
            AudioClip clip = MusicPlaylist.FindByName(clipName);
            if (clip == null)
            {
                Debug.LogWarning($"[SoundManager] Music clip '{clipName}' not found in playlist.");
                return;
            }

            PlayMusicFadeIn(clip, duration, loop, persistent);
        }

        /// <summary>
        /// То же самое по готовому клипу. Нужно тем, кто сам разрешил имя в плейлисте и
        /// держится за конкретный ассет, а не за имя: имена между сценами повторяются.
        /// </summary>
        public void PlayMusicFadeIn(AudioClip clip, float duration, bool loop = true, bool persistent = false)
        {
            if (clip == null) return;

            AudioSource source = PlayMusicInternal(clip, 0f, loop, persistent);
            FadeSourceTo(source, MusicVolume, duration, stopOnComplete: false);
        }

        private AudioSource PlayMusicInternal(AudioClip clip, float volume, bool loop, bool persistent)
        {
            // Сравниваем ассет, а не имя: у нового уровня может быть своя дорожка под тем
            // же именем, и проверка по имени сочла бы её уже играющей — и оставила звучать трек
            // предыдущего уровня.
            if (TryFindClipEntry(clip, SongType.Music, out SoundEntry playing))
                return playing.Source; // already playing

            int id = clip.name.GetHashCode();

            AudioSource source = _pool.GetAvailable(PoolCanExpand, transform);
            if (source == null)
            {
                Debug.LogError("[SoundManager] Pool exhausted — no AudioSource available for music.");
                return null;
            }

            ConfigureSource(source, clip, volume, loop, SoundConfig.MUTE_MUSIC);
            source.Play();

            // Под катсценой тема всё равно заводится, но молчит до снятия тишины — см. SilenceScope.
            // Так же под меню паузы — см. SetMusicPaused.
            if (IsSilenced || _musicPaused)
                source.Pause();

            if (_sounds != null)
                _sounds.Add(new SoundEntry { ID = id, Clip = clip, Track = SongType.Music, Source = source, Persistent = persistent });

            return source;
        }

        /// <summary>
        /// Кладёт клипы банка в плейлисты как общие — без владельца, то есть навсегда: выгрузка
        /// сцены их не забирает. Повторный вызов с тем же банком ничего не дублирует, поэтому
        /// банк можно спокойно прописать сразу в нескольких сценах.
        ///
        /// Приоритет у общих клипов ниже, чем у клипов загруженной сцены (см. PlayList): банк —
        /// это то, что доступно везде, а не то, что перебивает звук конкретной сцены.
        /// </summary>
        public void RegisterSharedBank(SoundBank bank)
        {
            if (bank == null) return;

            var music = bank.MusicClips;
            for (int i = 0; i < music.Count; i++)
                if (music[i] != null) MusicPlaylist.Add(music[i]);

            var sfx = bank.SfxClips;
            for (int i = 0; i < sfx.Count; i++)
                if (sfx[i] != null) SFXPlaylist.Add(sfx[i]);
        }

        /// <summary>Играет ли сейчас трек с таким именем (музыкальная дорожка).</summary>
        public bool IsMusicPlaying(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return false;
            return TryFindEntry(clipName.GetHashCode(), SongType.Music, out _);
        }

        public void PauseMusic(string clipName)
        {
            if (TryFindEntry(clipName.GetHashCode(), SongType.Music, out SoundEntry e))
                e.Source?.Pause();
        }

        public void ResumeMusic(string clipName)
        {
            if (TryFindEntry(clipName.GetHashCode(), SongType.Music, out SoundEntry e))
                e.Source?.Play();
        }

        public void StopMusic(string clipName)
        {
            if (_sounds == null) return;
            int id = clipName.GetHashCode();
            for (int i = _sounds.Count - 1; i >= 0; i--)
            {
                if (_sounds[i].ID == id && _sounds[i].Track == SongType.Music)
                {
                    DOTween.Kill(_sounds[i].Source);
                    _pool.FreeSound(_sounds[i].Source);
                    _sounds.RemoveAt(i);
                    return;
                }
            }
        }

        public void StopAllMusic()
        {
            if (_sounds == null) return;
            for (int i = _sounds.Count - 1; i >= 0; i--)
            {
                if (_sounds[i].Track == SongType.Music)
                {
                    DOTween.Kill(_sounds[i].Source);
                    _pool.FreeSound(_sounds[i].Source);
                    _sounds.RemoveAt(i);
                }
            }
        }

        /// <summary>Играет ли сейчас именно этот клип (музыкальная дорожка).</summary>
        public bool IsMusicPlaying(AudioClip clip) => TryFindClipEntry(clip, SongType.Music, out _);

        /// <summary>
        /// Играет ли клип и при этом не гаснет в тишину. В отличие от IsMusicPlaying,
        /// трек посреди фейда на остановку сюда не попадает: через долю секунды его не будет.
        /// </summary>
        public bool IsMusicActive(AudioClip clip) =>
            TryFindClipEntry(clip, SongType.Music, out SoundEntry e) && !_stoppingSources.Contains(e.Source);

        /// <summary>
        /// Снимок всей играющей сейчас музыки. Нужен тем, кто временно подменяет тему
        /// (катсцена, бой, фидбек) и обязан потом вернуть звук ровно таким, каким он был:
        /// по именам это не восстановить — одноимённые дорожки разных сцен разные ассеты,
        /// а loop/persistent имя не хранит вовсе.
        ///
        /// Треки, которые сейчас гаснут на остановку, в снимок не входят: их уже сняли, и
        /// «вернуть как было» не должно их воскрешать. Иначе подмена, начатая посреди чужого
        /// фейда (смена темы, прошлый Stop того же фидбека), по возврату заводила бы в цикл
        /// трек, который давно должен был замолчать.
        /// </summary>
        public List<MusicState> CaptureMusic()
        {
            var states = new List<MusicState>();
            if (_sounds == null) return states;

            for (int i = 0; i < _sounds.Count; i++)
            {
                SoundEntry e = _sounds[i];
                if (e.Track != SongType.Music || e.Clip == null || e.Source == null) continue;
                if (_stoppingSources.Contains(e.Source)) continue;

                states.Add(new MusicState { Clip = e.Clip, Loop = e.Source.loop, Persistent = e.Persistent });
            }
            return states;
        }

        /// <summary>
        /// Останавливает конкретный трек по ассету. Отличается от версии по имени тем, что
        /// снимет именно этот клип, а не первый попавшийся одноимённый из другой сцены.
        /// </summary>
        public void StopMusic(AudioClip clip)
        {
            if (_sounds == null || clip == null) return;

            for (int i = _sounds.Count - 1; i >= 0; i--)
            {
                if (_sounds[i].Clip != clip || _sounds[i].Track != SongType.Music) continue;

                DOTween.Kill(_sounds[i].Source);
                _pool.FreeSound(_sounds[i].Source);
                _sounds.RemoveAt(i);
                return;
            }
        }

        /// <summary>Плавно уводит в тишину конкретный трек (по ассету) и освобождает его источник.</summary>
        public void FadeOutMusic(AudioClip clip, float duration, bool stopOnComplete = true)
        {
            if (!TryFindClipEntry(clip, SongType.Music, out SoundEntry e)) return;
            FadeSourceTo(e.Source, 0f, duration, stopOnComplete);
        }

        #endregion

        // -------------------------------------------------------------------------
        #region SFX

        public AudioSource PlaySFX(string clipName, float volume = -1f, bool loop = false)
        {
            AudioClip clip = SFXPlaylist.FindByName(clipName);
            if (clip == null)
            {
                Debug.LogWarning($"[SoundManager] SFX clip '{clipName}' not found in playlist.");
                return null;
            }
            return PlaySFX(clip, volume, loop);
        }

        public AudioSource PlaySFX(AudioClip clip, float volume = -1f, bool loop = false)
        {
            if (clip == null) return null;

            // Идёт катсцена: разовый звук просто не звучит и никуда не откладывается.
            if (IsSilenced) return null;

            float vol = volume < 0f ? SFXVolume : volume;

            AudioSource source = _pool.GetAvailable(PoolCanExpand, transform);
            if (source == null)
            {
                Debug.LogError("[SoundManager] Pool exhausted — no AudioSource available for SFX.");
                return null;
            }

            ConfigureSource(source, clip, vol, loop, SoundConfig.MUTE_SFX);
            source.Play();

            int id = clip.name.GetHashCode();
            if (_sounds != null)
                _sounds.Add(new SoundEntry { ID = id, Clip = clip, Track = SongType.SFX, Source = source });

            if (!loop)
                StartCoroutine(_pool.AutoRecycle(clip.length, source, clip, () => RemoveEntry(source)));

            return source;
        }

        public void PlaySFXOneShot(string clipName)
        {
            if (IsSilenced) return;

            // Пустое имя — штатная настройка «без звука» (пустое поле на NavigableButton,
            // ShowSound = null у окна), а не ошибка: выходим до поиска, чтобы не сыпать лог.
            if (string.IsNullOrEmpty(clipName)) return;

            AudioClip clip = SFXPlaylist.FindByName(clipName);
            if (clip == null) return;

            AudioSource source = _pool.GetAvailable(PoolCanExpand, transform);
            if (source == null) return;

            source.gameObject.SetActive(true);

            // Источник пришёл из пула: на нём могли остаться громкость/луп/фейд от прошлого
            // звука (в т.ч. music, доведённая фейдом до нуля). PlayOneShot домножает свой
            // volumeScale на source.volume — без сброса one-shot прозвучал бы тише или вовсе молча.
            DOTween.Kill(source);
            source.clip = null;
            source.volume = 1f;
            source.loop = false;
            source.pitch = 1f;
            source.spatialBlend = 0f;
            source.mute = SoundConfig.MUTE_SFX;

            source.PlayOneShot(clip, SFXVolume);
            StartCoroutine(_pool.AutoRecycle(clip.length, source, null, null));
        }

        public void StopSFX(AudioSource source)
        {
            if (_pool.FreeSound(source))
                RemoveEntry(source);
        }

        #endregion

        // -------------------------------------------------------------------------
        #region Global Controls

        public void StopAllSounds()
        {
            if (_sounds == null) return;
            for (int i = _sounds.Count - 1; i >= 0; i--)
            {
                DOTween.Kill(_sounds[i].Source);
                _pool.FreeSound(_sounds[i].Source);
            }
            _sounds.Clear();
        }

        private readonly List<AudioSource> _gameSfxPaused = new List<AudioSource>();

        /// <summary>
        /// Ставит на паузу уже играющие разовые звуки (PlaySFXOneShot не регистрируется в _sounds, поэтому PauseAllSounds
        /// их не видит): реплики и эффекты игры, когда открывается окно со своим звуком. Источник не освобождается —
        /// иначе его мог бы занять звук окна, а AutoRecycle старого звука потом оборвал бы чужой.
        /// </summary>
        public void PauseGameSfx()
        {
            if (_pool == null) return;

            foreach (AudioSource source in _pool.Sources)
            {
                if (source == null || !source.gameObject.activeInHierarchy || !source.isPlaying || IsTracked(source)) continue;

                source.Pause();
                _gameSfxPaused.Add(source);
            }
        }

        /// <summary>Снимает паузу, поставленную PauseGameSfx (resume = false — звуки просто забываются: сцена перезагрузится).</summary>
        public void ResumeGameSfx(bool resume)
        {
            if (resume && !IsSilenced)
            {
                foreach (AudioSource source in _gameSfxPaused)
                    if (source != null && source.gameObject.activeInHierarchy) source.UnPause();
            }

            _gameSfxPaused.Clear();
        }

        private bool IsTracked(AudioSource source)
        {
            if (_sounds == null) return false;
            for (int i = 0; i < _sounds.Count; i++)
                if (_sounds[i].Source == source) return true;
            return false;
        }

        private readonly List<AudioSource> _sfxPausedByMenu = new List<AudioSource>();

        /// <summary>
        /// Меню паузы: все играющие эффекты (разовые и зацикленные, например звук весов) замолкают на месте и продолжаются
        /// после снятия паузы. Звуки, начатые уже после паузы, играют как обычно - клики самого меню не глушатся.
        /// except - клип, который не трогаем (клик кнопки, нажатой в момент паузы). Музыку не трогает
        /// (см. <see cref="FadeMusicVolume"/> и <see cref="SetMusicPaused"/>).
        /// </summary>
        public void SetSfxPaused(bool paused, string except = null)
        {
            if (paused)
            {
                if (_pool == null) return;

                foreach (AudioSource source in _pool.Sources)
                {
                    if (source == null || !source.gameObject.activeInHierarchy || !source.isPlaying) continue;
                    if (source.clip != null && source.clip.name == except) continue;
                    if (IsMusicSource(source)) continue;

                    source.Pause();
                    _sfxPausedByMenu.Add(source);
                }
            }
            else
            {
                if (!IsSilenced)
                {
                    foreach (AudioSource source in _sfxPausedByMenu)
                        if (source != null && source.gameObject.activeInHierarchy) source.UnPause();
                }

                _sfxPausedByMenu.Clear();
            }
        }

        private bool IsMusicSource(AudioSource source)
        {
            if (_sounds == null) return false;
            for (int i = 0; i < _sounds.Count; i++)
                if (_sounds[i].Source == source && _sounds[i].Track == SongType.Music) return true;
            return false;
        }

        private bool _musicPaused;

        /// <summary>True while the game's pause menu holds the music (see <see cref="SetMusicPaused"/>).</summary>
        public bool IsMusicPaused => _musicPaused;

        /// <summary>
        /// Pause menu: every music track stops where it is and goes on from there when the pause is lifted. Music started
        /// meanwhile starts paused too. SFX are not touched (the menu's own clicks still sound).
        /// </summary>
        public void SetMusicPaused(bool paused)
        {
            if (_musicPaused == paused) return;
            _musicPaused = paused;

            if (_sounds == null) return;
            foreach (var e in _sounds)
            {
                if (e.Track != SongType.Music || e.Source == null) continue;

                if (paused) e.Source.Pause();
                else if (!IsSilenced) e.Source.UnPause();
            }
        }

        public void PauseAllSounds()
        {
            if (_sounds == null) return;
            foreach (var e in _sounds)
                e.Source?.Pause();
        }

        /// <summary>
        /// Снимает паузу со всего, что её получило. Именно UnPause, а не Play: источники
        /// в пуле переиспользуются, и Play перезапустил бы с начала те одноразовые SFX,
        /// что успели доиграть до паузы. UnPause на остановленном источнике не делает ничего.
        /// </summary>
        public void ResumeAllSounds()
        {
            // Пока держится тишина (идёт катсцена), возобновлять нечего — и никто со стороны
            // не должен её снять. Снимает только закрытие последнего SilenceScope.
            if (IsSilenced) return;

            if (_sounds == null) return;
            foreach (var e in _sounds)
            {
                // The pause menu keeps holding the music.
                if (_musicPaused && e.Track == SongType.Music) continue;
                e.Source?.UnPause();
            }
        }

        #endregion

        // -------------------------------------------------------------------------
        #region Silence (катсцены)

        private int _silenceCount;

        /// <summary>Звук менеджера заглушён (держится хотя бы один <see cref="SilenceScope"/>).</summary>
        public bool IsSilenced => _silenceCount > 0;

        /// <summary>
        /// Глушит весь звук на время жизни возвращённого scope. Нужно катсценам:
        /// у видео своя звуковая дорожка, и музыка с эффектами поверх неё лишние.
        ///
        /// Пока scope жив:
        /// • всё играющее стоит на паузе;
        /// • новые SFX просто не запускаются — это разовые события, которые нечего копить;
        /// • новая музыка заводится, но сразу ставится на паузу и зазвучит после снятия. Музыка —
        ///   это состояние, а не событие: если её просто отбросить, смена темы, случившаяся под
        ///   катсцену (добили последнего врага, умер игрок), осталась бы без звука навсегда.
        ///
        /// Scope, а не пара Silence/Unsilence: катсцену могут оборвать (выгрузка сцены, остановка
        /// корутины), и Unity диспозит итератор — звук вернётся сам. Счётчик — на случай
        /// вложенных источников тишины.
        ///
        /// <example><code>
        /// using (SoundManager.Instance.SilenceScope())
        ///     yield return PlayVideo();
        /// </code></example>
        /// </summary>
        public IDisposable SilenceScope() => new SilenceHandle(this);

        private void PushSilence()
        {
            _silenceCount++;
            if (_silenceCount == 1)
                PauseAllSounds();
        }

        private void PopSilence()
        {
            if (_silenceCount == 0) return;

            _silenceCount--;
            if (_silenceCount == 0)
                ResumeAllSounds();
        }

        private sealed class SilenceHandle : IDisposable
        {
            private SoundManager _owner;

            public SilenceHandle(SoundManager owner)
            {
                _owner = owner;
                _owner.PushSilence();
            }

            // Dispose может прийти повторно (using внутри итератора + ручная остановка) —
            // снимаем тишину ровно один раз, иначе счётчик уедет за чужие scope'ы.
            public void Dispose()
            {
                if (_owner == null) return;

                _owner.PopSilence();
                _owner = null;
            }
        }

        public void MuteMusic(bool mute)
        {
            SoundConfig.MUTE_MUSIC = mute;
            if (AudioMixer != null) AudioMixer.SetFloat("GameVolume", mute ? -80f : 0f);
            ApplyMute(SongType.Music, mute);
        }

        public void MuteSound(bool mute)
        {
            SoundConfig.MUTE_SFX = mute;
            ApplyMute(SongType.SFX, mute);
        }

        public void MuteAll(bool muteMusic, bool muteSound)
        {
            MuteMusic(muteMusic);
            MuteSound(muteSound);
        }

        public void SetMusicVolume(float volume)
        {
            MusicVolume = volume;
            ApplyVolume(SongType.Music, volume);
        }

        public void SetSoundVolume(float volume)
        {
            SFXVolume = volume;
            ApplyVolume(SongType.SFX, volume);
        }

        public event Action<SongType, float> OnVolumeChanged;

        public void FadeMusicVolume(string clipName, float targetVolume, float duration)
        {
            if (!TryFindEntry(clipName.GetHashCode(), SongType.Music, out SoundEntry e)) return;
            FadeSourceTo(e.Source, targetVolume, duration, stopOnComplete: false);
        }

        /// <summary>Плавно уводит трек в тишину и (по умолчанию) освобождает его источник.</summary>
        public void FadeOutMusic(string clipName, float duration, bool stopOnComplete = true)
        {
            if (!TryFindEntry(clipName.GetHashCode(), SongType.Music, out SoundEntry e)) return;
            FadeSourceTo(e.Source, 0f, duration, stopOnComplete);
        }

        /// <summary>
        /// Плавно уводит в тишину всю играющую музыку. Именно это нужно на переходе из меню
        /// в Preloader: музыка не обрывается на полуслове, а гаснет в 0 вместе с затемнением.
        /// </summary>
        public void FadeOutAllMusic(float duration, bool stopOnComplete = true)
        {
            if (_sounds == null) return;

            // Снимок: OnComplete фейда освобождает источник и меняет _sounds прямо во время обхода.
            var sources = new List<AudioSource>();
            for (int i = 0; i < _sounds.Count; i++)
                if (_sounds[i].Track == SongType.Music && _sounds[i].Source != null)
                    sources.Add(_sounds[i].Source);

            for (int i = 0; i < sources.Count; i++)
                FadeSourceTo(sources[i], 0f, duration, stopOnComplete);
        }

        /// <summary>
        /// Общий фейд громкости источника. SetUpdate(true) — фейд обязан идти и на нулевом
        /// timeScale (пауза, экран смерти), иначе музыка замирала бы на середине перехода.
        /// </summary>
        private void FadeSourceTo(AudioSource source, float targetVolume, float duration, bool stopOnComplete)
        {
            if (source == null) return;

            DOTween.Kill(source);

            // Новый фейд отменяет прежний, а с ним и прежнее решение «остановить по концу»:
            // трек, который начали гасить и тут же снова подняли, уже не уходящий.
            bool stopping = stopOnComplete && targetVolume <= 0f;
            if (stopping) _stoppingSources.Add(source);
            else          _stoppingSources.Remove(source);

            if (duration <= 0f)
            {
                if (stopping) StopSource(source);
                else source.volume = targetVolume;
                return;
            }

            DOTween.To(() => source.volume, v => source.volume = v, targetVolume, duration)
                   .SetId(source)
                   .SetEase(Ease.Linear)
                   .SetUpdate(true)
                   .OnComplete(() =>
                   {
                       if (stopOnComplete && targetVolume <= 0f)
                           StopSource(source);
                   });
        }

        /// <summary>Снимает источник с воспроизведения и возвращает его в пул.</summary>
        private void StopSource(AudioSource source)
        {
            if (source == null) return;
            DOTween.Kill(source);
            _stoppingSources.Remove(source);
            if (_pool.FreeSound(source))
                RemoveEntry(source);
        }

        #endregion

        // -------------------------------------------------------------------------
        #region Helpers

        private void ConfigureSource(AudioSource source, AudioClip clip, float volume, bool loop, bool mute)
        {
            // Источник берётся из пула и мог остаться с недоигранным фейдом громкости —
            // иначе старый твин продолжил бы крутить volume уже нового трека.
            DOTween.Kill(source);
            // Пометка «гаснет» осталась бы от прошлого трека, если его сняли мимо StopSource.
            _stoppingSources.Remove(source);

            source.clip = clip;
            source.volume = volume;
            source.loop = loop;
            source.mute = mute;
            source.pitch = 1f;
            source.spatialBlend = 0f;
        }

        /// <summary>
        /// Ищет запись по самому ассету. Нужно там, где имени недостаточно: одно и то же
        /// имя могут носить разные клипы из разных сцен.
        /// </summary>
        private bool TryFindClipEntry(AudioClip clip, SongType track, out SoundEntry entry)
        {
            entry = default;
            if (_sounds == null || clip == null) return false;

            for (int i = 0; i < _sounds.Count; i++)
            {
                if (_sounds[i].Clip != clip || _sounds[i].Track != track) continue;

                entry = _sounds[i];
                return true;
            }
            return false;
        }

        private bool TryFindEntry(int id, SongType track, out SoundEntry entry)
        {
            entry = default;
            if (_sounds == null) return false;
            for (int i = 0; i < _sounds.Count; i++)
            {
                if (_sounds[i].ID == id && _sounds[i].Track == track)
                {
                    entry = _sounds[i];
                    return true;
                }
            }
            return false;
        }

        private void RemoveEntry(AudioSource source)
        {
            if (_sounds == null) return;
            for (int i = _sounds.Count - 1; i >= 0; i--)
                if (_sounds[i].Source == source)
                { _sounds.RemoveAt(i); return; }
        }

        private void ApplyVolume(SongType track, float volume)
        {
            if (_sounds == null) return;
            foreach (var e in _sounds)
                if (e.Track == track && e.Source != null)
                    e.Source.volume = volume;

            OnVolumeChanged?.Invoke(track, volume);
        }

        private void ApplyMute(SongType track, bool mute)
        {
            if (_sounds == null) return;
            foreach (var e in _sounds)
                if (e.Track == track && e.Source != null)
                    e.Source.mute = mute;
            
            OnVolumeChanged?.Invoke(track, mute ? 0f : 1f);
        }

        #endregion
    }
}
