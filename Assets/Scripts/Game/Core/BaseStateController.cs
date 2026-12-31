using System;

namespace com.FortunePunch.Core
{
    public abstract class BaseStateController : IInitializable, ITickable, IDisposable
    {
        protected readonly EventBus Bus;
        protected DisposableBag Disposables { get; } = new();

        protected BaseStateController(EventBus bus) => Bus = bus;

        public virtual void Initialize() { }
        public virtual void Tick() { }
        public virtual void Dispose() => Disposables.Dispose();
    }
}
