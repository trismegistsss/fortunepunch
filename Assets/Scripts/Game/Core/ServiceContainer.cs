using System;
using System.Collections.Generic;

namespace com.FortunePunch.Core
{
    public interface IInitializable { void Initialize(); }
    public interface ITickable { void Tick(); }

    // Простая замена DI-контейнера: сервисы регистрируются явно, зависимости передаются через конструкторы.
    // Порядок регистрации задаёт порядок Initialize и Tick; Dispose идёт в обратном порядке.
    public sealed class ServiceContainer : IDisposable
    {
        private readonly ServiceContainer _parent;
        private readonly Dictionary<Type, object> _services = new();
        private readonly List<object> _order = new();
        private readonly List<ITickable> _tickables = new();
        private bool _initialized;

        public ServiceContainer(ServiceContainer parent = null) => _parent = parent;

        public T Register<T>(T instance) where T : class
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            _services.Add(typeof(T), instance);
            _order.Add(instance);
            if (instance is ITickable tickable) _tickables.Add(tickable);
            if (_initialized && instance is IInitializable init) init.Initialize();
            return instance;
        }

        public bool TryResolve<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out var found))
            {
                service = (T)found;
                return true;
            }

            if (_parent != null) return _parent.TryResolve(out service);
            service = null;
            return false;
        }

        public T Resolve<T>() where T : class =>
            TryResolve<T>(out var service)
                ? service
                : throw new InvalidOperationException($"Сервис {typeof(T).Name} не зарегистрирован");

        public void Initialize()
        {
            if (_initialized) return;
            // индексный цикл: сервис может зарегистрировать следующий во время своей инициализации
            for (var i = 0; i < _order.Count; i++)
                if (_order[i] is IInitializable init) init.Initialize();
            _initialized = true;
        }

        public void Tick()
        {
            for (var i = 0; i < _tickables.Count; i++) _tickables[i].Tick();
        }

        public void Dispose()
        {
            for (var i = _order.Count - 1; i >= 0; i--)
                if (_order[i] is IDisposable disposable) disposable.Dispose();

            _order.Clear();
            _services.Clear();
            _tickables.Clear();
            _initialized = false;
        }
    }
}
