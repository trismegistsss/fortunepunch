using System;
using UnityEngine;

namespace com.Modules.UIModule
{
    /// <summary>
    /// Точки расширения модуля для конкретной игры. Раньше UIManager напрямую вызывал игровой адаптер соотношения сторон;
    /// теперь игра при желании подписывается на событие и подстраивает только что созданное окно до первого кадра.
    /// </summary>
    public static class UIModuleHooks
    {
        /// <summary>Окно или статическая панель создана (сразу после Instantiate, до первого кадра).</summary>
        public static event Action<GameObject> ItemCreated;

        public static void RaiseItemCreated(GameObject item)
        {
            ItemCreated?.Invoke(item);
        }
    }
}
