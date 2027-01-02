using com.Modules.UIModule;
using DG.Tweening;

namespace com.FortunePunch.UI
{
    // Для окон, которые анимируют себя сами: раскладку не трогает, твина не даёт.
    public sealed class KeepTransition : TransitionBase
    {
        public override Tweener DOTransition(UITransitionType transitType) => null;
    }
}
