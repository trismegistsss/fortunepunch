using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace com.Modules.UIModule
{
    /// <summary>Модальное окно, которое не является UIViewer'ом и потому не попадает в список ReturnManager'а.</summary>
    public interface IUIModal
    {
        /// <summary>Закрыть по кнопке «назад» (эквивалент нажатия Cancel).</summary>
        void CancelByReturn();
    }

    /// <summary>
    /// Реестр модальных окон вне очереди UIViewer'ов — прежде всего UIDialogBox: он живёт
    /// под UIDialogManager, а не под окном, которое его вызвало.
    ///
    /// Без реестра «назад» уходил в ReturnManager, тот закрывал окно под диалогом, диалог
    /// оставался висеть на экране, а его колбэки потом лезли в уничтоженные компоненты
    /// (MissingReferenceException в UINavigationController).
    ///
    /// Кадровая отметка нужна из-за порядка выполнения: Update ReturnManager'а и Update диалога
    /// не упорядочены между собой, и диалог может успеть закрыться сам (прямой опрос B на
    /// геймпаде) раньше, чем ReturnManager прочитает то же нажатие.
    /// </summary>
    public static class UIModalRegistry
    {
        private static readonly List<IUIModal> Modals = new();
        private static int _consumedFrame = -1;

        public static bool HasModal => Modals.Count > 0;

        /// <summary>
        /// Открылось/закрылось модальное окно (аргумент = HasModal на этот момент). Модалки
        /// (UIDialogBox) не входят в очередь ReturnManager, поэтому мышь слушает их отдельно
        /// здесь, а не через окна UIViewer — см. MouseInputManager.
        /// </summary>
        public static event Action<bool> OnModalStateChanged;

        /// <summary>Нажатие «назад» уже израсходовано модальным окном в этом кадре.</summary>
        public static bool ConsumedBackThisFrame => _consumedFrame == Time.frameCount;

        public static void Register(IUIModal modal)
        {
            if (modal == null || Modals.Contains(modal)) return;
            Modals.Add(modal);
            OnModalStateChanged?.Invoke(HasModal);
        }

        public static void Unregister(IUIModal modal)
        {
            if (modal == null) return;
            if (!Modals.Remove(modal)) return;
            OnModalStateChanged?.Invoke(HasModal);
        }

        /// <summary>Модальное окно закрылось само — «назад» в этом кадре окну под ним не адресован.</summary>
        public static void NotifyClosed() => _consumedFrame = Time.frameCount;

        /// <summary>
        /// Отменить верхнее модальное окно. true — «назад» обработан здесь и дальше идти не должен.
        /// </summary>
        public static bool TryCancelTop()
        {
            while (Modals.Count > 0)
            {
                var top = Modals[^1];
                Modals.RemoveAt(Modals.Count - 1);
                OnModalStateChanged?.Invoke(HasModal);

                // Объект мог быть уничтожен без Unregister — пропускаем и берём следующий.
                if (top == null) continue;
                if (top is Object unityObject && unityObject == null) continue;

                NotifyClosed();
                top.CancelByReturn();
                return true;
            }

            return false;
        }
    }
}
