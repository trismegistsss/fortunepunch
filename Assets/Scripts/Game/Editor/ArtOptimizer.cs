using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace com.FortunePunch.EditorTools
{
    // Подбирает размер импорта каждой картинки по тому, как крупно она показана в сценах и префабах,
    // и раскладывает мелкие и средние спрайты по Sprite Atlas. Исходные PNG не меняются.
    public static class ArtOptimizer
    {
        private const string ArtRoot = "Assets/Art";
        private const string AtlasFolder = "Assets/Atlases";
        private const float Margin = 1.25f;          // запас под экраны плотнее референса 1080x1920
        private const int AtlasLimit = 1024;          // крупнее этого картинка остаётся отдельной
        private static readonly int[] Sizes = { 64, 128, 256, 512, 1024, 2048, 4096 };

        private sealed class Info
        {
            public float scale;                      // нужный размер относительно текущего (0 = не встретилась в вёрстке)
            public bool tiled;
        }

        [MenuItem("FortunePunch/Optimize Art And Build Atlases")]
        public static void Run()
        {
            var used = UsedTextures();
            var layout = MeasureLayout();
            var report = new StringBuilder();
            long before = 0, after = 0;
            var groups = new SortedDictionary<string, List<UnityEngine.Object>>();

            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.EndsWith(".gif")).ToList();

            // картинки, которые подставляются из кода и анимаций, берут общий размер по своей папке
            var groupNeeds = new Dictionary<string, float>();
            foreach (var path in paths)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var family = FamilyOf(path);
                if (family == null || texture == null || !layout.TryGetValue(path, out var info)) continue;
                var pixels = Mathf.Max(texture.width, texture.height) * info.scale * Margin;
                groupNeeds.TryGetValue(family, out var best);
                groupNeeds[family] = Mathf.Max(best, pixels);
            }

            var bytesBefore = used.Sum(p => StorageBytes(AssetDatabase.LoadAssetAtPath<Texture>(p)));

            foreach (var path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (importer == null || texture == null || importer.textureType != TextureImporterType.Sprite) continue;

                importer.GetSourceTextureWidthAndHeight(out var width, out var height);
                var source = Mathf.Max(width, height);
                var current = Mathf.Max(texture.width, texture.height);
                layout.TryGetValue(path, out var info);

                var needed = info != null && info.scale > 0f
                    ? current * info.scale * Margin
                    : importer.spriteBorder != Vector4.zero ? Mathf.Min(source, 1024) : DefaultSize(path, source);
                var shared = FamilyOf(path);
                if (shared != null)
                {
                    groupNeeds.TryGetValue(shared, out var measured);
                    needed = Mathf.Max(measured, shared == "Animations" ? 0f : DefaultSize(path, source));
                    if (needed <= 0f) needed = DefaultSize(path, source);
                }
                var size = Fit(Mathf.Min(needed, source));
                var result = Mathf.Min(size, source);
                var inBuild = used.Contains(path);
                var atlas = inBuild && result <= AtlasLimit && !(info != null && info.tiled) && !IsStandalone(path, result);

                Apply(importer, size, atlas);

                if (inBuild)
                {
                    before += (long)texture.width * texture.height;
                    var k = (float)result / source;
                    after += (long)(width * k) * (long)(height * k);
                }

                if (atlas)
                {
                    var group = GroupOf(path);
                    if (!groups.TryGetValue(group, out var list)) groups[group] = list = new List<UnityEngine.Object>();
                    list.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                }

                report.AppendLine($"{path}\t{source}->{result}\t{(atlas ? "atlas" : "single")}\t{(info == null ? "default" : "measured")}");
            }

            AssetDatabase.SaveAssets();
            if (AssetDatabase.IsValidFolder(AtlasFolder))
                foreach (var guid in AssetDatabase.FindAssets("t:SpriteAtlas", new[] { AtlasFolder }))
                {
                    var stale = AssetDatabase.GUIDToAssetPath(guid);
                    if (!groups.ContainsKey(Path.GetFileNameWithoutExtension(stale))) AssetDatabase.DeleteAsset(stale);
                }
            foreach (var group in groups) BuildAtlas(group.Key, group.Value);
            AssetDatabase.Refresh();
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget, false);

            var singles = used.Where(p => !groups.Values.Any(list => list.Any(o => AssetDatabase.GetAssetPath(o) == p)))
                .Sum(p => StorageBytes(AssetDatabase.LoadAssetAtPath<Texture>(p)));
            var pages = new StringBuilder();
            long atlasBytes = 0;
            foreach (var group in groups)
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>($"{AtlasFolder}/{group.Key}.spriteatlasv2");
                var textures = PagesOf(atlas);
                atlasBytes += textures.Sum(t => StorageBytes(t));
                pages.Append($"{group.Key}:{group.Value.Count}/{textures.Length}p ");
            }

            var summary = $"used={used.Count} megapixels {before / 1e6f:F1} -> {after / 1e6f:F1}; " +
                          $"MB {bytesBefore / 1048576f:F0} -> {(singles + atlasBytes) / 1048576f:F0} (atlases {atlasBytes / 1048576f:F0}); " +
                          pages;
            File.WriteAllText("Logs/art-optimizer.txt", summary + "\n" + report);
            Debug.Log("[ArtOptimizer] " + summary);
        }

        private static string FamilyOf(string path)
        {
            foreach (var family in new[] { "Animations", "Icons", "Heros", "Cards", "SlotSymbols" })
                if (path.Contains("/" + family + "/")) return family;
            return null;
        }

        private static long StorageBytes(Texture texture)
        {
            if (texture == null) return 0;
            var method = typeof(TextureImporter).Assembly.GetType("UnityEditor.TextureUtil")
                .GetMethod("GetStorageMemorySizeLong");
            return (long)method.Invoke(null, new object[] { texture });
        }

        private static Texture2D[] PagesOf(SpriteAtlas atlas)
        {
            var method = typeof(SpriteAtlasExtensions).GetMethod("GetPreviewTextures",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            return (Texture2D[])method.Invoke(null, new object[] { atlas });
        }

        private static HashSet<string> UsedTextures()
        {
            var roots = AssetDatabase.FindAssets("t:Prefab t:Scene t:AnimationClip t:Material t:ScriptableObject",
                    new[] { "Assets/Prefabs", "Assets/Scenes", "Assets/Animations", "Assets/Configs", "Assets/Resources" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            return new HashSet<string>(AssetDatabase.GetDependencies(roots, true)
                .Where(p => p.StartsWith(ArtRoot + "/", StringComparison.Ordinal)));
        }

        private static Dictionary<string, Info> MeasureLayout()
        {
            var result = new Dictionary<string, Info>();

            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
            {
                var scene = EditorSceneManager.OpenPreviewScene(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var root in scene.GetRootGameObjects())
                {
                    var canvas = root.GetComponent<Canvas>();
                    if (canvas == null) continue;
                    canvas.renderMode = RenderMode.WorldSpace;
                    Prepare(root);
                    Measure(root, result);
                }

                EditorSceneManager.ClosePreviewScene(scene);
            }

            var preview = EditorSceneManager.NewPreviewScene();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var holder = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(holder, preview);
                holder.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)holder.transform).sizeDelta = new Vector2(1080f, 1920f);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
                instance.transform.SetParent(holder.transform, false);
                Prepare(holder);
                Measure(holder, result);
                UnityEngine.Object.DestroyImmediate(holder);
            }

            EditorSceneManager.ClosePreviewScene(preview);
            return result;
        }

        private static void Prepare(GameObject root)
        {
            ((RectTransform)root.transform).sizeDelta = new Vector2(1080f, 1920f);
            root.transform.localScale = Vector3.one;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            foreach (var group in root.GetComponentsInChildren<LayoutGroup>(true).Reverse())
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
            Canvas.ForceUpdateCanvases();
        }

        private static void Measure(GameObject root, Dictionary<string, Info> result)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                var sprite = image.sprite;
                if (sprite == null) continue;
                var path = AssetDatabase.GetAssetPath(sprite.texture);
                if (!path.StartsWith(ArtRoot + "/", StringComparison.Ordinal)) continue;
                if (!result.TryGetValue(path, out var info)) result[path] = info = new Info();

                float scale;
                if (image.type == Image.Type.Sliced || image.type == Image.Type.Tiled)
                {
                    // рамки рисуются в собственном масштабе спрайта, а не по размеру прямоугольника
                    info.tiled |= image.type == Image.Type.Tiled;
                    scale = 100f / (sprite.pixelsPerUnit * Mathf.Max(0.01f, image.pixelsPerUnitMultiplier));
                }
                else
                {
                    var rect = image.rectTransform.rect.size;
                    var s = image.rectTransform.lossyScale;
                    var x = Mathf.Abs(rect.x * s.x) / sprite.rect.width;
                    var y = Mathf.Abs(rect.y * s.y) / sprite.rect.height;
                    scale = image.preserveAspect ? Mathf.Min(x, y) : Mathf.Max(x, y);
                }

                info.scale = Mathf.Max(info.scale, scale);
            }
        }

        // для картинок, которые пока нигде не стоят в вёрстке (подставляются из конфигов и кода)
        private static float DefaultSize(string path, int source)
        {
            if (path.Contains("/Icons/") || path.Contains("/SlotSymbols/")) return 256;
            if (path.Contains("/Heros/") || path.Contains("/Cards/")) return 1024;
            return Mathf.Min(source, 512);
        }

        // ближайшая степень двойки; превышение до 10% не удваивает размер
        private static int Fit(float needed) => Sizes.FirstOrDefault(s => s * 1.1f >= needed) is var found && found > 0
            ? found
            : Sizes[Sizes.Length - 1];

        // крупные портреты героев не кладём в атлас: иначе ради одного героя грузятся все
        private static bool IsStandalone(string path, int size) =>
            path.Contains("/Bacgrounds/") || path.Contains("/Animations/") ||
            (size > 512 && (path.Contains("/Heros/") || path.Contains("/Cards/")));

        private static string GroupOf(string path)
        {
            if (path.Contains("/Icons/") || path.Contains("/Portraits/")) return "Portraits";
            if (path.Contains("/Heros/") || path.Contains("/Cards/")) return "Characters";
            if (path.Contains("/SlotSymbols/")) return "SlotSymbols";
            if (path.Contains("/BattleUI/")) return "Battle";
            if (path.Contains("/MainScreen/") || path.Contains("/StartScreen/")) return "Main";
            var parts = path.Split('/');
            var windows = Array.IndexOf(parts, "UIWindows");
            if (windows >= 0 && windows + 2 < parts.Length)
                return "Window_" + char.ToUpperInvariant(parts[windows + 1][0]) + parts[windows + 1].Substring(1);
            return "Common";
        }

        private static void Apply(TextureImporter importer, int size, bool atlas)
        {
            importer.maxTextureSize = size;
            importer.mipmapEnabled = false;
            // атлас сжимается сам: исходник участника оставляем без сжатия, чтобы не сжимать дважды
            importer.textureCompression = atlas
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.Compressed;

            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = !atlas;
            android.maxTextureSize = size;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        private static void BuildAtlas(string name, List<UnityEngine.Object> textures)
        {
            Directory.CreateDirectory(AtlasFolder);
            var path = $"{AtlasFolder}/{name}.spriteatlasv2";
            var atlas = new SpriteAtlasAsset();
            atlas.Add(textures.ToArray());
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            importer.includeInBuild = true;
            var packing = importer.packingSettings;
            packing.enableRotation = false;          // повёрнутые спрайты ломают UI Image
            packing.enableTightPacking = false;
            packing.padding = 4;
            packing.enableAlphaDilation = true;
            importer.packingSettings = packing;

            var texture = importer.textureSettings;
            texture.generateMipMaps = false;
            texture.filterMode = FilterMode.Bilinear;
            importer.textureSettings = texture;

            var android = importer.GetPlatformSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 2048;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformSettings(android);
            importer.SaveAndReimport();
        }
    }
}
