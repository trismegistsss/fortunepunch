using UnityEngine;

namespace com.Modules.UIModule
{
    public abstract class StaticUIPanel : MonoBehaviour
    {
        public Camera GetUICamera => GetComponent<Canvas>().worldCamera;
        public virtual Transform MoneyTarget { get; }
        public virtual Transform StarsTarget { get; }
        public virtual Transform MicTarget { get; }
    }
}
