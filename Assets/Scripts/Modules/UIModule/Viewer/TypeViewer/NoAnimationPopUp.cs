using System;
using UnityEngine;

namespace com.Modules.UIModule
{
    public class NoAnimationPopUp : UIViewer
    {
        [Header("Substrate Settings")]
        [SerializeField] public bool _isSubstrate = false;
        [SerializeField] public bool _isAlphaZeroSubstrate = false;
        [SerializeField] public bool _isAlphaFullSubstrate = false;
        [SerializeField] public bool _isXButton = false;

        public override bool IsUseSubstrate => _isSubstrate;
        public override bool IsAlphaZeroSubstrate => _isAlphaZeroSubstrate;
        public override bool IsAlphaFullSubstrate => _isAlphaFullSubstrate;
        public override bool IsUseXButton => _isXButton;

        public override UIType UiType => UIType.NoAnimationPopUp;
        protected override Type TransitionType => typeof(NoAnimationTransition);
    }
}
