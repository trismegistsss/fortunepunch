using System;
using System.Collections.Generic;
using com.FortunePunch.Characters;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.UI
{
    public struct ResultData
    {
        public int Outcome;              // > 0 победа, < 0 поражение, 0 ничья
        public CharacterConfig Hero;
        public int Gems, Coins, PlayerExperience, HeroExperience, Cups, Cards;
        public int RestMinutes;
    }

    // Итог боя: кадр с героем (радуется или расстроен) и награды, всплывающие по одной.
    public sealed class ResultView : GameWindow
    {
        [Serializable]
        public sealed class Row
        {
            public RectTransform root;
            public Image icon;
            public TMP_Text label;
            public TMP_Text value;
        }

        [SerializeField] private TMP_Text title;
        [SerializeField] private RectTransform banner;
        [SerializeField] private RectTransform portrait;
        [SerializeField] private Image arena;
        [SerializeField] private Image frame;
        [SerializeField] private Image hero;
        [SerializeField] private Animator heroAnimator;
        [SerializeField] private RectTransform burst;
        [SerializeField] private Image badge;
        [SerializeField] private Image[] sparks;          // лежат в префабе выключенными
        [SerializeField] private Row[] rows;
        [SerializeField] private Button next;

        [Header("Оформление")]
        [SerializeField] private Sprite winFrame;
        [SerializeField] private Sprite loseFrame;
        [SerializeField] private Sprite winBadge;
        [SerializeField] private Sprite loseBadge;
        [SerializeField] private Sprite gemIcon;
        [SerializeField] private Sprite coinIcon;
        [SerializeField] private Sprite playerXpIcon;
        [SerializeField] private Sprite heroXpIcon;
        [SerializeField] private Sprite cupUpIcon;
        [SerializeField] private Sprite cupDownIcon;
        [SerializeField] private Sprite restIcon;

        private const float RowsDelay = 0.9f;
        private const float RowStep = 0.22f;
        private static readonly Vector2 Cell = new(470f, 150f);

        private readonly List<(Sprite icon, string label, int value, string format)> _items = new();

        public event Action ContinueClicked;

        protected override bool CloseOnBack => false;

        protected override void Awake()
        {
            base.Awake();
            next.onClick.AddListener(() => ContinueClicked?.Invoke());
        }

        public void Present(ResultData data)
        {
            var win = data.Outcome > 0;
            title.text = win ? "ПОБЕДА" : data.Outcome < 0 ? "ПОРАЖЕНИЕ" : "НИЧЬЯ";
            arena.sprite = data.Hero.battleBackground;
            arena.color = data.Outcome < 0 ? new Color(0.5f, 0.52f, 0.65f) : Color.white;
            frame.sprite = win ? winFrame : loseFrame;
            hero.sprite = data.Hero.image;
            burst.gameObject.SetActive(win);
            badge.gameObject.SetActive(data.Outcome != 0);
            badge.sprite = win ? winBadge : loseBadge;
            heroAnimator.runtimeAnimatorController = data.Hero.animator;
            heroAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;

            _items.Clear();
            Add(gemIcon, "Кристаллы", data.Gems, "+{0}");
            Add(coinIcon, "Монеты", data.Coins, "+{0}");
            Add(playerXpIcon, "Опыт игрока", data.PlayerExperience, "+{0}");
            Add(heroXpIcon, "Опыт героя", data.HeroExperience, "+{0}");
            Add(data.Cups < 0 ? cupDownIcon : cupUpIcon, "Кубки", data.Cups, data.Cups < 0 ? "{0}" : "+{0}");
            Add(data.Hero.card, "Карта героя", data.Cards, "+{0}");
            Add(restIcon, "Отдых героя", data.RestMinutes, "{0} мин");

            Animate(data.Outcome);
        }

        private void Add(Sprite icon, string label, int value, string format)
        {
            if (value != 0) _items.Add((icon, label, value, format));
        }

        private void Animate(int outcome)
        {
            var state = outcome > 0 ? "win" : outcome < 0 ? "lose" : "idle";
            if (heroAnimator.runtimeAnimatorController != null)
            {
                heroAnimator.Play(state, 0, 0f);
                // клип поражения не зациклен: повторяем, чтобы кадр не застывал
                if (outcome < 0)
                    DOTween.Sequence().AppendInterval(2.2f).AppendCallback(() => heroAnimator.Play(state, 0, 0f))
                        .SetLoops(-1).SetUpdate(true).SetLink(gameObject);
            }

            var home = banner.anchoredPosition;
            banner.anchoredPosition = home + Vector2.up * 500f;
            banner.DOAnchorPos(home, 0.55f).SetEase(Ease.OutBounce).SetDelay(0.25f).SetUpdate(true).SetLink(gameObject);

            portrait.localScale = Vector3.zero;
            portrait.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetDelay(0.4f).SetUpdate(true).SetLink(gameObject);
            if (outcome < 0)
                portrait.DOShakeAnchorPos(0.5f, new Vector2(30f, 0f), 18).SetDelay(0.85f).SetUpdate(true).SetLink(gameObject);

            // штамп с итогом в углу кадра
            var stamp = badge.rectTransform;
            stamp.localScale = Vector3.one * 3f;
            badge.color = new Color(1f, 1f, 1f, 0f);
            badge.DOFade(1f, 0.15f).SetDelay(0.85f).SetUpdate(true).SetLink(gameObject);
            stamp.DOScale(1f, 0.35f).SetEase(Ease.InQuad).SetDelay(0.85f).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => stamp.DOPunchScale(Vector3.one * 0.18f, 0.35f, 6).SetUpdate(true).SetLink(gameObject));

            if (outcome > 0)
            {
                burst.DOLocalRotate(new Vector3(0f, 0f, -360f), 9f, RotateMode.FastBeyond360).SetEase(Ease.Linear)
                    .SetLoops(-1).SetUpdate(true).SetLink(gameObject);
                burst.DOScale(1.12f, 0.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
                DOVirtual.DelayedCall(0.75f, Fireworks).SetLink(gameObject);
            }

            var lines = (_items.Count + 1) / 2;
            for (var i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                row.root.gameObject.SetActive(i < _items.Count);
                if (i >= _items.Count) continue;

                var item = _items[i];
                var alone = i == _items.Count - 1 && i % 2 == 0;
                row.root.anchoredPosition = new Vector2(alone ? 0f : (i % 2 - 0.5f) * Cell.x,
                    -(i / 2) * Cell.y + (4 - lines) * Cell.y * -0.5f);
                row.icon.sprite = item.icon;
                row.icon.preserveAspect = true;
                row.label.text = item.label;
                row.value.text = string.Format(item.format, 0);

                var delay = RowsDelay + i * RowStep;
                row.root.localScale = Vector3.zero;
                row.root.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2.2f).SetDelay(delay).SetUpdate(true).SetLink(gameObject);
                row.icon.transform.DOPunchRotation(new Vector3(0f, 0f, 22f), 0.6f, 8).SetDelay(delay + 0.25f)
                    .SetUpdate(true).SetLink(gameObject);
                var shown = 0;
                DOTween.To(() => shown, v => { shown = v; row.value.text = string.Format(item.format, v); }, item.value, 0.5f)
                    .SetDelay(delay + 0.15f).SetUpdate(true).SetLink(gameObject);
            }

            var button = next.transform;
            button.localScale = Vector3.zero;
            button.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetDelay(RowsDelay + _items.Count * RowStep + 0.2f)
                .SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => button.DOScale(1.05f, 0.55f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true).SetLink(gameObject));
        }

        // разлетающиеся кристаллы и монеты за кадром победителя
        private void Fireworks()
        {
            for (var i = 0; i < sparks.Length; i++)
            {
                var image = sparks[i];
                image.gameObject.SetActive(true);
                image.sprite = i % 2 == 0 ? gemIcon : coinIcon;
                var rect = image.rectTransform;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.one * UnityEngine.Random.Range(45f, 85f);

                var angle = (float)i / sparks.Length * Mathf.PI * 2f;
                var to = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(330f, 560f);
                var time = UnityEngine.Random.Range(0.7f, 1.2f);
                rect.DOAnchorPos(to, time).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
                rect.DOLocalRotate(new Vector3(0f, 0f, UnityEngine.Random.Range(-360f, 360f)), time, RotateMode.FastBeyond360)
                    .SetUpdate(true).SetLink(gameObject);
                image.DOFade(0f, 0.35f).SetDelay(time - 0.35f).SetUpdate(true).SetLink(gameObject)
                    .OnComplete(() => image.gameObject.SetActive(false));
            }
        }
    }
}
