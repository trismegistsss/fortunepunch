using UnityEngine;

namespace com.FortunePunch.Core
{
    // Базовый контроллер сцены. Зависимости получает вызовом Construct из инсталлера.
    public abstract class BaseSceneController : MonoBehaviour
    {
        protected ServiceContainer Services { get; private set; }
        protected EventBus Bus { get; private set; }
        protected DisposableBag Disposables { get; } = new();

        public void Construct(ServiceContainer services)
        {
            Services = services;
            Bus = services.Resolve<EventBus>();
            Subscribe();
        }

        protected virtual void Awake()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = 120;
        }

        protected virtual void Subscribe() { }

        protected virtual void OnDestroy() => Disposables.Dispose();
    }
}
