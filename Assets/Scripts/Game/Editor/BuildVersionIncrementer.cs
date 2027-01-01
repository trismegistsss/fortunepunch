using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace com.FortunePunch.EditorTools
{
    /// <summary>
    /// Raises the version before every release (non-Development) build:
    /// the build number (Android Version Code + iOS Build Number, kept equal) and the patch of the version (1.0.1 -> 1.0.2).
    /// Development builds keep the version. Major/minor are raised by hand from the menu (Tools/Version).
    /// The new version is saved into ProjectSettings - commit it together with the release.
    /// </summary>
    public class BuildVersionIncrementer : IPreprocessBuildWithReport
    {
        private const string MenuRoot = "Tools/Version/";
        private const string AutoIncrementPref = "com.FortunePunch.EditorTools.AutoIncrementVersion";

        public int callbackOrder => 0;

        private static bool AutoIncrement
        {
            get => EditorPrefs.GetBool(AutoIncrementPref, true);
            set => EditorPrefs.SetBool(AutoIncrementPref, value);
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!AutoIncrement || (report.summary.options & BuildOptions.Development) != 0)
            {
                Debug.Log($"[Version] Build keeps version {Describe()}.");
                return;
            }

            BumpVersion(VersionPart.Patch);
            BumpBuildNumber();
            Save();
            Debug.Log($"[Version] Release build: version raised to {Describe()}.");
        }

        private enum VersionPart { Major, Minor, Patch }

        /// <summary>Raises one part of PlayerSettings.bundleVersion (major.minor.patch), zeroing the parts after it.</summary>
        private static void BumpVersion(VersionPart part)
        {
            string[] parts = PlayerSettings.bundleVersion.Split('.');
            int major = ParsePart(parts, 0);
            int minor = ParsePart(parts, 1);
            int patch = ParsePart(parts, 2);

            switch (part)
            {
                case VersionPart.Major: major++; minor = 0; patch = 0; break;
                case VersionPart.Minor: minor++; patch = 0; break;
                default: patch++; break;
            }

            PlayerSettings.bundleVersion = $"{major}.{minor}.{patch}";
        }

        private static int ParsePart(string[] parts, int index)
        {
            return index < parts.Length && int.TryParse(parts[index], out int value) ? value : 0;
        }

        /// <summary>One build number for both stores: the next one after the larger of the two current ones.</summary>
        private static void BumpBuildNumber()
        {
            int.TryParse(PlayerSettings.iOS.buildNumber, out int iosBuild);
            int next = Mathf.Max(PlayerSettings.Android.bundleVersionCode, iosBuild) + 1;

            PlayerSettings.Android.bundleVersionCode = next;
            PlayerSettings.iOS.buildNumber = next.ToString();
        }

        private static void Save()
        {
            AssetDatabase.SaveAssets();
        }

        private static string Describe()
        {
            return $"{PlayerSettings.bundleVersion} (build {PlayerSettings.Android.bundleVersionCode})";
        }

        [MenuItem(MenuRoot + "Show Current", priority = 0)]
        private static void ShowCurrent()
        {
            EditorUtility.DisplayDialog("Version", $"Version: {PlayerSettings.bundleVersion}\n" +
                $"Android Version Code: {PlayerSettings.Android.bundleVersionCode}\n" +
                $"iOS Build Number: {PlayerSettings.iOS.buildNumber}\n\n" +
                $"Auto-increment on release builds: {(AutoIncrement ? "on" : "off")}", "OK");
        }

        [MenuItem(MenuRoot + "Bump Patch (x.y.Z)", priority = 20)]
        private static void BumpPatchMenu() => BumpFromMenu(VersionPart.Patch);

        [MenuItem(MenuRoot + "Bump Minor (x.Y.0)", priority = 21)]
        private static void BumpMinorMenu() => BumpFromMenu(VersionPart.Minor);

        [MenuItem(MenuRoot + "Bump Major (X.0.0)", priority = 22)]
        private static void BumpMajorMenu() => BumpFromMenu(VersionPart.Major);

        [MenuItem(MenuRoot + "Bump Build Number Only", priority = 23)]
        private static void BumpBuildMenu()
        {
            BumpBuildNumber();
            Save();
            Debug.Log($"[Version] Build number raised: {Describe()}.");
        }

        private static void BumpFromMenu(VersionPart part)
        {
            BumpVersion(part);
            BumpBuildNumber();
            Save();
            Debug.Log($"[Version] Version raised to {Describe()}.");
        }

        [MenuItem(MenuRoot + "Auto-increment On Release Builds", priority = 40)]
        private static void ToggleAutoIncrement() => AutoIncrement = !AutoIncrement;

        [MenuItem(MenuRoot + "Auto-increment On Release Builds", true)]
        private static bool ToggleAutoIncrementValidate()
        {
            Menu.SetChecked(MenuRoot + "Auto-increment On Release Builds", AutoIncrement);
            return true;
        }
    }
}
