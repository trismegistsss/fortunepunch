using System;
using System.Collections.Generic;
using System.Linq;
using com.FortunePunch.Core;
using com.FortunePunch.Iap;
using UnityEngine;

namespace com.FortunePunch.Shop
{
    // Витрина по таблице покупок: разовый набор уходит в крупное предложение, пакеты монет - в сетку.
    public sealed class ShopPageController : IInitializable, IDisposable
    {
        private readonly ShopPageView _view;
        private readonly IapCatalog _catalog;
        private readonly IapService _iap;
        private List<IapProductData> _packs;
        private IapProductData _offer;

        public ShopPageController(ShopPageView view, IapCatalog catalog, IapService iap)
        {
            _view = view;
            _catalog = catalog;
            _iap = iap;
        }

        public void Initialize()
        {
            var sold = _catalog.products.Where(p => p.active && p.IsRealMoney).ToList();
            _offer = sold.Find(p => p.oneTime);
            _packs = sold.Where(p => !p.oneTime).ToList();

            var cards = _view.Build(_packs.Count);
            for (var i = 0; i < _packs.Count; i++)
            {
                var id = _packs[i].id;
                cards[i].name = "Pack_" + _packs[i].itemId;
                cards[i].Clicked += () => Buy(id);
            }

            _view.OfferClicked += () => Buy(_offer.id);
            _view.RestoreClicked += _iap.Restore;
            _iap.Changed += Refresh;
            Refresh();
        }

        public void Dispose() => _iap.Changed -= Refresh;

        private void Buy(string productId) =>
            _iap.Purchase(productId, (ok, message) =>
            {
                if (!ok) Debug.LogWarning($"[Shop] {productId}: {message}");
            });

        private void Refresh()
        {
            for (var i = 0; i < _packs.Count; i++) _view.Cards[i].Show(Data(_packs[i]));

            if (_offer == null || _iap.IsOwned(_offer.id)) _view.HideOffer();
            else _view.ShowOffer(Data(_offer));
        }

        private ShopCardData Data(IapProductData product) => new()
        {
            Art = product.art,
            Amount = product.amount,
            Price = _iap.Price(product.id),
            Tag = ShopText.Tag(product.special)
        };
    }
}
