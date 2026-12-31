using UnityEngine;

namespace com.Modules.UIModule
{
    public interface IUIViewer : IUIEvents
    {
        int ViewId { get; }
        int SortOrder { get; }
        Transform GetContent { get; }
        GameObject GetGameObject { get; }
        UIType UiType { get; }
        UIPositionType UIPositionType { get; }
        bool IsUndestroy { get; }
        void Show();
        void Destroy(bool quick = false, bool onHideComplete = true);
    }
}
