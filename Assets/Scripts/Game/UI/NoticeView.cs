using TMPro;
using UnityEngine;

namespace com.FortunePunch.UI
{
    // Короткая плашка поверх меню.
    public sealed class NoticeView : GameWindow
    {
        [SerializeField] private TMP_Text title;

        public void SetText(string text) => title.text = text;
    }
}
