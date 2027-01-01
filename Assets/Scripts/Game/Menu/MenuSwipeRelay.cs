using UnityEngine;
using UnityEngine.EventSystems;

namespace com.FortunePunch.MainMenu
{
    // Передаёт перетаскивание со списка в главное меню (список сам листается только по вертикали).
    public sealed class MenuSwipeRelay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public MainMenuController Menu { get; set; }

        public void OnBeginDrag(PointerEventData data) => Menu.OnBeginDrag(data);
        public void OnDrag(PointerEventData data) => Menu.OnDrag(data);
        public void OnEndDrag(PointerEventData data) => Menu.OnEndDrag(data);
    }
}
