using System;
using UnityEngine;

namespace com.Modules.UIModule
{
    public class FullScreenPanel : UIViewer
    {
        [Header("Substrate Settings")]
        [SerializeField] public bool _isSubstrate = true;
        [SerializeField] public bool _isAlphaZeroSubstrate = false;
        [SerializeField] public bool _isAlphaFullSubstrate = false;

        public override bool IsUseSubstrate => _isSubstrate;
        public override bool IsAlphaZeroSubstrate => _isAlphaZeroSubstrate;
        public override bool IsAlphaFullSubstrate => _isAlphaFullSubstrate;

        public override UIType UiType => UIType.FullScreenPanel;
        protected override Type TransitionType => typeof(PanelTransition);
    }
}
