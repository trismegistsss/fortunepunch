using DG.Tweening;
using UnityEngine;

namespace com.Modules.UIModule
{
    public class ElementTransition : TransitionBase
    {
        private const float WinOffset = 100f;

        public override void Init(GameObject content)
        {
            base.Init(content);
            SetScalePosition(Vector3.one, Vector3.zero);
            SetSizeDelta(Vector2.one);
            SetOffset(Vector2.zero, Vector2.zero);
            InsertCGroup(StartAlpha);
        }

        public override Tweener DOTransition(UITransitionType trType)
        {
            var pos = Content.transform.localPosition;
            switch (trType)
            {
                case UITransitionType.Show:
                    CGroup.DOFade(1f, UIConfig.VISUALISATION_TIME / 2f).SetEase(Ease.Linear).SetUpdate(true).Play();
                    Content.transform.localPosition = new Vector3(pos.x, pos.y + WinOffset, pos.z);
                    return Content.transform.DOLocalMoveY(0, UIConfig.VISUALISATION_TIME).SetEase(Ease.OutBack).SetUpdate(true).Play();

                case UITransitionType.Hide:
                    CGroup.DOFade(0f, UIConfig.VISUALISATION_TIME / 2f).SetEase(Ease.Linear).SetUpdate(true).Play();
                    return Content.transform.DOLocalMoveY(pos.y + WinOffset, UIConfig.VISUALISATION_TIME).SetEase(Ease.InBack).SetUpdate(true).Play();

                default:
                    Debug.LogError($"[ElementTransition] Unexpected transition type: {trType}");
                    return null;
            }
        }
    }
}
