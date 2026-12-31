using System;
using UnityEngine;

namespace com.Modules.UIModule
{
    public class BasePopUp : UIViewer
    {
        [Header("Substrate Settings")]
        [SerializeField] public bool _isSubstrate = true;
        [SerializeField] public bool _isAlphaZeroSubstrate = false;
        [SerializeField] public bool _isAlphaFullSubstrate = false;
        [SerializeField] public bool _isXButton = false;

        public override bool IsUseSubstrate => _isSubstrate;
        public override bool IsAlphaZeroSubstrate => _isAlphaZeroSubstrate;
        public override bool IsAlphaFullSubstrate => _isAlphaFullSubstrate;
        public override bool IsUseXButton => _isXButton;

        public override UIType UiType => UIType.BasePopUp;
        protected override Type TransitionType => typeof(PopUpTransition);
    }
}
