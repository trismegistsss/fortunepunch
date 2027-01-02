using System;
using System.Collections;
using System.Collections.Generic;
using com.FortunePunch.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace com.FortunePunch.Matchmaking
{
    // Участник на окне поиска соперника
    public struct FighterData
    {
        public string Name;
        public int Trophies;
        public Sprite Portrait;
        public com.FortunePunch.Characters.CharacterConfig Hero;
    }

    // Окно OpponentSearchWindow: только картинка и движение, решения принимает OpponentSearchController.
    // Порядок: Open (всё влетает, идёт поиск) -> Reveal (соперник открыт, две кнопки) -> PlayVersus (столкновение).
    public sealed class OpponentSearchView : GameWindow
    {
        [Header("Окно")]
        [SerializeField] private CanvasGroup content;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text coins;
        [SerializeField, FormerlySerializedAs("energy")] private TMP_Text gems;
        [SerializeField] private RectTransform titleBanner;
        [SerializeField] private RectTransform matchup;

        [Header("Лига (порядок: бронза, серебро, золото, алмаз, легенда)")]
        [SerializeField] private TMP_Text leagueTitle;
        [SerializeField] private Image leagueBadge;
        [SerializeField] private TMP_Text division;
        [SerializeField] private Sprite[] leagueBadges;

        [Header("Игрок")]
        [SerializeField] private RectTransform[] playerParts;      // портрет, имя, кубки
        [SerializeField] private Image playerPortrait;
        [SerializeField] private TMP_Text playerName;
        [SerializeField] private TMP_Text playerTrophies;

        [Header("Соперник")]
        [SerializeField] private RectTransform[] opponentParts;    // портрет, имя, кубки
        [SerializeField] private Image opponentPortrait;
        [SerializeField] private RectTransform silhouette;
        [SerializeField] private RectTransform questionMark;
        [SerializeField] private TMP_Text opponentName;
        [SerializeField] private TMP_Text opponentTrophies;

        [Header("Низ окна")]
        [SerializeField] private RectTransform versus;
        [SerializeField] private RectTransform status;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private RectTransform timerBlock;
        [SerializeField] private TMP_Text timer;
        [SerializeField] private RectTransform hourglass;
        [SerializeField] private RectTransform indicator;
        [SerializeField] private RectTransform[] runes;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text hint;

        [Header("Арена боя")]
        [SerializeField] private Image arenaPreview;
        [SerializeField] private TMP_Text arenaName;
        [SerializeField] private Button arenaPrevious;
        [SerializeField] private Button arenaNext;

        [Header("Эффекты")]
        [SerializeField] private Sprite circle;
        [SerializeField] private Image[] effects;                  // заготовки колец и искр, выключены
        [SerializeField] private float readyLift = 75f;            // «В бой» встаёт чуть выше «Отмены»
        [SerializeField] private float cancelDrop = 90f;           // а «Отмена» уменьшается и уходит под неё

        private static readonly Color Gold = new(1f, 0.82f, 0.25f);
        private static readonly Color Violet = new(0.72f, 0.45f, 1f, 0.55f);

        private readonly Dictionary<RectTransform, Vector2> _home = new();
        private readonly Dictionary<RectTransform, Vector3> _homeScale = new();
        private readonly Dictionary<RectTransform, Quaternion> _homeRotation = new();
        private bool _prepared;

        public event Action CancelClicked;
        public event Action ReadyClicked;
        public event Action<int> ArenaStepClicked;      // -1 назад, +1 вперёд

        // анимацию появления окно делает само
        protected override Type TransitionType => typeof(KeepTransition);
        protected override bool CloseOnBack => false;
        protected override bool PunchButtons => false;

        public void Present(FighterData player, int coinCount, int gemCount)
        {
            Prepare();
            ResetState();

            coins.text = coinCount.ToString("#,0").Replace(',', ' ');
            gems.text = gemCount.ToString("#,0").Replace(',', ' ');
            ShowPlayer(player);

            opponentName.text = "СОПЕРНИК";
            opponentTrophies.text = "???";
            statusText.text = "Ищем достойного\nсоперника...";
            hint.text = "Подбираем игрока вашего уровня";
            ShowElapsed(0f);

            PlayIntro();
            PlaySearch();
        }

        // canChange: открытых арен больше одной
        public void ShowArena(Sprite sprite, string label, bool canChange)
        {
            arenaPreview.sprite = sprite;
            var fitter = arenaPreview.GetComponent<AspectRatioFitter>();
            if (sprite != null && fitter != null) fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            arenaName.text = label;
            arenaPrevious.gameObject.SetActive(canChange);
            arenaNext.gameObject.SetActive(canChange);
            arenaPrevious.interactable = arenaNext.interactable = true;
        }

        // имя и кубки игрока приходят из таблицы не сразу
        public void ShowPlayer(FighterData player)
        {
            playerName.text = player.Name;
            playerTrophies.text = player.Trophies.ToString();
            playerPortrait.sprite = player.Portrait;
        }

        public void ShowLeague(int league, string leagueName, string rank)
        {
            leagueTitle.text = $"{leagueName} {rank}";
            leagueBadge.sprite = leagueBadges[Mathf.Clamp(league, 0, leagueBadges.Length - 1)];
            leagueBadge.preserveAspect = true;
            division.text = rank;
        }

        public void ShowElapsed(float seconds) =>
            timer.text = $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";

        // соперник найден: "?" переворачивается и открывает портрет
        public void Reveal(FighterData opponent)
        {
            StopSearch();
            statusText.text = "Соперник найден!";
            hint.text = "Готовы к бою?";
            status.DOPunchScale(Vector3.one * 0.12f, 0.4f, 2, 0f).SetId(this);

            var portrait = opponentParts[0];
            DOTween.Sequence().SetId(this)
                .Append(portrait.DOScaleX(0f, 0.16f).SetEase(Ease.InQuad))
                .AppendCallback(() =>
                {
                    silhouette.gameObject.SetActive(false);
                    questionMark.gameObject.SetActive(false);
                    opponentPortrait.sprite = opponent.Portrait;
                    opponentPortrait.gameObject.SetActive(true);
                    opponentName.text = opponent.Name;
                    Ring(portrait, Gold, 300f, 2.2f, 0.5f);
                    Burst(portrait, 14, 170f, 320f);
                })
                .Append(portrait.DOScaleX(1f, 0.4f).SetEase(Ease.OutBack))
                .Join(opponentName.rectTransform.DOPunchScale(Vector3.one * 0.25f, 0.4f, 2, 0f))
                .Join(DOVirtual.Int(0, opponent.Trophies, 0.5f, value => opponentTrophies.text = value.ToString()));

            // «Отмена» уменьшается и уходит вниз, на её месте вырастает «В бой»
            var cancel = (RectTransform)cancelButton.transform;
            var ready = (RectTransform)readyButton.transform;
            hint.gameObject.SetActive(false);
            cancel.DOAnchorPosY(_home[cancel].y - cancelDrop, 0.4f).SetEase(Ease.OutBack).SetDelay(0.5f).SetId(this);
            cancel.DOScale(0.6f, 0.4f).SetEase(Ease.OutBack).SetDelay(0.5f).SetId(this);
            ready.gameObject.SetActive(true);
            ready.anchoredPosition = _home[ready] + Vector2.up * readyLift;
            ready.localScale = Vector3.zero;
            ready.DOScale(_homeScale[ready], 0.45f).SetEase(Ease.OutBack).SetDelay(0.65f).SetId(this)
                .OnComplete(() =>
                {
                    readyButton.interactable = true;
                    ready.DOScale(_homeScale[ready] * 1.05f, 0.5f).SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo).SetId(this);
                });
        }

        // участники отъезжают и сталкиваются, штампом падает VS
        public void PlayVersus(Action done)
        {
            backButton.interactable = cancelButton.interactable = readyButton.interactable = false;
            arenaPrevious.interactable = arenaNext.interactable = false;
            StartCoroutine(Versus(done));
        }

        private IEnumerator Versus(Action done)
        {
            var ready = (RectTransform)readyButton.transform;
            var cancel = (RectTransform)cancelButton.transform;
            ready.DOKill();
            ready.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetId(this);
            cancel.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetId(this);
            versus.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetId(this);

            Slide(playerParts, -55f, 0.22f, Ease.OutQuad);
            Slide(opponentParts, 55f, 0.22f, Ease.OutQuad);
            yield return new WaitForSeconds(0.22f);

            Slide(playerParts, 45f, 0.45f, Ease.OutBounce);
            Slide(opponentParts, -45f, 0.45f, Ease.OutBounce);
            yield return new WaitForSeconds(0.34f);

            versus.localScale = _homeScale[versus] * 4.5f;
            versus.localRotation = Quaternion.Euler(0f, 0f, 25f);
            versus.SetAsLastSibling();
            versus.DOScale(_homeScale[versus] * 1.35f, 0.35f).SetEase(Ease.InQuad).SetId(this);
            versus.DOLocalRotate(Vector3.zero, 0.35f).SetEase(Ease.InQuad).SetId(this);
            yield return new WaitForSeconds(0.35f);

            var root = (RectTransform)content.transform;
            root.DOShakeAnchorPos(0.4f, 26f, 30).SetId(this);
            Ring(versus, Color.white, 200f, 5f, 0.5f);
            Ring(versus, Gold, 160f, 3f, 0.4f);
            Burst(versus, 26, 200f, 520f);
            versus.DOPunchScale(Vector3.one * 0.3f, 0.5f, 3, 0.5f).SetId(this);
            statusText.text = "В бой!";
            status.DOPunchScale(Vector3.one * 0.15f, 0.4f, 2, 0f).SetId(this);

            yield return new WaitForSeconds(0.9f);
            done?.Invoke();
        }

        private void PlayIntro()
        {
            content.alpha = 0f;
            content.DOFade(1f, 0.2f).SetId(this);

            From(titleBanner, new Vector2(0f, 420f), 0.6f, 0.05f, Ease.OutBounce);
            matchup.localScale = _homeScale[matchup] * 0.7f;
            matchup.DOScale(_homeScale[matchup], 0.4f).SetEase(Ease.OutBack).SetDelay(0.15f).SetId(this);

            for (var i = 0; i < playerParts.Length; i++)
                From(playerParts[i], new Vector2(-900f, 0f), 0.5f, 0.3f + i * 0.07f, Ease.OutBack);
            for (var i = 0; i < opponentParts.Length; i++)
                From(opponentParts[i], new Vector2(900f, 0f), 0.5f, 0.45f + i * 0.07f, Ease.OutBack);

            versus.localScale = Vector3.zero;
            versus.DOScale(_homeScale[versus], 0.4f).SetEase(Ease.OutBack).SetDelay(0.85f).SetId(this);

            From(status, new Vector2(0f, -250f), 0.45f, 0.35f, Ease.OutBack);
            From(timerBlock, new Vector2(0f, -250f), 0.45f, 0.45f, Ease.OutBack);
            From((RectTransform)cancelButton.transform, new Vector2(0f, -350f), 0.45f, 0.6f, Ease.OutBack);
        }

        // пока ищем: "?" покачивается, расходятся круги, переворачиваются часы, бегут кристаллики
        private void PlaySearch()
        {
            questionMark.localRotation = Quaternion.Euler(0f, 0f, -10f);
            questionMark.DOLocalRotate(new Vector3(0f, 0f, 10f), 0.55f).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetId(Searching);
            questionMark.DOScale(_homeScale[questionMark] * 1.15f, 0.45f).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetId(Searching);
            silhouette.DOScale(_homeScale[silhouette] * 1.06f, 0.9f).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetId(Searching);

            DOTween.Sequence().SetId(Searching).SetDelay(1f)
                .AppendCallback(() => Ring(opponentParts[0], Violet, 320f, 1.7f, 0.9f))
                .AppendInterval(0.6f)
                .SetLoops(-1);

            DOTween.Sequence().SetId(Searching).SetDelay(0.9f)
                .Append(hourglass.DOLocalRotate(new Vector3(0f, 0f, -180f), 0.45f, RotateMode.FastBeyond360).SetEase(Ease.InOutBack))
                .AppendInterval(0.55f)
                .SetLoops(-1, LoopType.Incremental);

            for (var i = 0; i < runes.Length; i++)
                runes[i].DOScale(_homeScale[runes[i]] * 1.55f, 0.35f).SetEase(Ease.InOutSine)
                    .SetDelay(i * 0.18f).SetLoops(-1, LoopType.Yoyo).SetId(Searching);
        }

        private object Searching => (this, "search");

        private void StopSearch()
        {
            DOTween.Kill(Searching);
            questionMark.localRotation = hourglass.localRotation = Quaternion.identity;
            foreach (var rune in runes) rune.DOScale(0f, 0.2f).SetId(this);
        }

        private void Prepare()
        {
            if (_prepared) return;
            _prepared = true;

            var moving = new List<RectTransform>
            {
                (RectTransform)content.transform, titleBanner, matchup, silhouette, questionMark, versus, status, timerBlock,
                hourglass, indicator, (RectTransform)cancelButton.transform, (RectTransform)readyButton.transform
            };
            moving.AddRange(playerParts);
            moving.AddRange(opponentParts);
            moving.AddRange(runes);

            foreach (var item in moving)
            {
                _home[item] = item.anchoredPosition;
                _homeScale[item] = item.localScale;
                _homeRotation[item] = item.localRotation;
            }

            backButton.onClick.AddListener(() => CancelClicked?.Invoke());
            cancelButton.onClick.AddListener(() => CancelClicked?.Invoke());
            readyButton.onClick.AddListener(() => ReadyClicked?.Invoke());
            arenaPrevious.onClick.AddListener(() => ArenaStepClicked?.Invoke(-1));
            arenaNext.onClick.AddListener(() => ArenaStepClicked?.Invoke(1));
        }

        // окно открывают повторно: всё возвращается на места
        private void ResetState()
        {
            Kill();
            foreach (var pair in _home)
            {
                pair.Key.anchoredPosition = pair.Value;
                pair.Key.localScale = _homeScale[pair.Key];
                pair.Key.localRotation = _homeRotation[pair.Key];
            }

            silhouette.gameObject.SetActive(true);
            questionMark.gameObject.SetActive(true);
            opponentPortrait.gameObject.SetActive(false);
            readyButton.gameObject.SetActive(false);
            hint.gameObject.SetActive(true);
            backButton.interactable = cancelButton.interactable = true;
            readyButton.interactable = false;
        }

        private void Kill()
        {
            StopAllCoroutines();
            DOTween.Kill(Searching);
            DOTween.Kill(this);
            foreach (var effect in effects)
                Release(effect);
        }

        private void OnDestroy()
        {
            DOTween.Kill(Searching);
            DOTween.Kill(this);
        }

        private void From(RectTransform item, Vector2 offset, float duration, float delay, Ease ease)
        {
            item.anchoredPosition = _home[item] + offset;
            item.DOAnchorPos(_home[item], duration).SetEase(ease).SetDelay(delay).SetId(this);
        }

        private void Slide(RectTransform[] parts, float offset, float duration, Ease ease)
        {
            foreach (var part in parts)
                part.DOAnchorPosX(_home[part].x + offset, duration).SetEase(ease).SetId(this);
        }

        // свободная заготовка из префаба переезжает к месту эффекта
        private Image Effect(Transform parent, RectTransform center, Sprite sprite, Color color, float size)
        {
            foreach (var image in effects)
            {
                if (image.gameObject.activeSelf) continue;

                var rect = image.rectTransform;
                rect.SetParent(parent, false);
                rect.sizeDelta = Vector2.one * size;
                rect.position = center.TransformPoint(center.rect.center);
                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one;
                image.sprite = sprite;
                image.color = color;
                image.gameObject.SetActive(true);
                return image;
            }

            return null;
        }

        private void Release(Image image)
        {
            if (image == null) return;
            image.gameObject.SetActive(false);
        }

        // круг расходится и тает
        private void Ring(RectTransform center, Color color, float size, float grow, float duration)
        {
            var image = Effect(center.parent, center, circle, color, size);
            if (image == null) return;
            image.transform.localScale = Vector3.one * 0.5f;
            // под тем, от чего расходится: не закрывает портрет
            image.transform.SetSiblingIndex(center.GetSiblingIndex());
            image.transform.DOScale(grow, duration).SetEase(Ease.OutCubic).SetId(this);
            image.DOFade(0f, duration).SetEase(Ease.InQuad).SetId(this).OnComplete(() => Release(image));
        }

        private void Burst(RectTransform center, int count, float near, float far)
        {
            for (var i = 0; i < count; i++)
            {
                var image = Effect(content.transform, center, null, i % 3 == 0 ? Color.white : Gold, UnityEngine.Random.Range(16f, 38f));
                if (image == null) return;
                var rect = image.rectTransform;
                rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var direction = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(near, far);
                var duration = UnityEngine.Random.Range(0.45f, 0.8f);
                rect.DOAnchorPos(rect.anchoredPosition + direction, duration).SetEase(Ease.OutCubic).SetId(this);
                rect.DOScale(0f, duration).SetEase(Ease.InQuad).SetId(this).OnComplete(() => Release(image));
            }
        }
    }
}
