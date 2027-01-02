using UnityEngine;

namespace com.FortunePunch.Ads
{
    // Где берётся реклама.
    public enum AdsMode
    {
        // рекламы нет совсем: любой запрос показа сразу завершается, как будто рекламу пропустили
        Disabled,
        // фальшивый полноэкранный "TEST AD" без сети - работает на любой платформе
        Emulation,
        // настоящая реклама Appodeal. Только Android / iOS; на остальных платформах реклама выключена
        Appodeal,
    }

    public enum AdType
    {
        Interstitial,
        Rewarded,
    }

    // Названия мест показа рекламы (в Appodeal - плейсменты)
    public static class AdPlacements
    {
        public const string GameOver = "game_over";
        public const string Continue = "continue";
        public const string NewGame = "new_game";
        public const string Gems = "gems";       // реклама с наградой за кристаллы
        public const string Exit = "exit";       // выход в меню, рематч, выход из поиска соперника
    }

    // Настройки рекламы. Лежат в Resources/AdsConfig.asset (Create > FortunePunch > Ads Config).
    [CreateAssetMenu(fileName = "AdsConfig", menuName = "FortunePunch/Ads Config")]
    public class AdsConfig : ScriptableObject
    {
        public const string ResourceName = "AdsConfig";

        [Header("Режим")]
        [Tooltip("Откуда берётся реклама в сборках.")]
        public AdsMode mode = AdsMode.Emulation;
        [Tooltip("В редакторе всегда использовать эмуляцию.")]
        public bool useEmulationInEditor = true;

        [Header("Appodeal")]
        [Tooltip("App Key приложения из консоли Appodeal (Android).")]
        public string appodealAndroidKey = "";
        [Tooltip("App Key приложения из консоли Appodeal (iOS).")]
        public string appodealIosKey = "";
        [Tooltip("Тестовый режим Appodeal: тестовая реклама без начисления дохода. Выключить в релизной сборке.")]
        public bool appodealTestMode = false;
        [Tooltip("Только для Development-сборок: имитировать пользователя из ЕС, чтобы показалось окно согласия (CMP) и " +
                 "Appodeal увидел строку согласия. В релизной сборке не действует.")]
        public bool appodealForceEeaConsent = false;
        [Tooltip("Хэши тестовых устройств Google UMP для имитации ЕС (адрес появляется в логе устройства при первом запуске: " +
                 "'Use new ConsentDebugSettings.Builder().addTestDeviceHashedId(...)'). Пусто - имитация без списка.")]
        public string[] appodealConsentTestDeviceIds = new string[0];
        [Tooltip("Экранный лог рекламы, согласия (CMP) и входа в Play Games поверх игры. Только Development-сборка в тестовом режиме. " +
                 "Включайте на время проверки на телефоне.")]
        public bool appodealShowDebugLog = false;
        [Tooltip("Подробный лог Appodeal.")]
        public bool appodealVerboseLogging = false;
        [Tooltip("Передавать в Appodeal названия мест показа (game_over, exit...). Включать, только если такие плейсменты " +
                 "созданы в консоли Appodeal, иначе используется default.")]
        public bool appodealUsePlacements = false;

        [Header("Межстраничная реклама при выходе (Replay / Home в окнах результата)")]
        [Tooltip("Показывать межстраничную рекламу при выходе из окон результата, когда это разрешают лимиты ниже.")]
        public bool showInterstitialOnGameOver = true;
        [Tooltip("Первая реклама в самый первый запуск игры: на каком выходе в главное меню (выход с окном оценки тоже считается).")]
        [Min(1)] public int firstLaunchAdExit = 2;
        [Tooltip("Первая реклама в каждом следующем запуске игры: на каком выходе в главное меню.")]
        [Min(1)] public int laterLaunchAdExit = 1;
        [Tooltip("Минимальная пауза (секунды) между любыми двумя рекламами (и обычной, и с наградой), считая от закрытия " +
                 "предыдущей. Если пауза не прошла, переход происходит без рекламы.")]
        [Min(0)] public float adCooldown = 300f;
        [Tooltip("После первой рекламы за запуск реклама при выходе показывается на каждый N-й выход в главное меню " +
                 "(и только если прошла пауза adCooldown). Если на N-м выходе пауза ещё не прошла, реклама покажется на первом выходе после неё.")]
        [Min(1)] public int adEveryExits = 3;

        [Header("Баннер")]
        [Tooltip("Показывать баннер внизу экрана на время игры.")]
        public bool showBanner = false;

        [Header("Звук")]
        [Tooltip("Ставить на паузу весь звук игры (AudioListener.pause), пока на экране реклама.")]
        public bool muteAudioDuringAd = true;

        [Header("Эмуляция")]
        [Tooltip("Сколько секунд 'загружается' фальшивая реклама.")]
        [Min(0)] public float emulatedLoadTime = 1f;
        [Tooltip("Шанс (0..1), что фальшивая загрузка удастся - уменьшите, чтобы проверить путь 'рекламы нет'.")]
        [Range(0, 1)] public float emulatedFillRate = 1f;
        [Tooltip("Сколько фальшивая межстраничная реклама висит на экране.")]
        [Min(0.5f)] public float emulatedInterstitialDuration = 5f;
        [Tooltip("Через сколько секунд фальшивую межстраничную рекламу можно закрыть крестиком.")]
        [Min(0)] public float emulatedInterstitialSkipAfter = 3f;
        [Tooltip("Сколько нужно смотреть фальшивую рекламу с наградой, чтобы получить награду.")]
        [Min(0.5f)] public float emulatedRewardedDuration = 10f;

        public string AppodealAppKey
        {
            get
            {
#if UNITY_IOS
                return appodealIosKey;
#else
                return appodealAndroidKey;
#endif
            }
        }

        // Режим, который реально работает на текущей платформе
        public AdsMode EffectiveMode
        {
            get
            {
                // в редакторе у Appodeal только заглушка без рекламы, поэтому вместо неё показывается фальшивое окно
                if (Application.isEditor && (useEmulationInEditor || mode == AdsMode.Appodeal))
                    return AdsMode.Emulation;

                // фальшивая реклама бывает только в редакторе: в сборках режим Emulation равен "рекламы нет"
                if (mode == AdsMode.Emulation && !Application.isEditor)
                    return AdsMode.Disabled;

                if (mode == AdsMode.Appodeal && !Application.isEditor &&
                    Application.platform != RuntimePlatform.Android &&
                    Application.platform != RuntimePlatform.IPhonePlayer)
                    return AdsMode.Disabled; // у Appodeal нет SDK для десктопа

                return mode;
            }
        }

        // Загружает Resources/AdsConfig; если файла нет - берёт настройки по умолчанию (эмуляция) с предупреждением
        public static AdsConfig Load()
        {
            AdsConfig config = Resources.Load<AdsConfig>(ResourceName);
            if (config != null)
                return config;

            Debug.LogWarning("[Ads] Resources/" + ResourceName + ".asset не найден - настройки по умолчанию (эмуляция).");
            return CreateInstance<AdsConfig>();
        }
    }
}
