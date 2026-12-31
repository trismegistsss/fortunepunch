using UnityEngine;

namespace com.KTLOT.Config.InputActions
{
    public class InputActionIconProvider : MonoBehaviour
    {
        [SerializeField]
        private InputActionIconConfig iconConfig;

        private static InputActionIconProvider instance;

        public InputActionIconProvider GetInstance() => instance;

        public const string UIMap = "UI";
        public const string PlayerMap = "Player";

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                // Удаляем только дублирующий компонент, а не весь GameObject:
                // провайдер часто висит на HUD ("UI"), который должен пережить дедупликацию
                // (напр. при аддитивной загрузке сцены Cutscene поверх уровня).
                Destroy(this);
                return;
            }
            instance = this;
        }

        public static string GetIconName(string mapName, string actionName, Platform platform)
        {
            if (instance == null || instance.iconConfig == null)
            {
                Debug.LogWarning("InputActionIconProvider not initialized or iconConfig not assigned.");
                return string.Empty;
            }

            return instance.iconConfig.GetIconName(mapName, actionName, platform);
        }

        public static string GetStickIconName(string mapName, string actionName, Direction direction, Platform platform)
        {
            if (instance == null || instance.iconConfig == null)
            {
                Debug.LogWarning("InputActionIconProvider not initialized or iconConfig not assigned.");
                return string.Empty;
            }

            return instance.iconConfig.GetStickIconName(mapName, actionName, direction, platform);
        }

        public static string GetLabel(string actionName, out bool isStick) {
            if (instance == null || instance.iconConfig == null)
            {
                Debug.LogWarning("InputActionIconProvider not initialized or iconConfig not assigned.");
                isStick = false;
                return string.Empty;
            }

            var label = instance.iconConfig.GetLabel(UIMap, actionName, out isStick);

            if (label != string.Empty) return label;

            label = instance.iconConfig.GetLabel(PlayerMap, actionName, out isStick);

            return label;
        }

        public static int GetOrder(string actionName) {
            if (instance == null || instance.iconConfig == null)
            {
                Debug.LogWarning("InputActionIconProvider not initialized or iconConfig not assigned.");
                return -1;
            }

            var order = instance.iconConfig.GetOrder(UIMap, actionName);

            if (order != -1) return order;

            order = instance.iconConfig.GetOrder(PlayerMap, actionName);

            return order;
        }

        public static InputActionIconConfig GetConfig()
        {
            if (instance == null)
                Debug.LogWarning("InputActionIconProvider not initialized.");
            return instance?.iconConfig;
        }
    }
}
