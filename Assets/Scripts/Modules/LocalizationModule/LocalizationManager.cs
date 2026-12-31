using System;
using UnityEngine;

namespace com.Modules.LocalizationModule
{
    /// <summary>
    /// Переключатель языка игры: английский (en), украинский (uk), немецкий (de), французский (fr), итальянский (it),
    /// испанский (es) и польский (pl). Маленький самодостаточный синглтон (без пакетов и Addressables), как SoundManager.Instance:
    /// создаётся при первом обращении и живёт между сценами. Перенесён из проекта The Kyiv Regime без Steam.
    ///
    /// Как выбирается язык: сохранённый выбор (PlayerPrefs) -> язык системы устройства -> английский.
    /// Сами тексты лежат в <see cref="UIStrings"/>, интерфейс читает их через UIStrings.Get / LocalizedText.
    /// </summary>
    public class LocalizationManager : MonoBehaviour
    {
        public const string English = "en";
        public const string Ukrainian = "uk";
        public const string German = "de";
        public const string French = "fr";
        public const string Italian = "it";
        public const string Spanish = "es";
        public const string Polish = "pl";

        private const string KeyLanguageCode = "Localization.LocaleCode";

        /// <summary>Порядок важен: по нему в UIStrings выбирается столбец перевода (0 - английский).</summary>
        public static readonly string[] SupportedCodes = { English, Ukrainian, German, French, Italian, Spanish, Polish };

        private static LocalizationManager _instance;

        /// <summary>true, если менеджер уже есть (чтобы отписываться, не создавая новый).</summary>
        public static bool HasInstance => _instance != null;

        public static LocalizationManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("LocalizationManager", typeof(LocalizationManager));
                    _instance = go.GetComponent<LocalizationManager>();
                }

                return _instance;
            }
        }

        /// <summary>ISO-код текущего языка.</summary>
        public string CurrentLanguageCode { get; private set; } = English;

        /// <summary>Номер языка в SupportedCodes (0 - английский).</summary>
        public int CurrentIndex { get; private set; }

        public bool IsUkrainian => CurrentLanguageCode == Ukrainian;

        /// <summary>Язык требует кириллицы: основной шрифт игры (Lilita One) её не содержит.</summary>
        public bool NeedsCyrillic => CurrentLanguageCode == Ukrainian;

        /// <summary>Вызывается после смены языка; аргумент - новый код.</summary>
        public event Action<string> OnLocaleChanged;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            // Сохранённый выбор, иначе язык системы, иначе английский.
            string saved = PlayerPrefs.GetString(KeyLanguageCode, string.Empty);
            string code = Normalize(saved) ?? FromSystem(Application.systemLanguage) ?? English;
            apply(code);

            // Первый запуск: язык, выбранный по системе телефона, запоминается и дальше остаётся, пока игрок не сменит его сам
            if (Normalize(saved) == null)
            {
                PlayerPrefs.SetString(KeyLanguageCode, code);
                PlayerPrefs.Save();
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        /// <summary>Переключает язык по ISO-коду ("en", "uk", также "uk-UA" и т.п.). Неизвестные и пустые коды игнорируются.</summary>
        public void SetLocale(string localeCode)
        {
            string code = Normalize(localeCode);
            if (code == null)
            {
                if (!string.IsNullOrEmpty(localeCode))
                {
                    Debug.LogWarning($"[LocalizationManager] Язык '{localeCode}' не поддерживается. Доступны: {string.Join(", ", SupportedCodes)}.");
                }

                return;
            }

            if (code == CurrentLanguageCode)
            {
                return;
            }

            apply(code);
            PlayerPrefs.SetString(KeyLanguageCode, code);
            OnLocaleChanged?.Invoke(code);
        }

        private void apply(string code)
        {
            CurrentLanguageCode = code;
            CurrentIndex = Array.IndexOf(SupportedCodes, code);
        }

        /// <summary>Текст по ключу (английскому тексту) на текущем языке; сам ключ, если его нет в таблице.</summary>
        public string GetValueByKey(string key) => UIStrings.Get(key);

        /// <summary>false, если ключа нет в таблице: тогда вызывающий оставляет свой текст.</summary>
        public bool TryGetValueByKey(string key, out string value) => UIStrings.TryGet(key, out value);

        /// <summary>"uk-UA" -> "uk"; null, если язык не поддерживается.</summary>
        private static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return null;
            }

            foreach (string supported in SupportedCodes)
            {
                if (code.StartsWith(supported, StringComparison.OrdinalIgnoreCase))
                {
                    return supported;
                }
            }

            return null;
        }

        private static string FromSystem(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Ukrainian: return Ukrainian;
                case SystemLanguage.German: return German;
                case SystemLanguage.French: return French;
                case SystemLanguage.Italian: return Italian;
                case SystemLanguage.Spanish: return Spanish;
                case SystemLanguage.Polish: return Polish;
                default: return null;
            }
        }
    }
}
