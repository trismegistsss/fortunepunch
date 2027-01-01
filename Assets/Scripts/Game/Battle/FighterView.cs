using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Battle
{
    // Один боец: панель сверху и анимированная фигура на арене. Только отрисовка.
    [Serializable]
    public sealed class FighterView
    {
        private const float ClipTime = 0.75f;

        public TMP_Text name;
        public TMP_Text cups;
        public TMP_Text coins;
        public Image icon;
        public RectTransform healthFill;
        public TMP_Text health;
        public RectTransform chargeFill;
        public TMP_Text charges;
        public Image chip;
        public Animator figure;

        private Tween _idle;

        public void Setup(Fighter fighter, int maxCharges)
        {
            name.text = fighter.Name;
            cups.text = fighter.Cups.ToString();
            icon.sprite = fighter.Hero.icon;
            if (fighter.Hero.chip != null) chip.sprite = fighter.Hero.chip.sprite;
            figure.runtimeAnimatorController = fighter.Hero.animator;
            Play("idle", false);
            Show(fighter, maxCharges, true);
        }

        public void Show(Fighter fighter, int maxCharges, bool instant = false)
        {
            coins.text = fighter.Coins.ToString();
            health.text = fighter.Shield > 0 ? $"{fighter.Hp} (+{fighter.Shield})" : fighter.Hp.ToString();
            charges.text = $"{fighter.Charges}/{maxCharges}";
            Fill(healthFill, (float)fighter.Hp / fighter.Stats.hp, instant);
            Fill(chargeFill, (float)fighter.Charges / maxCharges, instant);
        }

        // after: вернуться ли в покой после клипа
        public void Play(string state, bool thenIdle = true)
        {
            _idle?.Kill();
            if (figure.runtimeAnimatorController == null) return;
            figure.Play(state, 0, 0f);
            if (thenIdle) _idle = DOVirtual.DelayedCall(ClipTime, () => figure.Play("idle", 0, 0f)).SetLink(figure.gameObject);
        }

        private static void Fill(RectTransform fill, float value, bool instant)
        {
            var target = new Vector2(Mathf.Clamp01(value), 1f);
            fill.DOKill();
            if (instant) fill.anchorMax = target;
            else fill.DOAnchorMax(target, 0.35f).SetLink(fill.gameObject);
        }
    }
}
