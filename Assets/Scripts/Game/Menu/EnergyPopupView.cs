using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Окно «нет энергии»: таймер до восстановления и деление за рекламу. Только отрисовка.
    public sealed class EnergyPopupView : MonoBehaviour
    {
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button watch;
        [SerializeField] private Button close;

        public event Action WatchClicked;
        public event Action CloseClicked;

        private void Awake()
        {
            watch.onClick.AddListener(() => WatchClicked?.Invoke());
            close.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public bool IsOpen => gameObject.activeSelf;

        public void SetOpen(bool open) => gameObject.SetActive(open);

        public void Show(string text, bool canWatch)
        {
            status.text = text;
            watch.interactable = canWatch;
        }
    }
}
