using DG.Tweening;
using UnityEngine;

namespace com.Modules.UIModule
{
    public class PopUpTopToCenterTransition : TransitionBase
    {
        private const float WinOffset = 400f;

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
                    Content.transform.localPosition = new Vector3(pos.x, pos.y + WinOffset, pos.z);
                    return Content.transform.DOLocalMoveY(0, UIConfig.VISUALISATION_TIME).SetEase(Ease.OutBack).Play();

                case UITransitionType.Hide:
                    return Content.transform.DOLocalMoveY(pos.y + WinOffset, UIConfig.VISUALISATION_TIME).SetEase(Ease.InBack).Play();

                default:
                    Debug.LogError($"[PopUpTopToCenterTransition] Unexpected transition type: {trType}");
                    return null;
            }
        }
    }
}
