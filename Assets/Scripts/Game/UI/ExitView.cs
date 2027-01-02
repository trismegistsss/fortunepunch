using System;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.UI
{
    // «Выйти из боя?»
    public sealed class ExitView : GameWindow
    {
        [SerializeField] private Button yes;
        [SerializeField] private Button no;

        public event Action Confirmed;
        public event Action Cancelled;

        protected override bool CloseOnBack => false;     // Escape в бою обрабатывает BattleController

        protected override void Awake()
        {
            base.Awake();
            yes.onClick.AddListener(() => Confirmed?.Invoke());
            no.onClick.AddListener(() => Cancelled?.Invoke());
        }
    }
}
