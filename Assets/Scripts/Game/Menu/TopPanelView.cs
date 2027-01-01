using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Верхняя панель: уровень и опыт игрока, энергия с таймером и монеты. Только отрисовка.
    public sealed class TopPanelView : MonoBehaviour
    {
        [SerializeField] private TMP_Text level;
        [SerializeField] private RectTransform experienceFill;
        [SerializeField] private TMP_Text coins;
        [SerializeField] private Image[] energySegments;     // слева направо, тип Filled
        [SerializeField] private TMP_Text energyTimer;

        public void ShowLevel(int value, float progress)
        {
            level.text = value.ToString();
            experienceFill.anchorMax = new Vector2(Mathf.Clamp01(progress), experienceFill.anchorMax.y);
        }

        public void ShowCoins(int value) => coins.text = value.ToString();

        // весь запас делится на сегменты, неполный сегмент закрашивается частично
        public void ShowEnergy(int energy, int max)
        {
            var filled = (float)energy * energySegments.Length / max;
            for (var i = 0; i < energySegments.Length; i++)
                energySegments[i].fillAmount = Mathf.Clamp01(filled - i);
        }

        // энергии не хватает: деления вздрагивают
        public void ShakeEnergy()
        {
            var bar = energySegments[0].transform.parent.parent.parent;
            bar.DOKill(true);
            bar.DOPunchScale(Vector3.one * 0.08f, 0.35f, 8).SetLink(bar.gameObject);
        }

        // ноль - запас полон, таймер не нужен
        public void ShowTimer(TimeSpan left)
        {
            var seconds = (int)Math.Ceiling(left.TotalSeconds);
            energyTimer.text = seconds > 0 ? $"{seconds / 60}:{seconds % 60:00}" : string.Empty;
        }
    }
}
