using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace com.FortunePunch.Leaderboards
{
    // Картинки профилей из стора (аватары игроков). Google Play Games v2 отдаёт ссылку вида content://com.google.android.gms.games...,
    // которую UnityWebRequest (и сам плагин) открыть не может: поэтому у игрока была иконка из банка вместо своей картинки.
    // Такие ссылки грузятся через ImageManager из Google Play Services (JNI), обычные http(s) - через UnityWebRequest.
    // Загруженные картинки кэшируются по ссылке на время запуска.
    public static class StoreImages
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, List<Action<Texture2D>>> loading = new Dictionary<string, List<Action<Texture2D>>>();

        // Картинка из кэша (null - ещё не загружена или её нет)
        public static Texture2D Cached(string url)
        {
            Texture2D t;
            return !string.IsNullOrEmpty(url) && cache.TryGetValue(url, out t) ? t : null;
        }

        // Загрузить картинку; done(null), если ссылки нет или загрузка не удалась. done вызывается в основном потоке Unity.
        public static void Load(string url, Action<Texture2D> done)
        {
            if (string.IsNullOrEmpty(url))
            {
                if (done != null) done(null);
                return;
            }

            Texture2D cached;
            if (cache.TryGetValue(url, out cached))
            {
                if (done != null) done(cached);
                return;
            }

            List<Action<Texture2D>> waiters;
            if (loading.TryGetValue(url, out waiters))
            {
                if (done != null) waiters.Add(done);
                return;
            }

            waiters = new List<Action<Texture2D>>();
            if (done != null) waiters.Add(done);
            loading[url] = waiters;

            Action<Texture2D> finish = tex =>
            {
                if (tex != null)
                    cache[url] = tex;

                List<Action<Texture2D>> list;
                if (!loading.TryGetValue(url, out list))
                    return;

                loading.Remove(url);
                foreach (Action<Texture2D> w in list)
                    w(tex);
            };

            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                Runner.Get().StartCoroutine(loadWeb(url, finish));
            else
                loadNative(url, finish);
        }

        // Загрузить несколько картинок и дождаться всех (но не дольше timeout секунд)
        public static void LoadAll(IEnumerable<string> urls, float timeout, Action done)
        {
            List<string> list = new List<string>();
            foreach (string u in urls)
            {
                if (!string.IsNullOrEmpty(u) && !list.Contains(u))
                    list.Add(u);
            }

            int left = list.Count;
            bool fired = false;
            Action fire = () =>
            {
                if (fired) return;
                fired = true;
                done();
            };

            if (left == 0)
            {
                fire();
                return;
            }

            foreach (string u in list)
            {
                Load(u, _ =>
                {
                    left--;
                    if (left <= 0)
                        fire();
                });
            }

            DG.Tweening.DOVirtual.DelayedCall(timeout, () => fire(), true);
        }

        static IEnumerator loadWeb(string url, Action<Texture2D> finish)
        {
            using (UnityWebRequest www = UnityWebRequestTexture.GetTexture(url))
            {
                yield return www.SendWebRequest();
                finish(www.result == UnityWebRequest.Result.Success ? DownloadHandlerTexture.GetContent(www) : null);
            }
        }

#if UNITY_ANDROID
        // слушатели ImageManager держим, пока не ответили (иначе C#-прокси может собрать сборщик мусора)
        static readonly List<AndroidJavaProxy> listeners = new List<AndroidJavaProxy>();

        // (код компилируется и в редакторе, чтобы ошибки было видно сразу, но работает только на устройстве)
        static void loadNative(string url, Action<Texture2D> finish)
        {
            if (Application.isEditor)
            {
                finish(null);
                return;
            }

            Action<byte[]> deliver = png => UnityEngine.Android.AndroidApplication.InvokeOnUnityMainThread(() =>
            {
                Texture2D tex = null;
                if (png != null)
                {
                    tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!tex.LoadImage(png))
                    {
                        UnityEngine.Object.Destroy(tex);
                        tex = null;
                    }
                }

                if (tex == null)
                    Debug.LogWarning("[StoreImages] Картинка профиля не загрузилась: " + url);

                finish(tex);
            });

            AndroidJavaObject activity = UnityEngine.Android.AndroidApplication.currentActivity;

            // ImageManager работает только из UI-потока Android
            UnityEngine.Android.AndroidApplication.InvokeOnUIThread(() =>
            {
                try
                {
                    AndroidJavaObject uri = new AndroidJavaClass("android.net.Uri").CallStatic<AndroidJavaObject>("parse", url);
                    AndroidJavaObject manager = new AndroidJavaClass("com.google.android.gms.common.images.ImageManager")
                        .CallStatic<AndroidJavaObject>("create", activity);

                    ImageListener listener = null;
                    listener = new ImageListener(png =>
                    {
                        listeners.Remove(listener);
                        deliver(png);
                    });
                    listeners.Add(listener);

                    manager.Call("loadImage", listener, uri);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[StoreImages] ImageManager: " + e.Message);
                    deliver(null);
                }
            });
        }

        // ImageManager.OnImageLoadedListener: onImageLoaded(Uri uri, Drawable drawable, boolean isRequestedDrawable).
        // Drawable рисуем в Bitmap и сжимаем в PNG: так картинку можно передать в Unity байтами.
        sealed class ImageListener : AndroidJavaProxy
        {
            const int FallbackSize = 256;
            readonly Action<byte[]> done;

            public ImageListener(Action<byte[]> done) : base("com.google.android.gms.common.images.ImageManager$OnImageLoadedListener")
            {
                this.done = done;
            }

            public void onImageLoaded(AndroidJavaObject uri, AndroidJavaObject drawable, bool isRequestedDrawable)
            {
                byte[] png = null;

                try
                {
                    if (drawable != null && isRequestedDrawable)
                        png = toPng(drawable);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[StoreImages] Не удалось прочитать картинку: " + e.Message);
                }

                done(png);
            }

            static byte[] toPng(AndroidJavaObject drawable)
            {
                int w = drawable.Call<int>("getIntrinsicWidth");
                int h = drawable.Call<int>("getIntrinsicHeight");
                if (w <= 0 || h <= 0)
                {
                    w = FallbackSize;
                    h = FallbackSize;
                }

                AndroidJavaObject config = new AndroidJavaClass("android.graphics.Bitmap$Config").GetStatic<AndroidJavaObject>("ARGB_8888");
                AndroidJavaObject bitmap = new AndroidJavaClass("android.graphics.Bitmap").CallStatic<AndroidJavaObject>("createBitmap", w, h, config);
                AndroidJavaObject canvas = new AndroidJavaObject("android.graphics.Canvas", bitmap);
                drawable.Call("setBounds", 0, 0, w, h);
                drawable.Call("draw", canvas);

                AndroidJavaObject stream = new AndroidJavaObject("java.io.ByteArrayOutputStream");
                AndroidJavaObject format = new AndroidJavaClass("android.graphics.Bitmap$CompressFormat").GetStatic<AndroidJavaObject>("PNG");
                bitmap.Call<bool>("compress", format, 100, stream);

                sbyte[] data = stream.Call<sbyte[]>("toByteArray");
                if (data == null || data.Length == 0)
                    return null;

                byte[] bytes = new byte[data.Length];
                Buffer.BlockCopy(data, 0, bytes, 0, data.Length);
                return bytes;
            }
        }
#else
        // В редакторе и на других платформах content:// не бывает
        static void loadNative(string url, Action<Texture2D> finish)
        {
            finish(null);
        }
#endif

        // Объект для корутин загрузки по http
        sealed class Runner : MonoBehaviour
        {
            static Runner instance;

            public static Runner Get()
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("StoreImages");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    instance = go.AddComponent<Runner>();
                }

                return instance;
            }
        }
    }
}
