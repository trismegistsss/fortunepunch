using System;
using System.Collections.Generic;

namespace com.FortunePunch.Core
{
    public interface IReadOnlyReactiveProperty<T>
    {
        T Value { get; }
        IDisposable Subscribe(Action<T> handler);
    }

    // Замена ReactiveProperty из UniRx: подписчик сразу получает текущее значение, затем только изменения.
    public sealed class ReactiveProperty<T> : IReadOnlyReactiveProperty<T>
    {
        private T _value;
        private event Action<T> Changed;

        public ReactiveProperty(T initial = default) => _value = initial;

        public T Value
        {
            get => _value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(_value, value)) return;
                _value = value;
                Changed?.Invoke(value);
            }
        }

        public IDisposable Subscribe(Action<T> handler)
        {
            Changed += handler;
            handler(_value);
            return new ActionDisposable(() => Changed -= handler);
        }
    }
}
