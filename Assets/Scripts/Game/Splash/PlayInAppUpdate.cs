#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace com.FortunePunch.Splash
{
    // Google Play In-App Updates через JNI: AppUpdateManagerFactory.create(activity).getAppUpdateInfo(), затем, если есть
    // обновление, startUpdateFlow(info, activity, AppUpdateOptions.defaultOptions(IMMEDIATE)). Библиотека
    // com.google.android.play:app-update (Plugins/Android/mainTemplate.gradle, правила R8 в proguard-user.txt).
    // Task отвечает в Java-потоке, поэтому результаты только складываются в поля, а читает их корутина.
    internal static class PlayInAppUpdate
    {
        private const int Immediate = 1;          // AppUpdateType.IMMEDIATE
        private const int UpdateAvailable = 2;    // UpdateAvailability.UPDATE_AVAILABLE
        private const int InProgress = 3;         // UpdateAvailability.DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS: сценарий продолжается
        private const int ResultCanceled = 0;     // Activity.RESULT_CANCELED
        private const int ResultFailed = 1;       // ActivityResult.RESULT_IN_APP_UPDATE_FAILED
        private const float CheckTimeout = 8f;    // Google Play не ответил: начинаем игру
        private const float AfterOkWait = 10f;    // обычно Play перезапускает приложение раньше

        private sealed class Check
        {
            public volatile bool Done;
            public volatile bool Needed;
            public AndroidJavaObject Info;
        }

        private sealed class Flow
        {
            public volatile bool Done;
            public volatile int Result = ResultFailed;
        }

        public static IEnumerator Run()
        {
            AndroidJavaObject activity = null;
            AndroidJavaObject manager = null;
            var check = new Check();

            if (!RequestInfo(check, ref activity, ref manager))
            {
                yield break;
            }

            float waited = 0f;
            while (!check.Done && waited < CheckTimeout)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!check.Done)
            {
                Debug.LogWarning("[Update] Google Play did not answer in time, starting the game.");
                yield break;
            }

            if (!check.Needed)
            {
                yield break;
            }

            Debug.Log("[Update] A newer version is on Google Play: starting the update.");
            var flow = new Flow();
            if (!StartFlow(manager, activity, check.Info, flow))
            {
                yield break;
            }

            while (!flow.Done)
            {
                yield return null;
            }

            if (flow.Result == ResultCanceled)
            {
                // Игрок отказался: игра запускается как есть.
                Debug.Log("[Update] The update was declined, starting the game.");
                yield break;
            }

            if (flow.Result == -1) // RESULT_OK: Google Play ставит обновление и перезапускает приложение
            {
                float wait = 0f;
                while (wait < AfterOkWait)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            else
            {
                Debug.LogWarning("[Update] The update failed (" + flow.Result + "), starting the game.");
            }
        }

        private static bool RequestInfo(Check check, ref AndroidJavaObject activity, ref AndroidJavaObject manager)
        {
            try
            {
                activity = UnityEngine.Android.AndroidApplication.currentActivity;
                manager = new AndroidJavaClass("com.google.android.play.core.appupdate.AppUpdateManagerFactory")
                    .CallStatic<AndroidJavaObject>("create", activity);

                AndroidJavaObject request = manager.Call<AndroidJavaObject>("getAppUpdateInfo");
                request.Call<AndroidJavaObject>("addOnCompleteListener", new TaskListener(task =>
                {
                    try
                    {
                        if (task.Call<bool>("isSuccessful"))
                        {
                            AndroidJavaObject info = task.Call<AndroidJavaObject>("getResult");
                            int availability = info.Call<int>("updateAvailability");
                            check.Needed = (availability == UpdateAvailable || availability == InProgress) &&
                                           info.Call<bool>("isUpdateTypeAllowed", Immediate);
                            check.Info = info;
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[Update] The update check failed: " + e.Message);
                    }

                    check.Done = true;
                }));
                return true;
            }
            catch (Exception e)
            {
                // Нет библиотеки или Google Play.
                Debug.LogWarning("[Update] The update check is not available: " + e.Message);
                return false;
            }
        }

        private static bool StartFlow(AndroidJavaObject manager, AndroidJavaObject activity, AndroidJavaObject info, Flow flow)
        {
            try
            {
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        AndroidJavaObject options = new AndroidJavaClass("com.google.android.play.core.appupdate.AppUpdateOptions")
                            .CallStatic<AndroidJavaObject>("defaultOptions", Immediate);
                        AndroidJavaObject result = manager.Call<AndroidJavaObject>("startUpdateFlow", info, activity, options);
                        result.Call<AndroidJavaObject>("addOnCompleteListener", new TaskListener(task =>
                        {
                            try
                            {
                                flow.Result = task.Call<bool>("isSuccessful")
                                    ? task.Call<AndroidJavaObject>("getResult").Call<int>("intValue")
                                    : ResultFailed;
                            }
                            catch (Exception e)
                            {
                                Debug.LogWarning("[Update] The update result is unknown: " + e.Message);
                                flow.Result = ResultFailed;
                            }

                            flow.Done = true;
                        }));
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[Update] The update could not be started: " + e.Message);
                        flow.Result = ResultFailed;
                        flow.Done = true;
                    }
                }));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Update] The update could not be started: " + e.Message);
                return false;
            }
        }

        // com.google.android.gms.tasks.OnCompleteListener
        private sealed class TaskListener : AndroidJavaProxy
        {
            private readonly Action<AndroidJavaObject> _done;

            public TaskListener(Action<AndroidJavaObject> done) : base("com.google.android.gms.tasks.OnCompleteListener")
            {
                _done = done;
            }

            // Имя и сигнатура как в Java-интерфейсе: onComplete(Task task).
            public void onComplete(AndroidJavaObject task) => _done(task);
        }
    }

}
#endif
