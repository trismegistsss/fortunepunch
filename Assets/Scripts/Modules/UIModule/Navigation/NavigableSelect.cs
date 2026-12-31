using UnityEngine;

namespace com.Modules.UIModule.Navigation
{
    /// <summary>
    /// Маркер элемента, который должен быть в фокусе по умолчанию при открытии окна
    /// (или при переключении на его таб). Вешается рядом с NavigableButton.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavigableButton))]
    public class NavigableSelect : MonoBehaviour
    {
    }
}
