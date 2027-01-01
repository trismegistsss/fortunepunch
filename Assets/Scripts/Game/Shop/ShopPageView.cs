using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Shop
{
    // Страница магазина: крупное предложение сверху, сетка карточек и восстановление покупок.
    public sealed class ShopPageView : MonoBehaviour
    {
        [SerializeField] private ShopCardView cardPrefab;
        [SerializeField] private RectTransform grid;

        [Header("Крупное предложение")]
        [SerializeField] private Button offerButton;
        [SerializeField] private Image offerArt;
        [SerializeField] private TMP_Text offerAmount;
        [SerializeField] private TMP_Text offerPrice;      // на ленте

        [SerializeField] private Button restoreButton;

        private readonly List<ShopCardView> _cards = new();

        public IReadOnlyList<ShopCardView> Cards => _cards;
        public event Action OfferClicked;
        public event Action RestoreClicked;

        public IReadOnlyList<ShopCardView> Build(int count)
        {
            offerButton.onClick.AddListener(() => OfferClicked?.Invoke());
            restoreButton.onClick.AddListener(() => RestoreClicked?.Invoke());
            for (var i = _cards.Count; i < count; i++)
                _cards.Add(Instantiate(cardPrefab, grid));
            return _cards;
        }

        public void ShowOffer(ShopCardData data)
        {
            offerButton.gameObject.SetActive(true);
            offerArt.sprite = data.Art;
            offerArt.preserveAspect = true;
            offerAmount.text = ShopText.Number(data.Amount);
            offerPrice.text = data.Price;
        }

        public void HideOffer() => offerButton.gameObject.SetActive(false);
    }
}
