using System;

namespace com.Modules.UIModule
{
    public class BaseElement : UIViewer
    {
        public override UIType UiType => UIType.BaseElement;
        protected override Type TransitionType => typeof(ElementTransition);
    }
}
