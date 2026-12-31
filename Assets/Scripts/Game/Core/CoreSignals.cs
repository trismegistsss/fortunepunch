using System;

namespace com.FortunePunch.Core
{
    public struct AppStartedSignal { }

    public struct AppPausedSignal
    {
        public bool Pause;
        public TimeSpan PauseDuration;
    }

    public struct AppFocusedSignal
    {
        public bool Focus;
        public TimeSpan DefocusDuration;
    }

    public struct InternetConnectionSignal
    {
        public bool IsConnected;
    }

    public struct AppQuitSignal { }
}
