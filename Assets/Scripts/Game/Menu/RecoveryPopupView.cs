using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Окно «герой отдыхает»: таймер, лечение и выбор другого героя. Только отрисовка.
    public sealed class RecoveryPopupView : MonoBehaviour
    {
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button heal;
        [SerializeField] private Button heroes;
        [SerializeField] private Button close;

        public event Action HealClicked;
        public event Action HeroesClicked;
        public event Action CloseClicked;

        private void Awake()
        {
            heal.onClick.AddListener(() => HealClicked?.Invoke());
            heroes.onClick.AddListener(() => HeroesClicked?.Invoke());
            close.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public bool IsOpen => gameObject.activeSelf;

        public void SetOpen(bool open) => gameObject.SetActive(open);

        public void Show(string text, string healText, bool canHeal)
        {
            status.text = text;
            heal.GetComponentInChildren<TMP_Text>().text = healText;
            heal.interactable = canHeal;
        }
    }
}
