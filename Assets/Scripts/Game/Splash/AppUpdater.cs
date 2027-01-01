using System.Collections;

namespace com.FortunePunch.Splash
{
    // Проверка новой версии в Google Play до начала игры (вызывает SplashController). Если в магазине версия новее,
    // запускается сценарий Google Play In-App Updates "immediate": полноэкранное окно скачивает и устанавливает обновление,
    // после чего Play сам перезапускает приложение - игра начинается уже из новой версии. Если игрок отказался,
    // игра запускается как есть. Во всех остальных случаях (нет Google Play, приложение установлено не из магазина, нет сети,
    // ошибка, нет ответа вовремя) игра тоже запускается как обычно. Только Android; в редакторе и на других платформах
    // ничего не происходит.
    public static class AppUpdater
    {
        // Корутина: возвращается, когда можно начинать игру. Если обновление ставится, не возвращается (приложение перезапустится).
        public static IEnumerator CheckAndUpdate()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return PlayInAppUpdate.Run();
#else
            return nothing();
#endif
        }

#if !(UNITY_ANDROID && !UNITY_EDITOR)
        static IEnumerator nothing()
        {
            yield break;
        }
#endif
    }
}
