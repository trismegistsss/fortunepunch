using UnityEngine;
using UnityEngine.UI;

namespace com.Modules.LocalizationModule
{
    /// <summary>
    /// Вешается на объект с UnityEngine.UI.Text. Ключ в таблице UIStrings - это английский текст, написанный на объекте
    /// в редакторе (например "REMATCH"): Awake запоминает его, Refresh подставляет перевод на текущий язык и повторяет
    /// это при смене языка (LocalizationManager.OnLocaleChanged). Текст, которого нет в таблице, остаётся как есть.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        private Text _text;
        private string _key;
        private LocalizationManager _manager;

        private void Awake()
        {
            _text = GetComponent<Text>();
            _key = _text.text; // ключ = исходный текст на объекте, до любой подмены
        }

        private void OnEnable()
        {
            _manager = LocalizationManager.Instance;
            _manager.OnLocaleChanged += OnLocaleChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (_manager != null)
                _manager.OnLocaleChanged -= OnLocaleChanged;
        }

        /// <summary>Сменить ключ в рантайме (динамический текст) и сразу обновить надпись.</summary>
        public void SetKey(string key)
        {
            _key = key;
            Refresh();
        }

        private void OnLocaleChanged(string code) => Refresh();

        private void Refresh()
        {
            if (string.IsNullOrEmpty(_key)) return;
            if (UIStrings.TryGet(_key, out string value)) _text.text = value;
        }
    }
}
