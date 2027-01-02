using System;
using com.Modules.UIModule;

namespace com.FortunePunch.UI
{
    // Одно окно игры для контроллера: префаб, открытый сейчас экземпляр и подписка на него.
    public sealed class Window<T> where T : GameWindow
    {
        private readonly T _prefab;
        private readonly Action<T> _bind;
        private readonly Action _closed;

        public Window(T prefab, Action<T> bind = null, Action closed = null)
        {
            _prefab = prefab;
            _bind = bind;
            _closed = closed;
        }

        // null, пока окно закрыто (или уже уезжает)
        public T View { get; private set; }
        public bool IsOpen => View != null;

        public T Open()
        {
            if (View != null) return View;

            var view = (T)UIManager.Instance.AddItem(_prefab);
            _bind?.Invoke(view);
            view.OnHideStartEvent += () =>
            {
                View = null;
                _closed?.Invoke();
            };
            View = view;
            view.Show();
            return view;
        }

        public void Close()
        {
            if (View != null) UIManager.Instance.DestroyItem(View);
        }
    }
}
