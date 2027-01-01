using System;
using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Iap
{
    // Строка таблицы покупок (по образцу PurchaseDTO из PuzzleArena, колонки Purchase.csv).
    [Serializable]
    public sealed class IapProductData
    {
        public string id;                 // purchase_id; у покупок за деньги это id товара в Google Play Console
        public string itemId;             // item_id
        public int amount;                // value: сколько монет выдаётся
        public string fallbackPrice;      // need_real: цена за деньги, пока магазин не ответил и в редакторе
        public string special;            // метка акции, пусто - нет
        public bool active = true;
        public string description;

        public bool oneTime;              // покупается один раз
        public Sprite art;

        public bool IsRealMoney => !string.IsNullOrEmpty(fallbackPrice);
    }

    [CreateAssetMenu(menuName = "FortunePunch/IAP Catalog", fileName = "IapCatalog")]
    public sealed class IapCatalog : ScriptableObject
    {
        public List<IapProductData> products = new();

        public IapProductData Get(string id) => products.Find(p => p.id == id);
    }
}
