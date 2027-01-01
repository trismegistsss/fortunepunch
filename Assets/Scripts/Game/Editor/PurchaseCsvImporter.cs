using System.Collections.Generic;
using System.IO;
using System.Text;
using com.FortunePunch.Iap;
using UnityEditor;
using UnityEngine;

namespace com.FortunePunch.EditorTools
{
    // Переносит Configs/Iap/Purchase.csv в IapCatalog.asset. Таблица заменяет список товаров целиком.
    public static class PurchaseCsvImporter
    {
        private const string CsvPath = "Assets/Configs/Iap/Purchase.csv";
        private const string AssetPath = "Assets/Configs/Iap/IapCatalog.asset";
        private const string Art = "Assets/Art/FortunePunch/UIWindows/shop";

        // в таблице нет состава наборов: для стартового набора задан здесь
        private const int WelcomePackCoins = 3000;

        private static readonly Dictionary<string, string> ItemArt = new()
        {
            { "welcomePack", "coin-pouch" },
            { "coinSmalPack", "coin-stack" }, { "coinMediumPack", "coin-pouch" }, { "coinLargePack", "two-pouches" },
            { "coinXLPack", "coin-crate" }, { "coinXXLPack", "coin-chest" }, { "coinMegaPack", "royal-coin-chest" }
        };

        [MenuItem("FortunePunch/Import Purchases CSV")]
        public static void Import()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<IapCatalog>(AssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<IapCatalog>();
                AssetDatabase.CreateAsset(catalog, AssetPath);
            }

            catalog.products.Clear();
            var lines = File.ReadAllLines(CsvPath);
            for (var i = 1; i < lines.Length; i++)       // первая строка - названия колонок
            {
                var cell = Split(lines[i]);
                if (cell.Count < 7 || string.IsNullOrEmpty(cell[0])) continue;

                int.TryParse(cell[2], out var value);
                var itemId = cell[1];
                var product = new IapProductData
                {
                    id = cell[0],
                    itemId = itemId,
                    amount = value,
                    fallbackPrice = cell[3] == "0" ? string.Empty : cell[3],
                    special = cell[4] == "off" ? string.Empty : cell[4],
                    active = cell[5] == "on",
                    description = cell[6] == "---" ? string.Empty : cell[6]
                };

                if (itemId == "welcomePack")
                {
                    product.amount = WelcomePackCoins;
                    product.oneTime = true;
                }

                if (ItemArt.TryGetValue(itemId, out var art))
                    product.art = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{art}.png");

                catalog.products.Add(product);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Purchases] Импортировано строк: {catalog.products.Count}");
        }

        // запятая внутри кавычек ("2,99") не разделяет колонки
        private static List<string> Split(string line)
        {
            var cells = new List<string>();
            var cell = new StringBuilder();
            var quoted = false;
            foreach (var c in line)
            {
                if (c == '"') quoted = !quoted;
                else if (c == ',' && !quoted)
                {
                    cells.Add(cell.ToString().Trim());
                    cell.Clear();
                }
                else cell.Append(c);
            }

            cells.Add(cell.ToString().Trim());
            return cells;
        }
    }
}
