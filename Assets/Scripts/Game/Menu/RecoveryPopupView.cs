using System;
using com.FortunePunch.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Окно «герой отдыхает»: таймер, лечение и выбор другого героя. Только отрисовка.
    public sealed class RecoveryPopupView : GameWindow
    {
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button heal;
        [SerializeField] private Button heroes;
        [SerializeField] private Button close;

        public event Action HealClicked;
        public event Action HeroesClicked;
        public event Action CloseClicked;

        protected override void Awake()
        {
            base.Awake();
            heal.onClick.AddListener(() => HealClicked?.Invoke());
            heroes.onClick.AddListener(() => HeroesClicked?.Invoke());
            close.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public void Show(string text, string healText, bool canHeal)
        {
            status.text = text;
            heal.GetComponentInChildren<TMP_Text>().text = healText;
            heal.interactable = canHeal;
        }
    }
}
