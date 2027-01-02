using System;
using com.FortunePunch.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Окно «кристаллы»: реклама с наградой и обмен монет. Только отрисовка.
    public sealed class GemPopupView : GameWindow
    {
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button watch;
        [SerializeField] private Button close;
        [SerializeField] private Button[] exchange;

        public event Action WatchClicked;
        public event Action CloseClicked;
        public event Action<int> ExchangeClicked;

        protected override void Awake()
        {
            base.Awake();
            watch.onClick.AddListener(() => WatchClicked?.Invoke());
            close.onClick.AddListener(() => CloseClicked?.Invoke());
            for (var i = 0; i < exchange.Length; i++)
            {
                var index = i;
                exchange[i].onClick.AddListener(() => ExchangeClicked?.Invoke(index));
            }
        }

        public int ExchangeCount => exchange.Length;

        public void Show(string text, string watchText, bool canWatch)
        {
            status.text = text;
            watch.GetComponentInChildren<TMP_Text>().text = watchText;
            watch.interactable = canWatch;
        }

        // label == null - такого предложения нет
        public void ShowExchange(int index, string label, bool available)
        {
            var button = exchange[index];
            button.gameObject.SetActive(label != null);
            if (label == null) return;
            button.GetComponentInChildren<TMP_Text>().text = label;
            button.interactable = available;
        }
    }
}
