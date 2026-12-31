using DG.Tweening;
using UnityEngine;

namespace com.Modules.UIModule
{
    public abstract class TransitionBase : MonoBehaviour
    {
        public float StartAlpha = 0;

        protected CanvasGroup CGroup;
        protected GameObject Content;
        protected RectTransform RectTransform;

        public abstract Tweener DOTransition(UITransitionType transitType);

        public virtual void Init(GameObject content)
        {
            Content = content;
            RectTransform = Content.GetComponent<RectTransform>();
        }

        protected void InsertCGroup(float alpha)
        {
            CGroup = Content.GetComponent<CanvasGroup>();
            if (CGroup == null)
            {
                CGroup = Content.AddComponent<CanvasGroup>();
                CGroup.alpha = alpha;
            }
        }

        protected void SetScalePosition(Vector3 localScale, Vector3 localPosition)
        {
            RectTransform.localScale = localScale;
            RectTransform.localPosition = localPosition;
        }

        protected void SetOffset(Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform.offsetMin = offsetMin;
            RectTransform.offsetMax = offsetMax;
        }

        protected void SetSizeDelta(Vector2 sizeDelta)
        {
            RectTransform.sizeDelta = sizeDelta;
        }

        protected void SetPivot(Vector2 pivot)
        {
            RectTransform.pivot = pivot;
        }

        protected void SetLocalPos(Vector3 localPos)
        {
            RectTransform.localPosition = localPos;
        }

        protected Rect GetRectWindow() => RectTransform.rect;
    }
}
