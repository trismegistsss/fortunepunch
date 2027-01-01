using System.Collections.Generic;
using System.IO;
using com.FortunePunch.Achievements;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Iap;
using com.FortunePunch.Slot;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.EditorTools
{
    // Создаёт стартовые ассеты и префаб барабанов. Уже существующие ассеты не перезаписываются,
    // поэтому повторный запуск не затирает ручную настройку баланса.
    public static class ConfigGenerator
    {
        private const string Root = "Assets/Configs";
        private const string Art = "Assets/Art/FortunePunch";
        private const string PrefabPath = "Assets/Prefabs/Slot/SlotMachine.prefab";

        [MenuItem("FortunePunch/Generate Default Configs")]
        public static void Generate()
        {
            Asset<BalanceConfig>($"{Root}/Balance/BalanceConfig.asset", _ => { });
            var slot = GenerateSlot();
            var characters = GenerateCharacters();
            GenerateAchievements(characters);
            GenerateSlotPrefab(slot);
            GenerateIap();
            AssetDatabase.SaveAssets();
            Debug.Log("[ConfigGenerator] Готово");
        }

        private static void GenerateIap() =>
            Asset<IapCatalog>($"{Root}/Iap/IapCatalog.asset", catalog =>
            {
                var table = new (string id, int coins, string price)[]
                {
                    ("coins_500", 500, "0,99 €"), ("coins_1500", 1500, "2,49 €"), ("coins_3000", 3000, "4,99 €"),
                    ("coins_7000", 7000, "9,99 €"), ("coins_16000", 16000, "19,99 €"), ("coins_36000", 36000, "39,99 €")
                };
                foreach (var row in table)
                    catalog.products.Add(new IapProductData { id = row.id, currency = CurrencyType.Coins, amount = row.coins, fallbackPrice = row.price });
            });

        private static SlotConfig GenerateSlot()
        {
            // id, файл, тип, вес, выплата за три
            var table = new (string id, string file, SlotSymbolKind kind, int weight, int pay)[]
            {
                ("chip_red", "chip_red_round", SlotSymbolKind.Normal, 14, 4),
                ("chip_blue", "chip_blue_square", SlotSymbolKind.Normal, 14, 4),
                ("chip_green", "chip_green_diamond", SlotSymbolKind.Normal, 14, 4),
                ("chip_yellow", "chip_yellow_triangle", SlotSymbolKind.Normal, 12, 5),
                ("chip_purple", "chip_purple_hexagon", SlotSymbolKind.Normal, 12, 5),
                ("heart", "health-heart", SlotSymbolKind.Normal, 9, 5),
                ("shield", "special_shield", SlotSymbolKind.Normal, 8, 6),
                ("swords", "special_swords", SlotSymbolKind.Normal, 8, 8),
                ("crown", "special_crown", SlotSymbolKind.Normal, 5, 10),
                ("seven", "special_seven", SlotSymbolKind.Normal, 4, 15),
                ("wild", "special_wild", SlotSymbolKind.Wild, 4, 0),
                ("x2", "special_x2", SlotSymbolKind.Multiplier, 3, 0),
            };

            var symbols = new Dictionary<string, SlotSymbolConfig>();
            foreach (var row in table)
                symbols[row.id] = Asset<SlotSymbolConfig>($"{Root}/Slot/Symbols/{row.id}.asset", s =>
                {
                    s.id = row.id;
                    s.sprite = Sprite($"{Art}/SlotSymbols/{row.file}.png");
                    s.kind = row.kind;
                    s.weight = row.weight;
                    s.triplePay = row.pay;
                });

            return Asset<SlotConfig>($"{Root}/Slot/SlotConfig.asset", config =>
            {
                foreach (var row in table) config.symbols.Add(symbols[row.id]);
                config.mixCombinations.Add(Mix("primary_chips", 3, symbols["chip_red"], symbols["chip_blue"], symbols["chip_green"]));
                config.mixCombinations.Add(Mix("battle_set", 6, symbols["swords"], symbols["shield"], symbols["heart"]));
                config.pairPay = 1;
            });
        }

        private static SlotMixCombination Mix(string id, int pay, params SlotSymbolConfig[] symbols) =>
            new() { id = id, pay = pay, symbols = symbols };

        private static List<CharacterConfig> GenerateCharacters()
        {
            // id, имя, цена в монетах, hp, атака, броня, крит
            var table = new (string id, string name, int price, int hp, int attack, int armor, float crit)[]
            {
                ("knight", "Рыцарь", 0, 120, 8, 6, 3f),
                ("witch", "Ведьма", 0, 105, 12, 4, 7f),
                ("barbarian", "Варвар", 1000, 110, 18, 5, 8f),
                ("dwarf", "Гном", 1500, 140, 12, 8, 4f),
                ("ninja", "Ниндзя", 2500, 105, 17, 4, 12f),
                ("wizard", "Волшебник", 3500, 130, 25, 7, 9f),
                ("beastman", "Зверолюд", 5000, 160, 20, 8, 7f),
                ("golem", "Голем", 7500, 220, 14, 14, 2f),
                ("eldar", "Эльдар", 10000, 140, 26, 8, 12f),
                ("alien", "Пришелец", 15000, 165, 28, 10, 10f),
                ("demon", "Демон", 20000, 180, 32, 11, 11f),
            };

            var result = new List<CharacterConfig>();
            foreach (var row in table)
                result.Add(Asset<CharacterConfig>($"{Root}/Characters/{row.id}.asset", c =>
                {
                    c.id = row.id;
                    c.displayName = row.name;
                    c.icon = Sprite($"{Art}/Chracters/Icons/{row.id}.png");
                    c.image = Sprite($"{Art}/Chracters/Heros/{row.id}.png");
                    c.card = Sprite($"{Art}/Chracters/Cards/{row.id}-card.png");
                    var folder = char.ToUpperInvariant(row.id[0]) + row.id.Substring(1);
                    c.animator = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                        $"Assets/Animations/{folder}/{folder}.controller");
                    c.unlockedByDefault = row.price == 0;
                    var order = System.Array.FindIndex(table, t => t.id == row.id);
                    c.unlockLevel = Mathf.Max(1, order);
                    c.rarity = order < 4 ? HeroRarity.Bronze : order < 6 ? HeroRarity.Silver
                        : order < 8 ? HeroRarity.Gold : order < 10 ? HeroRarity.Diamond : HeroRarity.Legend;
                    c.unlockCurrency = CurrencyType.Coins;
                    c.unlockPrice = row.price;
                    c.defaultStats = new CharacterStats
                        { hp = row.hp, attack = row.attack, armor = row.armor, critChance = row.crit };

                    for (var level = 2; level <= 10; level++)
                    {
                        var step = level - 1;
                        c.upgrades.Add(new CharacterUpgrade
                        {
                            level = level,
                            needExperience = 50 * step,
                            needCoins = 20 + 10 * (step - 1),
                            stats = new CharacterStats
                            {
                                hp = row.hp + Mathf.RoundToInt(row.hp * 0.04f * step),
                                attack = row.attack + Mathf.RoundToInt(row.attack * 0.04f * step),
                                armor = row.armor + Mathf.RoundToInt(row.armor * 0.04f * step),
                                critChance = row.crit + 0.2f * step
                            }
                        });
                    }
                }));

            Asset<CharacterDatabase>($"{Root}/Characters/CharacterDatabase.asset", db => db.characters.AddRange(result));
            return result;
        }

        private static void GenerateAchievements(List<CharacterConfig> characters)
        {
            var result = new List<AchievementConfig>();

            void Add(string id, string title, string condition, AchievementMetric metric, int threshold,
                int reward, CharacterConfig character = null, int tier = 0) =>
                result.Add(Asset<AchievementConfig>($"{Root}/Achievements/{id}.asset", a =>
                {
                    a.id = id;
                    a.title = title;
                    a.condition = condition;
                    a.metric = metric;
                    a.threshold = threshold;
                    a.rewardCoins = reward;
                    a.character = character;
                    a.tier = tier;
                }));

            foreach (var c in characters)
            {
                Add($"{c.id}-star", $"{c.displayName}: первые шаги", "Провести 5 боёв этим персонажем.",
                    AchievementMetric.CharacterBattles, 5, 50, c, 1);
                Add($"{c.id}-laurel", $"{c.displayName}: мастер арены", "Одержать 25 побед этим персонажем.",
                    AchievementMetric.CharacterWins, 25, 200, c, 2);
                Add($"{c.id}-trophy", $"{c.displayName}: сокрушительный удар", "Нанести 500 урона за один бой этим персонажем.",
                    AchievementMetric.CharacterBestDamage, 500, 500, c, 3);
            }

            Add("first-battle", "Первый бой", "Завершить первый бой.", AchievementMetric.TotalBattles, 1, 50);
            Add("wins-10", "Претендент", "Одержать 10 побед.", AchievementMetric.TotalWins, 10, 100);
            Add("battles-50", "Не сдаюсь", "Провести 50 боёв.", AchievementMetric.TotalBattles, 50, 250);
            Add("damage-1000", "Тысяча", "Нанести 1000 урона за один бой.", AchievementMetric.BestDamageInBattle, 1000, 500);
            Add("coins-1000", "Коллекционер монет", "Получить 1000 монет в боях.", AchievementMetric.CoinsCollected, 1000, 100);
            Add("spins-100", "Сто вращений", "Совершить 100 вращений барабана.", AchievementMetric.TotalSpins, 100, 100);
            Add("special-first", "Удачный поворот", "Впервые собрать особую комбинацию.", AchievementMetric.SpecialComboSeen, 1, 50);
            Add("all-characters", "Полная коллекция", "Открыть всех персонажей.", AchievementMetric.UnlockedCharacters,
                characters.Count, 1000);

            Asset<AchievementDatabase>($"{Root}/Achievements/AchievementDatabase.asset", db => db.achievements.AddRange(result));
        }

        private static void GenerateSlotPrefab(SlotConfig config)
        {
            if (File.Exists(PrefabPath)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));

            const float cellSize = 200f, pitch = 230f;
            var root = new GameObject("SlotMachine", typeof(RectTransform), typeof(SlotMachine));
            ((RectTransform)root.transform).sizeDelta = new Vector2(720f, 260f);
            var reels = new List<ReelView>();

            for (var i = 0; i < SlotEvaluator.LineLength; i++)
            {
                var reel = Child($"Reel{i + 1}", root.transform, new Vector2(220f, 260f), typeof(RectMask2D), typeof(ReelView));
                reel.anchoredPosition = new Vector2((i - 1) * 240f, 0f);
                var strip = Child("Strip", reel, new Vector2(220f, 260f));
                var cells = new Object[4];
                for (var j = 0; j < cells.Length; j++)
                {
                    var cell = Child($"Cell{j + 1}", strip, new Vector2(cellSize, cellSize), typeof(Image));
                    var image = cell.GetComponent<Image>();
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    cells[j] = image;
                }

                var view = reel.GetComponent<ReelView>();
                var serialized = new SerializedObject(view);
                serialized.FindProperty("strip").objectReferenceValue = strip;
                serialized.FindProperty("pitch").floatValue = pitch;
                SetArray(serialized.FindProperty("cells"), cells);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                reels.Add(view);
            }

            var machine = new SerializedObject(root.GetComponent<SlotMachine>());
            machine.FindProperty("config").objectReferenceValue = config;
            SetArray(machine.FindProperty("reels"), reels.ToArray());
            machine.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        private static RectTransform Child(string name, Transform parent, Vector2 size, params System.Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            foreach (var type in components) go.AddComponent(type);
            return rect;
        }

        private static void SetArray(SerializedProperty property, Object[] items)
        {
            property.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static Sprite Sprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"[ConfigGenerator] Нет спрайта {path}");
            return sprite;
        }

        private static T Asset<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            var asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
