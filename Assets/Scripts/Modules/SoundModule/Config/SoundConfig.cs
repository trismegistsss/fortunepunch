namespace com.Modules.SoundModule
{
    public static class SoundConfig
    {
        public static string MUSIC_PATH = "Sounds/Music/";
        public static string SFX_PATH = "Sounds/SFX/";

        public static float MUSIC_VOLUME = 0.4f;
        public static float SFX_VOLUME = 0.6f;

        public static float FADE_TIME = 0.5f;

        public static int POOL_SIZE = 16;

        public static bool MUTE_MUSIC;
        public static bool MUTE_SFX;

        public static string DEFAULT_BTN_CLICK = "button";

        /// <summary>SoundBank in Resources that SoundManager registers on start (all game SFX and voice lines).</summary>
        public static string SHARED_BANK_RESOURCE = "GameSoundBank";
    }
}
