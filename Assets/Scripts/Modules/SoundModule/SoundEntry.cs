using UnityEngine;

namespace com.Modules.SoundModule
{
    public struct SoundEntry
    {
        /// <summary>Хеш имени клипа — по нему работает публичный API по имени (Stop/Pause/Fade).</summary>
        public int ID;

        /// <summary>
        /// Конкретный звучащий клип. Имени не уникальны: у разных сцен может быть своя
        /// дорожка под тем же именем, поэтому «это уже играет?» решается сравнением ассета,
        /// а не имени — иначе новый уровень продолжил бы играть трек предыдущего.
        /// </summary>
        public AudioClip Clip;

        public SongType Track;
        public AudioSource Source;
        public bool Persistent;
    }

    /// <summary>
    /// Снимок одного играющего трека — ровно то, что нужно, чтобы позже завести его заново
    /// таким же. Держим ассет, а не имя: имена между сценами повторяются, а loop/persistent
    /// по имени не восстановить вовсе.
    /// </summary>
    public struct MusicState
    {
        public AudioClip Clip;
        public bool Loop;
        public bool Persistent;
    }
}
