using DG.Tweening;
using UnityEngine;

namespace com.Modules.UIModule
{
    public class NoAnimationTransition : TransitionBase
    {
        public override void Init(GameObject content)
        {
            base.Init(content);
            SetScalePosition(Vector3.one, Vector3.zero);
            SetSizeDelta(Vector2.one);
            SetOffset(Vector2.zero, Vector2.zero);
            InsertCGroup(1f);
        }

        public override Tweener DOTransition(UITransitionType trType)
        {
            switch (trType)
            {
                case UITransitionType.Show:
                case UITransitionType.Hide:
                    Content.transform.localPosition = Vector3.zero;
                    return Content.transform.DOLocalMoveY(0, 0).Play();

                default:
                    Debug.LogError($"[NoAnimationTransition] Unexpected transition type: {trType}");
                    return null;
            }
        }
    }
}
