using System;
using System.Collections.Generic;
using System.Linq;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace com.FortunePunch.Iap
{
    [Serializable]
    public sealed class IapReceipts { public List<string> processed = new(); }

    // Покупки через Unity IAP 5.x (образец: FlappySlot). Подтверждение (ConfirmPurchase) уходит только после записи
    // валюты в сейв, поэтому неподтверждённые покупки придут снова. Чеки на сервере не проверяются.
    // В редакторе покупка имитируется: валюта выдаётся сразу.
    public sealed class IapService : IInitializable
    {
        private const string SaveKey = "iap_receipts";
        private const int KeepReceipts = 100;

        private readonly IapCatalog _catalog;
        private readonly PlayerBalance _balance;
        private readonly ISaveStorage _storage;
        private IapReceipts _receipts;
        private StoreController _store;
        private bool _ready;
        private string _buying;
        private Action<bool, string> _buyDone;

        public IapService(IapCatalog catalog, PlayerBalance balance, ISaveStorage storage)
        {
            _catalog = catalog;
            _balance = balance;
            _storage = storage;
        }

        public bool IsSimulated => Application.isEditor;
        public bool IsReady => IsSimulated || _ready;

        // магазин ответил: можно перечитать цены
        public event Action Changed;

        public async void Initialize()
        {
            _receipts = _storage.Load<IapReceipts>(SaveKey) ?? new IapReceipts();
            if (IsSimulated) return;

            try
            {
                _store = UnityIAPServices.StoreController();
                _store.OnProductsFetched += OnProductsFetched;
                _store.OnProductsFetchFailed += failure => Debug.LogWarning("[IAP] Товары не получены: " + failure.FailureReason);
                _store.OnPurchasePending += OnPurchasePending;
                _store.OnPurchaseFailed += order => Finish(false, "Purchase failed");
                _store.OnPurchaseDeferred += order => Finish(false, "Purchase failed");
                _store.OnStoreDisconnected += failure => Debug.LogWarning("[IAP] Магазин отключился: " + failure.message);
                await _store.Connect();
                _store.FetchProducts(_catalog.products.Select(p => new ProductDefinition(p.id, ProductType.Consumable)).ToList());
            }
            catch (Exception e)
            {
                // магазина на устройстве нет: покупки недоступны, игра работает
                Debug.LogWarning("[IAP] Магазин недоступен: " + e.Message);
            }
        }

        // цена на языке и в валюте игрока
        public string Price(string productId)
        {
            var product = _ready ? _store.GetProductById(productId) : null;
            return product != null && product.availableToPurchase
                ? product.metadata.localizedPriceString
                : _catalog.Get(productId)?.fallbackPrice;
        }

        // done(успех, сообщение для игрока)
        public void Purchase(string productId, Action<bool, string> done = null)
        {
            if (_buying != null || _catalog.Get(productId) == null)
            {
                done?.Invoke(false, "Store is not available");
                return;
            }

            if (IsSimulated)
            {
                Debug.LogWarning("[IAP] Имитация покупки в редакторе: " + productId);
                Grant(productId, "sim-" + Guid.NewGuid().ToString("N"));
                done?.Invoke(true, null);
                return;
            }

            var product = _ready ? _store.GetProductById(productId) : null;
            if (product == null || !product.availableToPurchase)
            {
                done?.Invoke(false, "Store is not available");
                return;
            }

            _buying = productId;
            _buyDone = done;
            _store.PurchaseProduct(product);
        }

        private void OnProductsFetched(List<Product> products)
        {
            _ready = true;
            _store.FetchPurchases();   // оплаченные, но не подтверждённые покупки
            Changed?.Invoke();
        }

        private void OnPurchasePending(PendingOrder order)
        {
            var item = order.CartOrdered.Items().FirstOrDefault();
            if (item == null) return;

            var productId = item.Product.definition.id;
            var receipt = string.IsNullOrEmpty(order.Info.TransactionID) ? order.Info.Receipt : order.Info.TransactionID;

            // неизвестный товар не подтверждаем: Google вернёт деньги
            if (!Grant(productId, receipt)) return;
            _store.ConfirmPurchase(order);
            if (_buying == productId) Finish(true, null);
        }

        // выдаёт валюту один раз на чек; false - товара нет в каталоге
        private bool Grant(string productId, string receipt)
        {
            if (_receipts.processed.Contains(receipt)) return true;

            var product = _catalog.Get(productId);
            if (product == null)
            {
                Debug.LogWarning("[IAP] Неизвестный товар " + productId);
                return false;
            }

            _balance.Add(product.currency, product.amount);
            _receipts.processed.Add(receipt);
            if (_receipts.processed.Count > KeepReceipts) _receipts.processed.RemoveAt(0);
            _storage.Save(SaveKey, _receipts);
            return true;
        }

        private void Finish(bool ok, string message)
        {
            var done = _buyDone;
            _buying = null;
            _buyDone = null;
            done?.Invoke(ok, message);
        }
    }
}
