using System;
using com.FortunePunch.Characters;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Heroes
{
    // Всё, что нужно карточке для отрисовки. Собирает контроллер, карточка сама ничего не решает.
    public struct HeroCardData
    {
        public CharacterConfig Config;
        public HeroState State;
        public bool Selected;
        public int Level;
        public int Rank;          // 3, 2 или 1
        public int Experience;
        public bool HasUpgrade;
        public CharacterUpgrade Upgrade;
        public bool CanUpgrade;
    }

    // Карточка HeroBuyCardItem: открытый герой, доступный к покупке или силуэт под замком.
    public sealed class HeroCardView : MonoBehaviour
    {
        private static readonly string[] RarityNames = { "БРОНЗА", "СЕРЕБРО", "ЗОЛОТО", "АЛМАЗ", "ЛЕГЕНДА" };

        [Header("Портрет")]
        [SerializeField] private RectTransform portraitViewport;
        [SerializeField] private Image portrait;
        [SerializeField] private GameObject lockIcon;

        [Header("Оформление (по порядку редкости)")]
        [SerializeField] private GameObject[] frames;
        [SerializeField] private GameObject[] rarityBadges;
        [SerializeField] private TMP_Text[] rankLabels;      // табличка на каждом значке редкости
        [SerializeField] private GameObject ribbon;
        [SerializeField] private GameObject infoButton;

        [Header("Выбор")]
        [SerializeField] private Button cardButton;         // нажатие по самой карточке
        [SerializeField] private GameObject checkMark;      // стоит у выбранного героя

        [Header("Параметры")]
        [SerializeField] private GameObject infoPanel;
        [SerializeField] private TMP_Text rarityName;
        [SerializeField] private TMP_Text heroName;
        [SerializeField] private GameObject[] stars;

        [Header("Кнопки")]
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buyPrice;
        [SerializeField] private TMP_Text upgradeInfo;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private TMP_Text upgradePrice;

        private bool _layoutStored;
        private Vector2 _viewportMin, _viewportMax, _portraitMin, _portraitMax;

        public event Action Clicked;
        public event Action BuyClicked;
        public event Action UpgradeClicked;

        private void Awake()
        {
            cardButton.onClick.AddListener(() => Clicked?.Invoke());
            buyButton.onClick.AddListener(() => BuyClicked?.Invoke());
            upgradeButton.onClick.AddListener(() => UpgradeClicked?.Invoke());
        }

        public void Show(HeroCardData data)
        {
            var locked = data.State == HeroState.Locked;
            var owned = data.State == HeroState.Owned;
            var rarity = (int)data.Config.rarity;

            portrait.sprite = data.Config.image;
            portrait.color = locked ? Color.black : Color.white;
            SetPortraitLayout(locked);
            lockIcon.SetActive(locked);

            for (var i = 0; i < frames.Length; i++) frames[i].SetActive(i == rarity);
            // значок редкости и ранг есть только у открытых героев
            for (var i = 0; i < rarityBadges.Length; i++) rarityBadges[i].SetActive(owned && i == rarity);
            rankLabels[rarity].text = new string('I', data.Rank);
            ribbon.SetActive(false);               // спецпредложений пока нет
            infoButton.SetActive(!locked);
            cardButton.interactable = owned;       // выбрать можно только открытого
            ShowCheck(data.Selected);
            infoPanel.SetActive(!locked);

            rarityName.text = RarityNames[rarity];
            heroName.text = data.Config.displayName.ToUpperInvariant();

            // 5 звёзд на все уровни героя: при 10 уровнях по звезде за два
            var filled = owned ? Mathf.CeilToInt(data.Level * stars.Length / (float)data.Config.MaxLevel) : 0;
            for (var i = 0; i < stars.Length; i++) stars[i].SetActive(i < filled);

            buyButton.gameObject.SetActive(data.State == HeroState.Available);
            buyPrice.text = data.Config.unlockPrice.ToString();

            upgradeButton.gameObject.SetActive(owned && data.HasUpgrade);
            upgradeButton.interactable = data.CanUpgrade;
            upgradePrice.text = data.Upgrade.needCoins.ToString();

            upgradeInfo.gameObject.SetActive(owned);
            if (!data.HasUpgrade) upgradeInfo.text = "Макс. уровень";
            else if (data.Experience < data.Upgrade.needExperience)
                upgradeInfo.text = $"Опыт {data.Experience}/{data.Upgrade.needExperience}";
            else upgradeInfo.text = "Upgrade";
        }

        // галочка "выпрыгивает", когда герой только что стал выбранным
        private void ShowCheck(bool selected)
        {
            var appeared = selected && !checkMark.activeSelf && _layoutStored && gameObject.activeInHierarchy;
            checkMark.SetActive(selected);
            if (!appeared) return;

            var mark = checkMark.transform;
            mark.DOKill();
            mark.localScale = Vector3.zero;
            mark.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(checkMark);
        }

        // у недоступного героя портрет занимает всю карточку, иначе стоит как в префабе
        private void SetPortraitLayout(bool full)
        {
            var image = portrait.rectTransform;
            if (!_layoutStored)
            {
                _layoutStored = true;
                _viewportMin = portraitViewport.anchorMin;
                _viewportMax = portraitViewport.anchorMax;
                _portraitMin = image.anchorMin;
                _portraitMax = image.anchorMax;
            }

            portraitViewport.anchorMin = full ? new Vector2(0.04f, 0.06f) : _viewportMin;
            portraitViewport.anchorMax = full ? new Vector2(0.96f, 0.94f) : _viewportMax;
            image.anchorMin = full ? Vector2.zero : _portraitMin;
            image.anchorMax = full ? Vector2.one : _portraitMax;
            portrait.preserveAspect = true;

            var padlock = (RectTransform)lockIcon.transform;
            padlock.anchorMin = new Vector2(0.38f, 0.28f);
            padlock.anchorMax = new Vector2(0.62f, 0.72f);
            lockIcon.GetComponent<Image>().preserveAspect = true;
        }
    }
}
