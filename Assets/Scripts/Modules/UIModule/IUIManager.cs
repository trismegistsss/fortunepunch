using System;
using UnityEngine;

namespace com.Modules.UIModule
{
    public interface IUIManager
    {
        IUIViewer[] GetViewers { get; }
        bool IsInitManager { get; }

        IUIViewer AddItem<T>(T prefab, object[] prms = null, Action[] actions = null) where T : UIViewer;
        void AddItem(UIQueueContent content);

        void DestroyItem(IUIViewer item = null, bool quick = false, bool onHideComplete = true);
        void DestroyItems();
        void DestroyAllItems();

        void ShowSceneSubstrate(bool show = true, Action onComplete = null);

        /// <summary>Вспышка цветом на сценовой подложке — молния сценария. См. UISubstrate.Flash.</summary>
        void FlashSceneSubstrate(Color color, float duration, int flashes = 3, float peakAlpha = 1f,
            Action onComplete = null);
    }
}
