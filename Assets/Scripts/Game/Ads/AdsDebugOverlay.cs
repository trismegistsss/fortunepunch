using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Ads
{
    // Экранный лог рекламы и согласия (CMP) для проверки на телефоне без adb. Показывается только в Development-сборке
    // при включённом тестовом режиме Appodeal (AdsManager добавляет компонент). Нажатие по тексту ничего не делает.
    public sealed class AdsDebugOverlay : MonoBehaviour
    {
        const int MAX_LINES = 12;

        static readonly List<string> lines = new List<string>();

        GUIStyle style;

        void OnEnable()
        {
            Application.logMessageReceived += onLog;
        }

        void OnDisable()
        {
            Application.logMessageReceived -= onLog;
        }

        // Сообщения плагина Google Play Games (причина отказа во входе) тоже показываем на экране
        static void onLog(string message, string stackTrace, LogType type)
        {
            if (message.StartsWith("[Ads]") || (message.IndexOf("Play Games", System.StringComparison.OrdinalIgnoreCase) < 0
                && message.IndexOf("GooglePlayGames", System.StringComparison.OrdinalIgnoreCase) < 0))
                return;

            string text = message.Length > 150 ? message.Substring(0, 150) : message;
            lines.Add(System.DateTime.Now.ToString("HH:mm:ss") + " [PG] " + text);

            if (lines.Count > MAX_LINES)
                lines.RemoveAt(0);
        }

        public static void Add(string text)
        {
            Debug.Log("[Ads] " + text);

            lines.Add(System.DateTime.Now.ToString("HH:mm:ss") + " " + text);

            if (lines.Count > MAX_LINES)
                lines.RemoveAt(0);
        }

        void OnGUI()
        {
            if (lines.Count == 0)
                return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.fontSize = Mathf.Max(14, Screen.height / 70);
                style.normal.textColor = Color.white;
                style.wordWrap = true;
            }

            GUI.depth = -1000;
            Rect area = new Rect(8f, Screen.height * 0.12f, Screen.width - 16f, Screen.height * 0.3f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(area, string.Join("\n", lines.ToArray()), style);
        }
    }
}
