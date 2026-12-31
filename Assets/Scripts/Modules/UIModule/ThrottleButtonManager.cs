using System.Collections.Generic;
using UnityEngine;

namespace com.Modules.UIModule
{
    /// <summary>Защита от двойного клика: ключ — вызывающий объект, а не общий на все кнопки флаг.</summary>
    public static class ThrottleButtonManager
    {
        public static float ThrottleDelay = 0.5f;

        // unscaledTime, а не Time.time: защита от даблклика обязана работать и на паузе
        // (timeScale == 0), где как раз чаще всего закрывают попапы кликом.
        private static readonly Dictionary<object, float> _busyUntil = new Dictionary<object, float>();

        public static bool IsBusyFor(object key) =>
            key != null && _busyUntil.TryGetValue(key, out var until) && Time.unscaledTime < until;

        public static void SetBusy(object key)
        {
            if (key == null) return;
            PruneExpired();
            _busyUntil[key] = Time.unscaledTime + ThrottleDelay;
        }

        private static readonly List<object> _expired = new List<object>();

        // Ключи — кнопки/окна, в т.ч. уничтоженные перезагрузкой сцены: без чистки словарь держал бы их вечно.
        private static void PruneExpired()
        {
            float now = Time.unscaledTime;
            foreach (var pair in _busyUntil)
                if (now >= pair.Value) _expired.Add(pair.Key);

            foreach (var key in _expired)
                _busyUntil.Remove(key);

            _expired.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _busyUntil.Clear();
    }
}
