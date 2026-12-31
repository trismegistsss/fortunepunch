using com.Modules.AtlasModules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace com.Modules.UIModule.Navigation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class NavigableMenuButton : NavigableButton
    {
        [Header("Visuals")]
        [SerializeField] private UIAtlasSprite _background;
        [SerializeField] private string _backgroundDefault;
        [SerializeField] private string _backgroundSelected;
        [SerializeField] private UIAtlasSprite _selectedBorder;
        [SerializeField] private float _borderAnimDuration = 0.12f;

        private Tween _borderTween;

        protected override void Awake()
        {
            base.Awake();

            if (_background != null)
                _background.SetSprite(_backgroundDefault);

            if (_selectedBorder != null)
            {
                var color = _selectedBorder.GetImage.color;
                _selectedBorder.SetColor(new Color(color.r, color.g, color.b, 0f));
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _borderTween?.Kill();
        }

        public override void Focus()
        {
            base.Focus();

            if (_background != null)
                _background.SetSprite(_backgroundSelected);

            if (_selectedBorder != null)
            {
                _borderTween?.Kill();
                _borderTween = _selectedBorder.GetImage.DOFade(1f, _borderAnimDuration).SetUpdate(true);
            }
        }

        public override void Unfocus()
        {
            base.Unfocus();

            if (_background != null)
                _background.SetSprite(_backgroundDefault);

            if (_selectedBorder != null)
            {
                _borderTween?.Kill();
                _borderTween = _selectedBorder.GetImage.DOFade(0f, _borderAnimDuration).SetUpdate(true);
            }
        }
    }
}
