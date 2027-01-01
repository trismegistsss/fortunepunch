using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Shop
{
    public struct ShopCardData
    {
        public Sprite Art;
        public int Amount;
        public string Price;
        public string Tag;       // пусто - без метки
    }

    // Карточка CoinBuyCardItem: картинка, количество, цена и метка акции.
    public sealed class ShopCardView : MonoBehaviour
    {
        [SerializeField] private Image art;
        [SerializeField] private TMP_Text amount;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text price;
        [SerializeField] private GameObject tag;
        [SerializeField] private TMP_Text tagText;

        public event Action Clicked;

        private void Awake() => buyButton.onClick.AddListener(() => Clicked?.Invoke());

        public void Show(ShopCardData data)
        {
            art.sprite = data.Art;
            art.preserveAspect = true;
            amount.text = ShopText.Number(data.Amount);
            price.text = data.Price;
            tag.SetActive(!string.IsNullOrEmpty(data.Tag));
            tagText.text = data.Tag;
        }
    }

    public static class ShopText
    {
        // 15000 -> "15 000"
        public static string Number(int value) =>
            value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");

        // метки из таблицы покупок
        public static string Tag(string special) => special switch
        {
            null or "" => string.Empty,
            "Popular Offer" => "ХИТ",
            "Limited daily offer" => "СЕГОДНЯ",
            "Best Value" => "ВЫГОДНО",
            _ => special
        };
    }
}
