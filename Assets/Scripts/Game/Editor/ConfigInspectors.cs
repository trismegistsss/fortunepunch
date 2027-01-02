using System.Collections.Generic;
using System.Linq;
using com.FortunePunch.Achievements;
using com.FortunePunch.Ads;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Iap;
using com.FortunePunch.Leaderboards;
using com.FortunePunch.Slot;
using UnityEditor;
using UnityEngine;

namespace com.FortunePunch.EditorTools
{
    // Общее оформление инспекторов настроек. Только редактор: на игру не влияет.
    internal static class ConfigGui
    {
        private static GUIStyle _title, _subtitle, _box, _cell;

        public static GUIStyle Title => _title ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 17 };
        public static GUIStyle Subtitle => _subtitle ??= new GUIStyle(EditorStyles.label) { fontSize = 11, wordWrap = true };
        public static GUIStyle Box => _box ??= new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(10, 10, 8, 10), margin = new RectOffset(0, 0, 4, 8) };
        public static GUIStyle Cell => _cell ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };

        public static void Header(string title, string subtitle, Sprite sprite = null)
        {
            using (new EditorGUILayout.HorizontalScope(Box))
            {
                if (sprite != null)
                {
                    Sprite(GUILayoutUtility.GetRect(72, 72, GUILayout.Width(72)), sprite);
                    GUILayout.Space(8);
                }

                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label(title, Title);
                    GUILayout.Label(subtitle, Subtitle);
                }
            }
        }

        public static void Section(string title) => GUILayout.Label(title, EditorStyles.boldLabel);

        // спрайт с сохранением пропорций на тёмной подложке
        public static void Sprite(Rect area, Sprite sprite)
        {
            EditorGUI.DrawRect(area, new Color(0f, 0f, 0f, 0.18f));
            if (sprite == null || sprite.texture == null)
            {
                GUI.Label(area, "нет", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            var rect = sprite.textureRect;
            var scale = Mathf.Min(area.width / rect.width, area.height / rect.height);
            var target = new Rect(0, 0, rect.width * scale, rect.height * scale) { center = area.center };
            var uv = new Rect(rect.x / sprite.texture.width, rect.y / sprite.texture.height,
                rect.width / sprite.texture.width, rect.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(target, sprite.texture, uv);
        }

        // поле спрайта крупной карточкой: картинка, под ней выбор ассета
        public static void SpriteCard(SerializedProperty property, string label, float size)
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(size)))
            {
                GUILayout.Label(label, EditorStyles.centeredGreyMiniLabel, GUILayout.Width(size));
                var area = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size));
                Sprite(area, property.objectReferenceValue as Sprite);
                // ObjectField вместо PropertyField: [Header] у поля не ломает ряд карточек
                property.objectReferenceValue = EditorGUILayout.ObjectField(property.objectReferenceValue, typeof(Sprite), false,
                    GUILayout.Width(size), GUILayout.Height(EditorGUIUtility.singleLineHeight));
            }
        }

        public static void Field(SerializedObject so, string name, string label = null)
        {
            var property = so.FindProperty(name);
            EditorGUILayout.PropertyField(property, new GUIContent(label ?? property.displayName, property.tooltip), true);
        }

        public static void Bar(float value, string text)
        {
            var rect = GUILayoutUtility.GetRect(60, 17, GUILayout.ExpandWidth(true));
            EditorGUI.ProgressBar(rect, Mathf.Clamp01(value), text);
        }

        // ячейка таблицы, редактирующая поле другого ассета (с отменой)
        public static void Cell_(SerializedObject so, string name, float width)
        {
            EditorGUILayout.PropertyField(so.FindProperty(name), GUIContent.none, GUILayout.Width(width));
        }

        public static void Head(params (string text, float width)[] columns)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                foreach (var (text, width) in columns)
                    GUILayout.Label(text, EditorStyles.miniBoldLabel, width > 0 ? GUILayout.Width(width) : GUILayout.ExpandWidth(true));
        }

        public static void Ping(Object asset)
        {
            if (GUILayout.Button("›", EditorStyles.miniButton, GUILayout.Width(22))) Selection.activeObject = asset;
        }

        // значок ассета в окне Project: сама картинка вместо значка ScriptableObject
        public static Texture2D Preview(Sprite sprite, int width, int height)
        {
            if (sprite == null || sprite.texture == null || width <= 0 || height <= 0) return null;

            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, Color.clear);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, width, height, 0);

            var rect = sprite.textureRect;
            var scale = Mathf.Min(width / rect.width, height / rect.height);
            var area = new Rect(0, 0, rect.width * scale, rect.height * scale) { center = new Vector2(width / 2f, height / 2f) };
            var uv = new Rect(rect.x / sprite.texture.width, rect.y / sprite.texture.height,
                rect.width / sprite.texture.width, rect.height / sprite.texture.height);
            Graphics.DrawTexture(area, sprite.texture, uv, 0, 0, 0, 0);

            GL.PopMatrix();
            var result = new Texture2D(width, height, TextureFormat.ARGB32, false);
            result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            result.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return result;
        }
    }

    [CustomEditor(typeof(SlotSymbolConfig))]
    internal sealed class SlotSymbolEditor : Editor
    {
        public override Texture2D RenderStaticPreview(string path, Object[] subAssets, int width, int height) =>
            ConfigGui.Preview(((SlotSymbolConfig)target).sprite, width, height);

        public override void OnInspectorGUI()
        {
            var symbol = (SlotSymbolConfig)target;
            serializedObject.Update();
            ConfigGui.Header(symbol.name, $"{symbol.kind} · вес {symbol.weight}", symbol.sprite);

            using (new EditorGUILayout.HorizontalScope(ConfigGui.Box))
            {
                ConfigGui.SpriteCard(serializedObject.FindProperty("sprite"), "Картинка", 140);
                GUILayout.Space(8);
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUIUtility.labelWidth = 90;
                    ConfigGui.Field(serializedObject, "id", "Id");
                    ConfigGui.Field(serializedObject, "kind", "Тип");
                    ConfigGui.Field(serializedObject, "weight", "Вес");
                    if (symbol.kind == SlotSymbolKind.Normal) ConfigGui.Field(serializedObject, "triplePay", "За три");
                    if (symbol.kind == SlotSymbolKind.Multiplier) ConfigGui.Field(serializedObject, "multiplier", "Множитель");
                    EditorGUIUtility.labelWidth = 0;
                }
            }

            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(SlotConfig))]
    internal sealed class SlotConfigEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var config = (SlotConfig)target;
            var symbols = config.symbols.Where(s => s != null).ToList();
            float total = symbols.Sum(s => s.weight);
            serializedObject.Update();
            ConfigGui.Header("Барабан", $"Символов: {symbols.Count} · сумма весов: {total} · комбинаций: {config.mixCombinations.Count}");

            using (new EditorGUILayout.VerticalScope(ConfigGui.Box))
            {
                ConfigGui.Head(("", 40), ("Символ", 0), ("Вес", 50), ("Шанс на барабане", 120), ("За три", 50), ("", 22));
                foreach (var symbol in symbols)
                {
                    var so = new SerializedObject(symbol);
                    using (new EditorGUILayout.HorizontalScope(GUILayout.Height(36)))
                    {
                        ConfigGui.Sprite(GUILayoutUtility.GetRect(36, 36, GUILayout.Width(36)), symbol.sprite);
                        GUILayout.Label(symbol.id, ConfigGui.Cell, GUILayout.Height(36), GUILayout.MinWidth(40));
                        ConfigGui.Cell_(so, "weight", 50);
                        var chance = total > 0 ? symbol.weight / total : 0;
                        using (new EditorGUILayout.VerticalScope(GUILayout.Width(120))) ConfigGui.Bar(chance, $"{chance:P1}");
                        if (symbol.kind == SlotSymbolKind.Normal) ConfigGui.Cell_(so, "triplePay", 50);
                        else GUILayout.Label(symbol.kind.ToString(), EditorStyles.miniLabel, GUILayout.Width(50));
                        ConfigGui.Ping(symbol);
                    }

                    so.ApplyModifiedProperties();
                }

                EditorGUILayout.PropertyField(serializedObject.FindProperty("symbols"), new GUIContent("Список символов"), true);
            }

            using (new EditorGUILayout.VerticalScope(ConfigGui.Box))
            {
                ConfigGui.Section("Смешанные комбинации");
                foreach (var mix in config.mixCombinations)
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        foreach (var symbol in mix.symbols)
                            ConfigGui.Sprite(GUILayoutUtility.GetRect(36, 36, GUILayout.Width(36)), symbol != null ? symbol.sprite : null);
                        GUILayout.Label($"  {mix.id}  →  ×{mix.pay}", ConfigGui.Cell, GUILayout.Height(36));
                    }

                EditorGUILayout.PropertyField(serializedObject.FindProperty("mixCombinations"), new GUIContent("Редактировать"), true);
                ConfigGui.Field(serializedObject, "pairPay", "Выплата за пару");
            }

            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(CharacterConfig))]
    internal sealed class CharacterEditor : Editor
    {
        public override Texture2D RenderStaticPreview(string path, Object[] subAssets, int width, int height)
        {
            var character = (CharacterConfig)target;
            return ConfigGui.Preview(character.icon != null ? character.icon : character.image, width, height);
        }

        public override void OnInspectorGUI()
        {
            var character = (CharacterConfig)target;
            serializedObject.Update();
            ConfigGui.Header(string.IsNullOrEmpty(character.displayName) ? character.name : character.displayName,
                character.unlockedByDefault ? "Открыт сразу" : $"Открытие: {character.unlockPrice} {character.unlockCurrency}", character.icon);

            using (new EditorGUILayout.VerticalScope(ConfigGui.Box))
            {
                var size = Mathf.Clamp((EditorGUIUtility.currentViewWidth - 70) / 3f, 80, 190);
                using (new EditorGUILayout.HorizontalScope())
                {
                    ConfigGui.SpriteCard(serializedObject.FindProperty("icon"), "Иконка", size);
                    ConfigGui.SpriteCard(serializedObject.FindProperty("image"), "Изображение", size);
                    ConfigGui.SpriteCard(serializedObject.FindProperty("card"), "Карточка", size);
                }

                ConfigGui.Field(serializedObject, "animator", "Анимация");
                ConfigGui.Field(serializedObject, "id", "Id");
                ConfigGui.Field(serializedObject, "displayName", "Имя");
                ConfigGui.Field(serializedObject, "rarity", "Редкость");
            }

            using (new EditorGUILayout.VerticalScope(ConfigGui.Box))
            {
                ConfigGui.Field(serializedObject, "unlockedByDefault", "Открыт сразу");
                using (new EditorGUI.DisabledScope(character.unlockedByDefault))
                {
                    ConfigGui.Field(serializedObject, "unlockLevel", "С уровня игрока");
                    ConfigGui.Field(serializedObject, "unlockCurrency", "Валюта");
                    ConfigGui.Field(serializedObject, "unlockPrice", "Цена");
                }
            }

            using (new EditorGUILayout.VerticalScope(ConfigGui.Box))
            {
                ConfigGui.Section("Параметры по уровням");
                ConfigGui.Head(("Ур.", 30), ("Опыт", 0), ("Монеты", 0), ("HP", 0), ("Атака", 0), ("Броня", 0), ("Крит %", 0), ("", 20));
                StatsRow(serializedObject.FindProperty("defaultStats"), null);

                var upgrades = serializedObject.FindProperty("upgrades");
                for (var i = 0; i < upgrades.arraySize; i++)
                {
                    var upgrade = upgrades.GetArrayElementAtIndex(i);
                    if (StatsRow(upgrade.FindPropertyRelative("stats"), upgrade)) continue;
                    upgrades.DeleteArrayElementAtIndex(i);
                    break;
                }

                if (GUILayout.Button("Добавить уровень"))
                {
                    upgrades.arraySize++;
                    upgrades.GetArrayElementAtIndex(upgrades.arraySize - 1).FindPropertyRelative("level").intValue = upgrades.arraySize + 1;
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        // false - строку просят удалить
        private static bool StatsRow(SerializedProperty stats, SerializedProperty upgrade)
        {
            var keep = true;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(upgrade == null ? "1" : upgrade.FindPropertyRelative("level").intValue.ToString(), GUILayout.Width(30));
                if (upgrade == null)
                {
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.TextField("—", GUILayout.MinWidth(20));
                        EditorGUILayout.TextField("—", GUILayout.MinWidth(20));
                    }
                }
                else
                {
                    Value(upgrade.FindPropertyRelative("needExperience"));
                    Value(upgrade.FindPropertyRelative("needCoins"));
                }

                Value(stats.FindPropertyRelative("hp"));
                Value(stats.FindPropertyRelative("attack"));
                Value(stats.FindPropertyRelative("armor"));
                var crit = stats.FindPropertyRelative("critChance");
                crit.floatValue = Mathf.Clamp(EditorGUILayout.FloatField(crit.floatValue, GUILayout.MinWidth(20)), 0, 100);

                if (upgrade == null) GUILayout.Space(23);
                else keep = !GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(20));
            }

            return keep;
        }

        private static void Value(SerializedProperty property) =>
            EditorGUILayout.PropertyField(property, GUIContent.none, GUILayout.MinWidth(20));
    }

    [CustomEditor(typeof(CharacterDatabase))]
    internal sealed class CharacterDatabaseEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var database = (CharacterDatabase)target;
            serializedObject.Update();
            ConfigGui.Header("Персонажи", $"Всего: {database.characters.Count} · порядок = порядок в магазине");

            foreach (var character in database.characters.Where(c => c != null))
                using (new EditorGUILayout.HorizontalScope(ConfigGui.Box))
                {
                    ConfigGui.Sprite(GUILayoutUtility.GetRect(64, 64, GUILayout.Width(64)), character.icon);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Label(character.displayName, EditorStyles.boldLabel);
                        var stats = character.defaultStats;
                        GUILayout.Label($"HP {stats.hp} · атака {stats.attack} · броня {stats.armor} · крит {stats.critChance}%", EditorStyles.miniLabel);
                        GUILayout.Label(character.unlockedByDefault ? "открыт сразу" : $"{character.unlockPrice} {character.unlockCurrency}", EditorStyles.miniLabel);
                    }

                    ConfigGui.Ping(character);
                }

            EditorGUILayout.PropertyField(serializedObject.FindProperty("characters"), new GUIContent("Список и порядок"), true);
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(AchievementConfig))]
    [CanEditMultipleObjects]
    internal sealed class AchievementEditor : Editor
    {
        public override Texture2D RenderStaticPreview(string path, Object[] subAssets, int width, int height) =>
            ConfigGui.Preview(((AchievementConfig)target).icon, width, height);

        public override void OnInspectorGUI()
        {
            var achievement = (AchievementConfig)target;
            serializedObject.Update();
            ConfigGui.Header(achievement.title, achievement.condition, achievement.icon);

            using (new EditorGUILayout.HorizontalScope(ConfigGui.Box))
            {
                ConfigGui.SpriteCard(serializedObject.FindProperty("icon"), "Значок", 110);
                GUILayout.Space(8);
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUIUtility.labelWidth = 90;
                    ConfigGui.Field(serializedObject, "id", "Id");
                    ConfigGui.Field(serializedObject, "title", "Название");
                    ConfigGui.Field(serializedObject, "character", "Персонаж");
                    ConfigGui.Field(serializedObject, "tier", "Ранг");
                    ConfigGui.Field(serializedObject, "metric", "Что считать");
                    ConfigGui.Field(serializedObject, "threshold", "Цель");
                    ConfigGui.Field(serializedObject, "rewardCoins", "Награда");
                    EditorGUIUtility.labelWidth = 0;
                }
            }

            ConfigGui.Field(serializedObject, "condition", "Условие");
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(AchievementDatabase))]
    internal sealed class AchievementDatabaseEditor : Editor
    {
        private string _search = "";

        public override void OnInspectorGUI()
        {
            var database = (AchievementDatabase)target;
            var all = database.achievements.Where(a => a != null).ToList();
            serializedObject.Update();
            ConfigGui.Header("Достижения", $"Всего: {all.Count} · сумма наград: {all.Sum(a => a.rewardCoins)} монет");

            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            var shown = all.Where(a => string.IsNullOrEmpty(_search) ||
                                       $"{a.id} {a.title} {a.metric}".ToLower().Contains(_search.ToLower()));

            ConfigGui.Head(("", 36), ("Название", Mathf.Max(60, EditorGUIUtility.currentViewWidth - 240)), ("Цель", 60), ("Награда", 60), ("", 22));
            foreach (var achievement in shown)
            {
                var so = new SerializedObject(achievement);
                using (new EditorGUILayout.HorizontalScope(GUILayout.Height(36)))
                {
                    ConfigGui.Sprite(GUILayoutUtility.GetRect(36, 36, GUILayout.Width(36)), achievement.icon);
                    // ширина задана явно, чтобы столбцы не прыгали от длины названия
                    var nameWidth = Mathf.Max(60, EditorGUIUtility.currentViewWidth - 240);
                    using (new EditorGUILayout.VerticalScope(GUILayout.Width(nameWidth)))
                    {
                        GUILayout.Label(achievement.title, ConfigGui.Cell);
                        GUILayout.Label(achievement.metric.ToString(), EditorStyles.miniLabel);
                    }

                    ConfigGui.Cell_(so, "threshold", 60);
                    ConfigGui.Cell_(so, "rewardCoins", 60);
                    ConfigGui.Ping(achievement);
                }

                so.ApplyModifiedProperties();
            }

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("achievements"), new GUIContent("Список"), true);
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(BalanceConfig))]
    internal sealed class BalanceConfigEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var config = (BalanceConfig)target;
            serializedObject.Update();
            ConfigGui.Header("Баланс", $"Уровней: {config.MaxLevel} · кристаллов в сутки бесплатно: {config.dailyGems}");

            using (new EditorGUILayout.VerticalScope(ConfigGui.Box))
            {
                ConfigGui.Field(serializedObject, "startCoins", "Монеты");
            }

            using (new EditorGUILayout.VerticalScope(ConfigGui.Box))
            {
                ConfigGui.Field(serializedObject, "startGems", "Кристаллы на старте");
                ConfigGui.Field(serializedObject, "dailyGems", "Раз в сутки");
                ConfigGui.Field(serializedObject, "rewardedGems", "За рекламу");
                ConfigGui.Field(serializedObject, "exchangesPerDay", "Обменов в сутки");
                EditorGUILayout.PropertyField(serializedObject.FindProperty("exchange"), new GUIContent("Обмен монет"), true);
            }

            using (new EditorGUILayout.VerticalScope(ConfigGui.Box))
            {
                var max = Mathf.Max(1, config.experienceToNextLevel.DefaultIfEmpty(1).Max());
                for (var i = 0; i < config.experienceToNextLevel.Count; i++)
                    ConfigGui.Bar((float)config.experienceToNextLevel[i] / max, $"{i + 1} → {i + 2}: {config.experienceToNextLevel[i]}");
                ConfigGui.Field(serializedObject, "experienceToNextLevel", "Редактировать");
            }

            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(IapCatalog))]
    internal sealed class IapCatalogEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var catalog = (IapCatalog)target;
            serializedObject.Update();
            ConfigGui.Header("Покупки", $"Строк: {catalog.products.Count} · id покупок за деньги должны совпадать с Play Console");

            var products = serializedObject.FindProperty("products");
            ConfigGui.Head(("Id товара", 0), ("Монеты", 55), ("Цена", 50), ("Акция", 90), ("Вкл", 30), ("", 20));
            for (var i = 0; i < products.arraySize; i++)
            {
                var product = products.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.HorizontalScope())
                {
                    Value(product, "id", 0);
                    Value(product, "amount", 55);
                    Value(product, "fallbackPrice", 50);
                    Value(product, "special", 90);
                    Value(product, "active", 30);
                    if (!GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(20))) continue;
                    products.DeleteArrayElementAtIndex(i);
                    break;
                }
            }

            if (GUILayout.Button("Добавить товар")) products.arraySize++;
            if (GUILayout.Button("Загрузить заново из Purchase.csv"))
            {
                PurchaseCsvImporter.Import();
                GUIUtility.ExitGUI();
            }

            var ids = catalog.products.Select(p => p.id).ToList();
            if (ids.Any(string.IsNullOrEmpty) || ids.Distinct().Count() != ids.Count)
                EditorGUILayout.HelpBox("Есть пустой или повторяющийся id.", MessageType.Error);

            serializedObject.ApplyModifiedProperties();
        }

        private static void Value(SerializedProperty product, string name, float width) =>
            EditorGUILayout.PropertyField(product.FindPropertyRelative(name), GUIContent.none,
                width > 0 ? GUILayout.Width(width) : GUILayout.MinWidth(60));
    }

    [CustomEditor(typeof(AdsConfig))]
    internal sealed class AdsConfigEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var config = (AdsConfig)target;
            ConfigGui.Header("Реклама", $"Режим: {config.mode} · тестовый: {(config.appodealTestMode ? "да" : "нет")}");

            if (config.mode == AdsMode.Appodeal && string.IsNullOrEmpty(config.appodealAndroidKey))
                EditorGUILayout.HelpBox("Не задан Appodeal App Key (Android).", MessageType.Warning);
            if (config.appodealTestMode)
                EditorGUILayout.HelpBox("Тестовый режим включён: перед релизом выключить.", MessageType.Info);

            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(LeaderboardConfig))]
    internal sealed class LeaderboardConfigEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var config = (LeaderboardConfig)target;
            ConfigGui.Header("Таблицы рекордов и рейтинга", "ID из Play Console > Play Games Services > Leaderboards");

            if (string.IsNullOrEmpty(config.recordsAndroidId) || string.IsNullOrEmpty(config.ratingAndroidId))
                EditorGUILayout.HelpBox("Пока ID пуст, работает местная таблица с выдуманными соперниками.", MessageType.Info);

            DrawDefaultInspector();
        }
    }
}
