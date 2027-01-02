using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Battle
{
    public enum BattleBanner { Round, FinalRound, PlayerTurn, EnemyTurn, Victory, Defeat }

    // Экран боя: раунды, таймер, ставка, всплывающие окна. Правил не знает.
    public sealed class BattleView : MonoBehaviour
    {
        [Header("Бойцы")]
        public FighterView player;
        public FighterView enemy;

        [Header("Раунды и время")]
        [SerializeField] private Image[] roundIcons;
        [SerializeField] private Sprite roundPast;
        [SerializeField] private Sprite roundCurrent;
        [SerializeField] private Sprite roundFuture;
        [SerializeField] private RectTransform timeFill;
        [SerializeField] private TMP_Text time;

        [Header("Вращения хода")]
        [SerializeField] private Image[] playerSteps;       // от первого к третьему
        [SerializeField] private Image[] enemySteps;
        [SerializeField] private Sprite playerStepOn;
        [SerializeField] private Sprite playerStepOff;
        [SerializeField] private Sprite enemyStepOn;
        [SerializeField] private Sprite enemyStepOff;

        [Header("Ставка и барабан")]
        [SerializeField] private TMP_Text bet;
        [SerializeField] private Button betUp;
        [SerializeField] private Button betMax;
        [SerializeField] private Button betDown;
        [SerializeField] private Button betMin;
        [SerializeField] private Button spin;

        [Header("Всплывающие окна")]
        [SerializeField] private RectTransform eventsRoot;
        [SerializeField] private GameObject[] banners;          // в порядке BattleBanner
        [SerializeField] private TMP_Text floating;             // образец всплывающего числа
        [SerializeField] private RectTransform playerPoint;
        [SerializeField] private RectTransform enemyPoint;

        [Header("Выход и итог")]
        [SerializeField] private Button menu;
        [SerializeField] private GameObject exitPanel;
        [SerializeField] private Button exitYes;
        [SerializeField] private Button exitNo;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button resultContinue;

        public event Action SpinClicked;
        public event Action BetUpClicked;
        public event Action BetDownClicked;
        public event Action BetMaxClicked;
        public event Action BetMinClicked;
        public event Action MenuClicked;
        public event Action ExitConfirmed;
        public event Action ExitCancelled;
        public event Action ContinueClicked;

        private void Awake()
        {
            spin.onClick.AddListener(() => SpinClicked?.Invoke());
            betUp.onClick.AddListener(() => BetUpClicked?.Invoke());
            betDown.onClick.AddListener(() => BetDownClicked?.Invoke());
            betMax.onClick.AddListener(() => BetMaxClicked?.Invoke());
            betMin.onClick.AddListener(() => BetMinClicked?.Invoke());
            menu.onClick.AddListener(() => MenuClicked?.Invoke());
            exitYes.onClick.AddListener(() => ExitConfirmed?.Invoke());
            exitNo.onClick.AddListener(() => ExitCancelled?.Invoke());
            resultContinue.onClick.AddListener(() => ContinueClicked?.Invoke());
            exitPanel.SetActive(false);
            resultPanel.SetActive(false);
        }

        public void ShowBet(int value) => bet.text = value.ToString();

        public void SetControls(bool enabled)
        {
            foreach (var button in new[] { spin, betUp, betDown, betMax, betMin }) button.interactable = enabled;
        }

        public void ShowTime(float left, float total)
        {
            timeFill.anchorMax = new Vector2(Mathf.Clamp01(left / total), 1f);
            time.text = left > 0f ? Mathf.CeilToInt(left).ToString() : string.Empty;
        }

        // дополнительный раунд (ничья) подсвечивает последний значок
        public void ShowRound(int round, int total)
        {
            for (var i = 0; i < roundIcons.Length; i++)
            {
                roundIcons[i].gameObject.SetActive(i < total);
                var current = Mathf.Min(round, total) - 1;
                roundIcons[i].sprite = i < current ? roundPast : i == current ? roundCurrent : roundFuture;
                var label = roundIcons[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = (i == current ? round : i + 1).ToString();
            }
        }

        public void ShowSteps(bool onPlayer, int left, int total)
        {
            var steps = onPlayer ? playerSteps : enemySteps;
            for (var i = 0; i < steps.Length; i++)
            {
                steps[i].gameObject.SetActive(i < total);
                steps[i].sprite = i < left
                    ? onPlayer ? playerStepOn : enemyStepOn
                    : onPlayer ? playerStepOff : enemyStepOff;
            }
        }

        public Tween Banner(BattleBanner kind, string title = null)
        {
            var banner = Instantiate(banners[(int)kind], eventsRoot);
            banner.SetActive(true);
            if (title != null) banner.transform.Find("Title").GetComponent<TMP_Text>().text = title;
            banner.transform.localScale = Vector3.zero;
            return DOTween.Sequence()
                .Append(banner.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
                .AppendInterval(0.6f)
                .Append(banner.transform.DOScale(0f, 0.15f))
                .OnComplete(() => Destroy(banner))
                .SetLink(banner);
        }

        public void Float(bool onPlayer, string text, Color color)
        {
            var label = Instantiate(floating, eventsRoot);
            label.gameObject.SetActive(true);
            label.text = text;
            label.color = color;
            var rect = label.rectTransform;
            rect.position = (onPlayer ? playerPoint : enemyPoint).position;
            DOTween.Sequence()
                .Append(rect.DOAnchorPosY(rect.anchoredPosition.y + 140f, 1.1f))
                .Insert(0.7f, label.DOFade(0f, 0.4f))
                .OnComplete(() => Destroy(label.gameObject))
                .SetLink(label.gameObject);
        }

        public void ShowExit(bool visible) => exitPanel.SetActive(visible);

        public void ShowResult(string title, string text)
        {
            exitPanel.SetActive(false);
            resultTitle.text = title;
            resultText.text = text;
            resultPanel.SetActive(true);
        }
    }
}
