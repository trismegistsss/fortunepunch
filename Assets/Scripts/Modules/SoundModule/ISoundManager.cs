using System;
using System.Collections.Generic;
using UnityEngine;

namespace com.Modules.SoundModule
{
    public interface ISoundManager
    {
        float MusicVolume { get; set; }
        float SFXVolume { get; set; }
        bool IsMuteMusic { get; }
        bool IsMuteSfx { get; }

        IPlaylist SFXPlaylist { get; }
        IPlaylist MusicPlaylist { get; }

        /// <summary>Зарегистрировать общий на всю игру набор клипов (не уходит со сценой).</summary>
        void RegisterSharedBank(SoundBank bank);

        // --- Music ---

        void PlayMusic(string clipName, bool loop = true, bool persistent = false);
        void PlayMusic(string clipName, float volume, bool loop = true, bool persistent = false);
        void PlayMusic(AudioClip clip, float volume, bool loop = true);
        void PlayMusicFadeIn(string clipName, float duration, bool loop = true, bool persistent = false);
        void PlayMusicFadeIn(AudioClip clip, float duration, bool loop = true, bool persistent = false);

        void PauseMusic(string clipName);
        void ResumeMusic(string clipName);
        void StopMusic(string clipName);
        void StopMusic(AudioClip clip);
        void StopAllMusic();

        bool IsMusicPlaying(string clipName);
        bool IsMusicPlaying(AudioClip clip);

        /// <summary>Играет и не гаснет в тишину (фейд на остановку не в счёт).</summary>
        bool IsMusicActive(AudioClip clip);

        /// <summary>Снимок играющей музыки — чтобы позже вернуть её ровно такой же.</summary>
        List<MusicState> CaptureMusic();

        void FadeMusicVolume(string clipName, float targetVolume, float duration);
        void FadeOutMusic(string clipName, float duration, bool stopOnComplete = true);
        void FadeOutMusic(AudioClip clip, float duration, bool stopOnComplete = true);
        void FadeOutAllMusic(float duration, bool stopOnComplete = true);

        // --- SFX ---

        AudioSource PlaySFX(string clipName, float volume = -1f, bool loop = false);
        AudioSource PlaySFX(AudioClip clip, float volume = -1f, bool loop = false);
        void PlaySFXOneShot(string clipName);
        void StopSFX(AudioSource source);

        // --- Global ---

        void StopAllSounds();
        void PauseAllSounds();
        void ResumeAllSounds();

        /// <summary>Звук заглушён на время катсцены (держится хотя бы один SilenceScope).</summary>
        bool IsSilenced { get; }

        /// <summary>
        /// Заглушить весь звук на время жизни scope: играющее на паузу, новые SFX не звучат,
        /// новая музыка ждёт снятия. Для катсцен — у видео своя звуковая дорожка.
        /// </summary>
        IDisposable SilenceScope();

        void MuteMusic(bool mute);
        void MuteSound(bool mute);
        void MuteAll(bool muteMusic, bool muteSound);

        void SetMusicVolume(float volume);
        void SetSoundVolume(float volume);
        
        // --- Events ---
        
        event Action<SongType, float> OnVolumeChanged;
    }
}
