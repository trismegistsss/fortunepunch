using System;
using System.Collections.Generic;
using com.FortunePunch.Data;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Wheel
{
    // Окно колеса: раскладывает призы по диску и крутит его. Только отрисовка.
    public sealed class WheelView : MonoBehaviour
    {
        [SerializeField] private RectTransform disc;
        [SerializeField] private Image[] icons;          // по секторам, сверху по часовой стрелке
        [SerializeField] private TMP_Text[] amounts;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text result;
        [SerializeField] private Button spin;
        [SerializeField] private Button close;

        [Header("Значки призов: по возрастанию суммы / редкости")]
        [SerializeField] private Sprite[] coinIcons;
        [SerializeField] private Sprite[] gemIcons;
        [SerializeField] private Sprite potionIcon;
        [SerializeField] private Sprite[] perkIcons;

        [Header("Вращение")]
        [SerializeField] private float spinTime = 4f;
        [SerializeField] private int turns = 5;

        public event Action SpinClicked;
        public event Action CloseClicked;

        private float _angle;
        private Tween _tween;

        public bool IsOpen => gameObject.activeSelf;
        public bool Spinning => _tween != null && _tween.IsActive();

        private void Awake()
        {
            spin.onClick.AddListener(() => SpinClicked?.Invoke());
            close.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public void SetOpen(bool open) => gameObject.SetActive(open);

        public void SetSectors(IReadOnlyList<WheelSector> sectors)
        {
            for (var i = 0; i < icons.Length; i++)
            {
                var used = i < sectors.Count;
                icons[i].gameObject.SetActive(used);
                amounts[i].gameObject.SetActive(used);
                if (!used) continue;

                var prize = sectors[i];
                icons[i].sprite = Icon(prize, sectors);
                amounts[i].text = WheelService.PerkRarity(prize.itemId) >= 0 ? "" : prize.amount.ToString();
            }
        }

        public void Show(string statusText, string spinText, bool canSpin)
        {
            status.text = statusText;
            spin.GetComponentInChildren<TMP_Text>().text = spinText;
            spin.interactable = canSpin && !Spinning;
            close.interactable = !Spinning;
        }

        public void ShowResult(string text) => result.text = text;

        // крутит по часовой стрелке так, чтобы выбранный сектор встал под указатель
        public void Spin(int sector, Action completed)
        {
            var step = 360f / icons.Length;
            var target = sector * step + UnityEngine.Random.Range(-0.35f, 0.35f) * step;
            var end = _angle - 360f * turns - Mathf.Repeat(_angle - target, 360f);
            var value = _angle;

            spin.interactable = close.interactable = false;
            _tween = DOTween.To(() => value, v =>
                {
                    value = _angle = v;
                    disc.localEulerAngles = new Vector3(0f, 0f, v);
                }, end, spinTime)
                .SetEase(Ease.OutQuart)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    _tween = null;
                    completed?.Invoke();
                });
        }

        // значок по виду приза; внутри вида - по месту суммы среди сумм этого вида
        private Sprite Icon(WheelSector prize, IReadOnlyList<WheelSector> sectors)
        {
            var rarity = WheelService.PerkRarity(prize.itemId);
            if (rarity >= 0) return perkIcons[rarity];

            var coins = prize.itemId.StartsWith("coin");
            if (!coins && !prize.itemId.StartsWith("gem")) return potionIcon;

            var smaller = new HashSet<int>();
            foreach (var other in sectors)
                if (other.itemId.StartsWith(coins ? "coin" : "gem") && other.amount < prize.amount)
                    smaller.Add(other.amount);

            var set = coins ? coinIcons : gemIcons;
            return set[Mathf.Min(smaller.Count, set.Length - 1)];
        }
    }
}
