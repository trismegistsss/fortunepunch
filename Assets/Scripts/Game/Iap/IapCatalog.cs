using System;
using System.Collections.Generic;
using com.FortunePunch.Balance;
using UnityEngine;

namespace com.FortunePunch.Iap
{
    [Serializable]
    public sealed class IapProductData
    {
        public string id;                 // id товара в Google Play Console
        public CurrencyType currency;
        public int amount;
        public string fallbackPrice;      // пока магазин не ответил и в редакторе
        public bool specialOffer;
    }

    [CreateAssetMenu(menuName = "FortunePunch/IAP Catalog", fileName = "IapCatalog")]
    public sealed class IapCatalog : ScriptableObject
    {
        public List<IapProductData> products = new();

        public IapProductData Get(string id) => products.Find(p => p.id == id);
    }
}
