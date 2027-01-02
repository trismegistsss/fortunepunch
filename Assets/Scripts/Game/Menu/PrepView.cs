using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Окно «подготовка к бою»: усилитель героя и два перка из коллекции. Только отрисовка.
    public sealed class PrepView : MonoBehaviour
    {
        [Serializable]
        public sealed class Cell
        {
            public Button button;
            public Image icon;
            public TMP_Text label;
            public GameObject mark;     // «выбрано»
        }

        [SerializeField] private Cell[] boosters;
        [SerializeField] private Cell[] perks;
        [SerializeField] private TMP_Text info;
        [SerializeField] private Button buy;
        [SerializeField] private Button fight;
        [SerializeField] private Button close;

        public event Action<int> BoosterClicked;
        public event Action<int> PerkClicked;
        public event Action BuyClicked;
        public event Action FightClicked;
        public event Action CloseClicked;

        private void Awake()
        {
            for (var i = 0; i < boosters.Length; i++)
            {
                var index = i;
                boosters[i].button.onClick.AddListener(() => BoosterClicked?.Invoke(index));
            }

            for (var i = 0; i < perks.Length; i++)
            {
                var index = i;
                perks[i].button.onClick.AddListener(() => PerkClicked?.Invoke(index));
            }

            buy.onClick.AddListener(() => BuyClicked?.Invoke());
            fight.onClick.AddListener(() => FightClicked?.Invoke());
            close.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public int PerkCells => perks.Length;

        public void SetOpen(bool open) => gameObject.SetActive(open);

        public void ShowBooster(int index, Sprite icon, string label, bool open, bool selected) =>
            Show(boosters[index], icon, label, open, selected);

        public void ShowPerk(int index, Sprite icon, string label, bool available, bool selected) =>
            Show(perks[index], icon, label, available, selected);

        public void ShowInfo(string text) => info.text = text;

        // пустой текст - покупать нечего
        public void ShowBuy(string text, bool enabled)
        {
            buy.gameObject.SetActive(!string.IsNullOrEmpty(text));
            buy.GetComponentInChildren<TMP_Text>().text = text;
            buy.interactable = enabled;
        }

        private static void Show(Cell cell, Sprite icon, string label, bool bright, bool selected)
        {
            cell.icon.sprite = icon;
            cell.icon.color = bright ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.75f);
            cell.label.text = label;
            cell.mark.SetActive(selected);
        }
    }
}
