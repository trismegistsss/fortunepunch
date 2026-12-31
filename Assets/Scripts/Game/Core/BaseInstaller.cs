using System;
using UnityEngine;

namespace com.FortunePunch.Core
{
    // Точка сборки вместо MonoInstaller. Порядок виртуальных методов = порядок инициализации сервисов.
    public abstract class BaseInstaller : MonoBehaviour
    {
        private DateTime _pausedAt;
        private DateTime _defocusedAt;

        public ServiceContainer Container { get; private set; }
        protected EventBus Bus { get; private set; }

        // переопределить в сценовом инсталлере, чтобы видеть сервисы приложения
        protected virtual ServiceContainer ParentContainer => null;

        protected virtual void Awake()
        {
            Container = new ServiceContainer(ParentContainer);
            Install();
            Container.Initialize();
        }

        protected virtual void Start() => Bus.Fire(new AppStartedSignal());

        protected virtual void Update() => Container.Tick();

        protected virtual void OnDestroy() => Container?.Dispose();

        protected virtual void Install()
        {
            SetSignals();
            SetModels();
            SetManagers();
            SetHelpers();
            SetState();
            SetControllers();
        }

        protected virtual void SetSignals() =>
            Bus = ParentContainer != null && ParentContainer.TryResolve<EventBus>(out var bus)
                ? bus
                : Container.Register(new EventBus());

        protected virtual void SetModels() { }
        protected virtual void SetManagers() { }
        protected virtual void SetHelpers() { }
        protected virtual void SetState() { }
        protected virtual void SetControllers() { }

        protected virtual void OnApplicationPause(bool pause)
        {
            if (pause) _pausedAt = DateTime.UtcNow;
            var duration = !pause && _pausedAt != default ? DateTime.UtcNow - _pausedAt : TimeSpan.Zero;
            Bus?.Fire(new AppPausedSignal { Pause = pause, PauseDuration = duration });
        }

        protected virtual void OnApplicationFocus(bool focus)
        {
            if (!focus) _defocusedAt = DateTime.UtcNow;
            var duration = focus && _defocusedAt != default ? DateTime.UtcNow - _defocusedAt : TimeSpan.Zero;
            Bus?.Fire(new AppFocusedSignal { Focus = focus, DefocusDuration = duration });
        }

        protected virtual void OnApplicationQuit() => Bus?.Fire(new AppQuitSignal());
    }
}
