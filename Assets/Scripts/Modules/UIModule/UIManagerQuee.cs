using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace com.Modules.UIModule
{
    public class UIQueueContent
    {
        public UIViewer UIViewer;
        public object[] Parameters;
        public Action[] Actions;
    }

    public class UIManagerQueue : MonoBehaviour
    {
        private static UIManagerQueue _instance;

        /// <summary>True once the queue exists. Use it where creating the queue would be wrong (scene teardown).</summary>
        public static bool HasInstance => _instance != null;
        public static UIManagerQueue Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("UIManagerQueue", typeof(UIManagerQueue));
                    _instance = go.GetComponent<UIManagerQueue>();
                }
                return _instance;
            }
        }

        private readonly List<UIQueueContent> _queue = new List<UIQueueContent>();
        private bool _isShowing;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _isShowing = false;
        }

        private void OnDestroy()
        {
            foreach (var item in _queue)
                if (item.UIViewer != null)
                    Destroy(item.UIViewer.gameObject);
            _queue.Clear();
        }

        private void Update()
        {
            if (_queue.Count == 0 || _isShowing || !UIManager.Instance.IsInitManager) return;

            var content = _queue[0];
            // UIViewer мог быть уничтожен снаружи (выгрузка сцены) до того, как очередь до него
            // дошла — Unity-null здесь, а не C#-null. Без проверки очередь навсегда застряла бы
            // на _isShowing = true после падения в AddItem.
            if (content.UIViewer == null)
            {
                _queue.RemoveAt(0);
                return;
            }

            _isShowing = true;
            UIManager.Instance.AddItem(content);
        }

        public virtual IUIViewer AddItemToQueue<T>(T prefab, object[] prms = null, Action[] actions = null) where T : UIViewer
        {
            if (prefab == null) { Debug.LogError("[UIManagerQueue] AddItemToQueue: prefab is null."); return null; }

            UIViewer uiViewer = Instantiate(prefab);
            uiViewer.gameObject.SetActive(false);

            _queue.Add(new UIQueueContent
            {
                UIViewer = uiViewer,
                Parameters = prms,
                Actions = actions
            });

            return uiViewer;
        }

        public virtual void DestroyView(UIViewer view)
        {
            var entry = _queue.FirstOrDefault(e => e.UIViewer.ViewId == view.ViewId);
            if (entry == null) return;

            _queue.Remove(entry);
            _isShowing = false;
        }
    }
}
