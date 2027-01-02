using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.UI
{
    public struct BonusDayData
    {
        public Sprite Icon;
        public string Amount;
    }

    // Окно «ежедневный бонус» по макету DailyBonusPopup: шесть клеток и крупный седьмой день.
    public sealed class DailyBonusView : GameWindow
    {
        [Serializable]
        public sealed class Day
        {
            public GameObject claimedBack, defaultBack, selectedBack;
            public GameObject tag, tagSelected;
            public TMP_Text title;
            public Image reward;
            public TMP_Text amount;
            public GameObject status, check, locked;
        }

        [SerializeField] private Button close;
        [SerializeField] private Day[] days;
        [SerializeField] private Image[] finalRewards;          // седьмой день: от одного до трёх призов
        [SerializeField] private TMP_Text[] finalAmounts;
        [SerializeField] private RectTransform[] finalDividers;
        [SerializeField] private float finalCenter = 130f;      // середина места справа от сундука
        [SerializeField] private float finalStep = 190f;
        [SerializeField] private TMP_Text today;
        [SerializeField] private Button claim;
        [SerializeField] private TMP_Text claimLabel;
        [SerializeField] private TMP_Text timer;

        public event Action CloseClicked;
        public event Action ClaimClicked;

        protected override void Awake()
        {
            base.Awake();
            close.onClick.AddListener(() => CloseClicked?.Invoke());
            claim.onClick.AddListener(() => ClaimClicked?.Invoke());
        }

        // current - день, который забирают сейчас (или только что забрали)
        public void Present(BonusDayData[][] data, int current, bool canClaim, string todayText)
        {
            for (var i = 0; i < days.Length; i++)
            {
                var day = days[i];
                var done = i < current || i == current && !canClaim;
                var selected = i == current && canClaim;
                day.claimedBack.SetActive(done);
                day.selectedBack.SetActive(selected);
                day.defaultBack.SetActive(!done && !selected);
                day.tag.SetActive(!selected);
                day.tagSelected.SetActive(selected);
                day.title.text = $"ДЕНЬ {i + 1}";
                day.reward.sprite = data[i][0].Icon;
                day.reward.preserveAspect = true;
                day.amount.text = data[i][0].Amount;
                day.amount.enabled = !done;     // на полученной клетке вместо числа надпись
                day.status.SetActive(done);
                day.check.SetActive(done);
                day.locked.SetActive(i > current);
            }

            var taken = current == days.Length && !canClaim;
            ShowFinal(data[days.Length], taken);
            today.text = todayText;
            claim.interactable = canClaim;
            claimLabel.text = canClaim ? "ЗАБРАТЬ" : "ПОЛУЧЕНО";

            if (current < days.Length) Pulse(days[current].reward.transform, canClaim);
            else
                for (var i = 0; i < data[days.Length].Length && i < finalRewards.Length; i++)
                    Pulse(finalRewards[i].transform, canClaim);
        }

        // призы седьмого дня стоят по центру, сколько бы их ни было
        private void ShowFinal(BonusDayData[] prizes, bool taken)
        {
            var count = Mathf.Min(prizes.Length, finalRewards.Length);
            for (var i = 0; i < finalRewards.Length; i++)
            {
                var shown = i < count;
                finalRewards[i].gameObject.SetActive(shown);
                finalAmounts[i].gameObject.SetActive(shown);
                if (!shown) continue;

                var x = finalCenter + (i - (count - 1) / 2f) * finalStep;
                Place(finalRewards[i].rectTransform, x);
                Place(finalAmounts[i].rectTransform, x);
                finalRewards[i].sprite = prizes[i].Icon;
                finalRewards[i].preserveAspect = true;
                finalAmounts[i].text = taken ? "ПОЛУЧЕНО" : prizes[i].Amount;
            }

            for (var i = 0; i < finalDividers.Length; i++)
            {
                finalDividers[i].gameObject.SetActive(i < count - 1);
                Place(finalDividers[i], finalCenter + (i - (count - 2) / 2f) * finalStep);
            }
        }

        private static void Place(RectTransform target, float x) =>
            target.anchoredPosition = new Vector2(x, target.anchoredPosition.y);

        private static void Pulse(Transform target, bool waiting)
        {
            target.DOKill();
            target.localScale = Vector3.one;
            if (waiting)
                target.DOScale(1.14f, 0.5f).SetEase(Ease.InOutSine).SetDelay(0.9f)
                    .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(target.gameObject);
            else
                target.DOPunchScale(Vector3.one * 0.5f, 0.6f, 6).SetUpdate(true).SetLink(target.gameObject);
        }

        public void ShowTimer(string text) => timer.text = text;
    }
}
