using System;
using com.Modules.UIModule;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.UI
{
    // Общая база окон игры: открываются и закрываются через UIManager, затемнение + выезд окна,
    // элементы из списка appear выпрыгивают по очереди, кнопки пружинят при нажатии.
    // Префаб: корень (Canvas, GraphicRaycaster, окно) -> Content -> Dim + Window.
    public class GameWindow : BasePopUp
    {
        private const float AppearDelay = 0.3f;
        private const float AppearStep = 0.06f;

        [SerializeField] private RectTransform[] appear;

        protected override Type TransitionType => typeof(PopUpDimThenWindowTransition);

        // закрывается ли окно кнопкой «назад»
        protected virtual bool CloseOnBack => true;
        public override bool IsCloseByReturn => CloseOnBack;

        protected virtual bool PunchButtons => true;

        protected virtual void Awake()
        {
            if (!PunchButtons) return;
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                var target = button.transform;
                button.onClick.AddListener(() => Punch(target));
            }
        }

        public override void Show()
        {
            base.Show();
            if (appear == null) return;
            for (var i = 0; i < appear.Length; i++)
            {
                var item = appear[i];
                var scale = item.localScale;
                item.localScale = Vector3.zero;
                item.DOScale(scale, 0.3f).SetEase(Ease.OutBack).SetDelay(AppearDelay + i * AppearStep)
                    .SetUpdate(true).SetLink(item.gameObject);
            }
        }

        private static void Punch(Transform target)
        {
            target.DOKill(true);
            target.DOPunchScale(Vector3.one * 0.08f, 0.22f, 6, 0.5f).SetUpdate(true).SetLink(target.gameObject);
        }
    }
}
