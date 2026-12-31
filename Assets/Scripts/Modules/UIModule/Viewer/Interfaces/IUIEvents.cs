using System;

namespace com.Modules.UIModule
{
    public interface IUIEvents
    {
        event Action OnInitializeCompleteEvent;
        event Action OnShowCompleteEvent;
        event Action OnHideStartEvent;
        event Action OnHideCompleteEvent;
        event Action<bool> OnFocusEvent;
    }
}
