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
    public sealed class IapReceipts
    {
        public List<string> processed = new();
        public List<string> owned = new();       // купленные разовые товары
    }

    // Покупки через Unity IAP 5.x (образец: FlappySlot). Подтверждение (ConfirmPurchase) уходит только после записи
    // валюты в сейв, поэтому неподтверждённые покупки придут снова. Чеки на сервере не проверяются.
    // В редакторе покупка имитируется: валюта выдаётся сразу.
    public sealed class IapService : IInitializable, IDisposable
    {
        private const string SaveKey = "iap_receipts";
        private const int KeepReceipts = 100;

        private readonly IapCatalog _catalog;
        private readonly PlayerBalance _balance;
        private readonly ISaveStorage _storage;
        private IapReceipts _receipts;
        private StoreController _store;
        private bool _ready;
        private bool _disposed;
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

        // магазин ответил или что-то куплено: можно перерисовать витрину
        public event Action Changed;

        public bool IsOwned(string productId) => _receipts.owned.Contains(productId);

        // покупки расходуемые: восстанавливаются только оплаченные, но ещё не выданные
        public void Restore()
        {
            if (_ready) _store.FetchPurchases();
            else Debug.Log("[IAP] Восстанавливать нечего: магазин не подключён");
        }

        // StoreController переживает смену сцен: без отписки следующая сцена получала бы покупки дважды
        public void Dispose()
        {
            _disposed = true;
            if (_store == null) return;

            _store.OnProductsFetched -= OnProductsFetched;
            _store.OnProductsFetchFailed -= OnFetchFailed;
            _store.OnPurchasePending -= OnPurchasePending;
            _store.OnPurchaseFailed -= OnPurchaseFailed;
            _store.OnPurchaseDeferred -= OnPurchaseDeferred;
            _store.OnStoreDisconnected -= OnDisconnected;
        }

        public async void Initialize()
        {
            _receipts = _storage.Load<IapReceipts>(SaveKey) ?? new IapReceipts();
            if (IsSimulated) return;

            try
            {
                _store = UnityIAPServices.StoreController();
                _store.OnProductsFetched += OnProductsFetched;
                _store.OnProductsFetchFailed += OnFetchFailed;
                _store.OnPurchasePending += OnPurchasePending;
                _store.OnPurchaseFailed += OnPurchaseFailed;
                _store.OnPurchaseDeferred += OnPurchaseDeferred;
                _store.OnStoreDisconnected += OnDisconnected;
                await _store.Connect();
                if (_disposed) return;
                _store.FetchProducts(_catalog.products.Where(p => p.active && p.IsRealMoney)
                    .Select(p => new ProductDefinition(p.id, ProductType.Consumable)).ToList());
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
                : _catalog.Get(productId)?.fallbackPrice + " €";
        }

        // done(успех, сообщение для игрока)
        public void Purchase(string productId, Action<bool, string> done = null)
        {
            var data = _catalog.Get(productId);
            if (_buying != null || data == null || !data.active || !data.IsRealMoney || IsOwned(productId))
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

        private void OnFetchFailed(ProductFetchFailed failure) =>
            Debug.LogWarning("[IAP] Товары не получены: " + failure.FailureReason);

        private void OnPurchaseFailed(FailedOrder order) => Finish(false, "Purchase failed");

        private void OnPurchaseDeferred(DeferredOrder order) => Finish(false, "Purchase failed");

        private void OnDisconnected(StoreConnectionFailureDescription failure) =>
            Debug.LogWarning("[IAP] Магазин отключился: " + failure.message);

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

            if (product.oneTime && !IsOwned(productId)) _receipts.owned.Add(productId);
            _receipts.processed.Add(receipt);
            if (_receipts.processed.Count > KeepReceipts) _receipts.processed.RemoveAt(0);
            _storage.Save(SaveKey, _receipts);
            // после записи чека: начисление объявит об изменении, и витрина увидит товар уже купленным
            _balance.Add(CurrencyType.Coins, product.amount);
            Changed?.Invoke();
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
