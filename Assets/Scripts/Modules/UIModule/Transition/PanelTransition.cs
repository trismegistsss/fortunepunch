using DG.Tweening;
using UnityEngine;

namespace com.Modules.UIModule
{
    public class PanelTransition : TransitionBase
    {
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
            switch (trType)
            {
                case UITransitionType.Show:
                    return CGroup.DOFade(1f, UIConfig.VISUALISATION_TIME).SetEase(Ease.Linear).SetUpdate(true).Play();

                case UITransitionType.Hide:
                    return CGroup.DOFade(0f, UIConfig.VISUALISATION_TIME).SetEase(Ease.Linear).SetUpdate(true).Play();

                default:
                    Debug.LogError($"[PanelTransition] Unexpected transition type: {trType}");
                    return null;
            }
        }
    }
}
