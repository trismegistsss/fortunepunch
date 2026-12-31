using System;
using UnityEngine;

namespace com.Modules.SoundModule
{
    public enum PlayState { None, Playing, Paused, Stopped }

    /// <summary>
    /// Lightweight per-sound controller wrapping an AudioSource.
    /// Lifecycle (pause/resume on app focus) is handled by SoundManager.
    /// </summary>
    public class PlayClip : MonoBehaviour
    {
        public event Action<PlayClip> OnComplete;

        public int Id { get; private set; }
        public AudioSource Source { get; private set; }
        public PlayState State { get; private set; }
        public SongType Type { get; private set; }

        private float _savedTime;

        public void Init(AudioClip clip, int id, SongType type)
        {
            Source = gameObject.AddComponent<AudioSource>();
            Source.clip = clip;
            Source.playOnAwake = false;
            Id = id;
            Type = type;
            State = PlayState.None;
            _savedTime = 0f;
            gameObject.name = "Audio_" + clip.name;
        }

        public void Play()
        {
            if (Source == null) return;
            State = PlayState.Playing;
            Source.Play();
        }

        public void Stop()
        {
            if (Source == null) return;
            State = PlayState.Stopped;
            Source.Stop();
            OnComplete?.Invoke(this);
        }

        public void Pause()
        {
            if (Source == null) return;
            _savedTime = Source.time;
            State = PlayState.Paused;
            Source.Pause();
        }

        public void Resume()
        {
            if (Source == null) return;
            Source.time = _savedTime;
            State = PlayState.Playing;
            Source.Play();
        }

        public void SetVolume(float volume) { if (Source) Source.volume = volume; }
        public void SetMute(bool mute) { if (Source) Source.mute = mute; }
        public void SetLoop(bool loop) { if (Source) Source.loop = loop; }

        private void Update()
        {
            if (State == PlayState.Playing && Source != null && !Source.isPlaying && !Source.loop)
            {
                State = PlayState.None;
                OnComplete?.Invoke(this);
            }
        }

        private void OnDestroy()
        {
            OnComplete = null;
            Source = null;
        }
    }
}
