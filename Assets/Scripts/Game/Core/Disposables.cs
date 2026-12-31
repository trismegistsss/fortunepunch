using System;
using System.Collections.Generic;

namespace com.FortunePunch.Core
{
    public sealed class ActionDisposable : IDisposable
    {
        private Action _action;

        public ActionDisposable(Action action) => _action = action;

        public void Dispose()
        {
            var action = _action;
            _action = null;
            action?.Invoke();
        }
    }

    public sealed class DisposableBag : IDisposable
    {
        private readonly List<IDisposable> _items = new();

        public void Add(IDisposable item) => _items.Add(item);

        public void Dispose()
        {
            for (var i = _items.Count - 1; i >= 0; i--) _items[i].Dispose();
            _items.Clear();
        }
    }

    public static class DisposableExtensions
    {
        public static T AddTo<T>(this T disposable, DisposableBag bag) where T : IDisposable
        {
            bag.Add(disposable);
            return disposable;
        }
    }
}
