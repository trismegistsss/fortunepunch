using System;
using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Core
{
    // Замена SignalBus: типизированные сигналы без предварительного объявления.
    public sealed class EventBus : IDisposable
    {
        private readonly Dictionary<Type, Delegate> _handlers = new();

        public IDisposable Subscribe<T>(Action<T> handler)
        {
            _handlers.TryGetValue(typeof(T), out var current);
            _handlers[typeof(T)] = Delegate.Combine(current, handler);
            return new ActionDisposable(() => Unsubscribe(handler));
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            if (!_handlers.TryGetValue(typeof(T), out var current)) return;

            var next = Delegate.Remove(current, handler);
            if (next == null) _handlers.Remove(typeof(T));
            else _handlers[typeof(T)] = next;
        }

        public void Fire<T>(T signal)
        {
            if (!_handlers.TryGetValue(typeof(T), out var current)) return;

            // ошибка одного подписчика не должна отрезать остальных
            foreach (var handler in current.GetInvocationList())
            {
                try { ((Action<T>)handler)(signal); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        public void Dispose() => _handlers.Clear();
    }
}
