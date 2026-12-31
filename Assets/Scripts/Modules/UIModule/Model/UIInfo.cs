using UnityEngine;

namespace com.Modules.UIModule
{
    internal static class UIInfo
    {
        public static Transform HUD { get; private set; }
        public static Camera UICamera { get; private set; }

        public static void AddHUD(Transform hud) => HUD = hud;
        public static void AddUICamera(Camera cam) => UICamera = cam;
    }
}
