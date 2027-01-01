using System;
using System.Collections;
using Facebook.Unity;
using Facebook.Unity.Settings;
using UnityEngine;
using com.FortunePunch.Ads;
using com.FortunePunch.Legal;

namespace com.FortunePunch.MetaSdk
{
    /// <summary>
    /// Facebook SDK: по нему Meta считает установки и запуски. Игроку ничего не показывает и входа не просит.
    /// Запускается только с согласия: в приветственном окне нажато Accept (AdConsent), а в ЕС / Великобритании /
    /// Швейцарии ещё и дано согласие в окне Google (CMP, ответ в формате IAB TCF). До этого в манифесте SDK выключен
    /// (AutoInit, AutoLogAppEvents, AdvertiserIDCollection = false) и ничего не отправляет.
    /// Работает только на устройстве и только когда в настройках Facebook заполнен Client Token.
    /// </summary>
    public class FacebookService : MonoBehaviour
    {
        // сколько ждать окно согласия Google, если сервер не отвечает (дальше решает ответ прошлых запусков)
        const float CmpTimeout = 120f;

        static FacebookService instance;

        bool decided;                // первое решение за запуск принято
        bool allowed;                // согласие есть сейчас
        bool initStarted;
        volatile bool recheck;       // согласие изменили: перечитать в Update

        // игрок изменил согласие (кнопка PRIVACY); можно вызывать из любого потока
        public static void Refresh()
        {
            if (instance != null) instance.recheck = true;
        }

        // true, пока запущенный SDK ещё не решил, включаться ли ему, и не инициализировался
        public static bool IsPending { get; private set; }

        // вызывает StartController
        public static void Launch()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(FacebookSettings.ClientToken))
            {
                Debug.LogWarning("Facebook SDK выключен: не задан Client Token");
                return;
            }

            if (instance != null) return;

            IsPending = true;
            var host = new GameObject(nameof(FacebookService));
            DontDestroyOnLoad(host);
            host.AddComponent<FacebookService>();
#endif
        }

    private IEnumerator Start()
        {
            instance = this;
            AdConsent.Changed += Refresh;

            // ответ в приветственном окне (при первом запуске оно открывается после заставки)
            while (!AdConsent.IsDecided) yield return null;

            // рекламу запускает сама игра, здесь только ждём: раньше неё AdsManager не создаём
            AdsManager ads;
            while ((ads = FindAnyObjectByType<AdsManager>()) == null) yield return null;

            float waitedFrom = Time.realtimeSinceStartup;
            while (!ads.ConsentFlowDone && Time.realtimeSinceStartup - waitedFrom < CmpTimeout) yield return null;

            decided = true;
            recheck = false;
            Apply();
        }

        private void Update()
        {
            if (!decided || !recheck) return;

            recheck = false;
            Apply();
        }

        private void OnDestroy()
        {
            AdConsent.Changed -= Refresh;
        }

        // Включает или выключает SDK по текущему согласию
        private void Apply()
        {
            allowed = AdConsent.IsGranted && CmpAllows();

            if (!allowed)
            {
                Debug.Log("Facebook SDK выключен: нет согласия игрока");
                SetCollection(false);
                IsPending = false;
                return;
            }

            CallSdk("setAutoInitEnabled", true);

            if (FB.IsInitialized) OnInitialized();
            else if (!initStarted)
            {
                initStarted = true;
                FB.Init(OnInitialized);
            }
        }

        // Ответ окна Google (CMP). Вне ЕС согласие не нужно (IABTCF_gdprApplies = 0). В ЕС нужны цели TCF 1 (доступ к
        // данным на устройстве) и 7 (замер рекламы). Если ответа ещё нет (не было сети), считаем, что нельзя.
    private static bool CmpAllows()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var prefs = activity.Call<AndroidJavaObject>("getSharedPreferences", Application.identifier + "_preferences", 0))
                {
                    if (!prefs.Call<bool>("contains", "IABTCF_gdprApplies")) return false;
                    if (prefs.Call<int>("getInt", "IABTCF_gdprApplies", 1) == 0) return true;

                    string purposes = prefs.Call<string>("getString", "IABTCF_PurposeConsents", "");
                    if (purposes == null || purposes.Length < 7 || purposes[0] != '1' || purposes[6] != '1') return false;

                    return HasMetaConsent(prefs.Call<string>("getString", "IABTCF_AddtlConsent", ""));
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Facebook SDK: не удалось прочитать согласие: " + e.Message);
                return false;
            }
#else
            return false;
#endif
        }

    // Meta не входит в список IAB TCF: согласие на неё Google пишет в IABTCF_AddtlConsent, например "2~61.89.122~dv.43.46":
        // версия, затем номера партнёров с согласием (после "dv." идут показанные, но без согласия). 89 - Meta.
        private static bool HasMetaConsent(string addtlConsent)
        {
            if (string.IsNullOrEmpty(addtlConsent)) return false;

            var parts = addtlConsent.Split('~');
            return parts.Length > 1 && Array.IndexOf(parts[1].Split('.'), "89") >= 0;
        }


    private void OnInitialized()
        {
            IsPending = false;

            if (!FB.IsInitialized)
            {
                Debug.LogWarning("Facebook SDK не инициализировался");
                return;
            }

            // пока SDK запускался, игрок мог отказаться
            if (!allowed)
            {
                SetCollection(false);
                return;
            }

            if (Debug.isDebugBuild) EnableDebugLog();
            SetCollection(true);
            Debug.Log("Facebook SDK инициализирован, App ID " + FB.AppId);
            FB.ActivateApp();
        }

        // SDK запоминает эти флаги между запусками, поэтому при отказе их тоже выставляем явно
        private static void SetCollection(bool enabled)
        {
            if (!enabled) CallSdk("setAutoInitEnabled", false);
            CallSdk("setAutoLogAppEventsEnabled", enabled);
            CallSdk("setAdvertiserIDCollectionEnabled", enabled);
        }

        private static void CallSdk(string method, bool value)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var sdk = new AndroidJavaClass("com.facebook.FacebookSdk"))
                    sdk.CallStatic(method, value);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Facebook SDK: " + method + " не выполнен: " + e.Message);
            }
#endif
        }

        // Только для Development-сборки: SDK пишет в logcat, какие события отправил и что ответил сервер
        private static void EnableDebugLog()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var sdk = new AndroidJavaClass("com.facebook.FacebookSdk"))
                using (var behavior = new AndroidJavaClass("com.facebook.LoggingBehavior"))
                {
                    sdk.CallStatic("setIsDebugEnabled", true);
                    foreach (var name in new[] { "APP_EVENTS", "REQUESTS" })
                        using (var value = behavior.GetStatic<AndroidJavaObject>(name))
                            sdk.CallStatic("addLoggingBehavior", value);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Лог Facebook не включился: " + e.Message);
            }
#endif
        }

    private void OnApplicationPause(bool paused)
        {
            // Возврат в игру из фона - тоже активация (только пока есть согласие)
            if (!paused && allowed && FB.IsInitialized) FB.ActivateApp();
        }
    }
}
