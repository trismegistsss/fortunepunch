using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.UI
{
    // Поздравление с новым уровнем игрока.
    public sealed class LevelUpView : GameWindow
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text text;
        [SerializeField] private Button next;

        public event Action ContinueClicked;

        protected override void Awake()
        {
            base.Awake();
            next.onClick.AddListener(() => ContinueClicked?.Invoke());
        }

        public void Present(string heading, string body)
        {
            title.text = heading;
            text.text = body;
        }
    }
}
