using System;
using System.Collections.Generic;
using com.FortunePunch.Characters;
using com.FortunePunch.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Heroes
{
    public struct HeroAbilityData
    {
        public Sprite Icon;
        public string Caption;
        public bool Locked;
    }

    public struct HeroUpgradeData
    {
        public CharacterConfig Config;
        public int Coins, Gems;
        public int Level, Stars;
        public CharacterStats Current, Next;
        public bool HasNext;              // есть следующий уровень
        public int Experience, NeedExperience, NeedCoins;
        public bool AtLimit;              // уровень упёрся в звёздность
        public bool CanUpgrade;
        public bool MaxStars;
        public int Cards, NeedCards, NeedGems;
        public bool CanRankUp;
        public IReadOnlyList<HeroAbilityData> Abilities;
    }

    // Страница HeroUpgradeSubPage: уровень, звёзды, параметры и усилители одного героя. Только отрисовка.
    public sealed class HeroUpgradeView : GameWindow
    {
        private static readonly string[] RarityNames = { "БРОНЗОВЫЙ", "СЕРЕБРЯНЫЙ", "ЗОЛОТОЙ", "АЛМАЗНЫЙ", "ЛЕГЕНДАРНЫЙ" };

        [SerializeField] private Button back;
        [SerializeField] private TMP_Text resources;
        [SerializeField] private Image hero;
        [SerializeField] private TMP_Text heroName;
        [SerializeField] private TMP_Text rarity;
        [SerializeField] private GameObject[] stars;

        [Header("Уровень")]
        [SerializeField] private TMP_Text currentLevel;
        [SerializeField] private GameObject levelArrow;
        [SerializeField] private TMP_Text nextLevel;
        [SerializeField] private Image experienceFill;
        [SerializeField] private TMP_Text experience;

        [Header("Параметры: здоровье, атака, броня, крит")]
        [SerializeField] private TMP_Text[] currentStats;
        [SerializeField] private TMP_Text[] nextStats;
        [SerializeField] private GameObject[] statArrows;

        [Header("Кнопка уровня")]
        [SerializeField] private Button levelUp;
        [SerializeField] private TMP_Text levelUpLabel;
        [SerializeField] private GameObject coin;
        [SerializeField] private TMP_Text cost;

        [Header("Звезда")]
        [SerializeField] private Image card;
        [SerializeField] private TMP_Text cards;
        [SerializeField] private Button rankUp;
        [SerializeField] private TMP_Text rankUpLabel;

        [Header("Усилители")]
        [SerializeField] private Image[] abilityIcons;
        [SerializeField] private TMP_Text[] abilityTitles;
        [SerializeField] private GameObject[] abilityLocks;

        public event Action BackClicked;
        public event Action LevelUpClicked;
        public event Action RankUpClicked;

        protected override void Awake()
        {
            base.Awake();
            back.onClick.AddListener(() => BackClicked?.Invoke());
            levelUp.onClick.AddListener(() => LevelUpClicked?.Invoke());
            rankUp.onClick.AddListener(() => RankUpClicked?.Invoke());
        }

        public void Show(HeroUpgradeData data)
        {
            resources.text = $"Монеты: {data.Coins}     Кристаллы: {data.Gems}";
            hero.sprite = data.Config.image;
            hero.preserveAspect = true;
            heroName.text = data.Config.displayName.ToUpperInvariant();
            rarity.text = RarityNames[(int)data.Config.rarity];
            for (var i = 0; i < stars.Length; i++) stars[i].SetActive(i < data.Stars);

            currentLevel.text = $"Ур. {data.Level}";
            levelArrow.SetActive(data.HasNext);
            nextLevel.text = data.HasNext ? (data.Level + 1).ToString() : string.Empty;

            experienceFill.fillAmount = data.HasNext && data.NeedExperience > 0
                ? Mathf.Clamp01(data.Experience / (float)data.NeedExperience) : 1f;
            experience.text = data.HasNext ? $"{data.Experience}/{data.NeedExperience}" : "МАКСИМУМ";

            var now = Values(data.Current);
            var next = Values(data.Next);
            for (var i = 0; i < currentStats.Length; i++)
            {
                currentStats[i].text = now[i];
                nextStats[i].text = data.HasNext ? next[i] : string.Empty;
                statArrows[i].SetActive(data.HasNext);
            }

            var pay = data.HasNext && !data.AtLimit;
            levelUp.interactable = data.CanUpgrade;
            levelUpLabel.text = !data.HasNext ? "МАКС. УРОВЕНЬ" : data.AtLimit ? "НУЖНА ЗВЕЗДА" : "ПОВЫСИТЬ УРОВЕНЬ";
            coin.SetActive(pay);
            cost.text = pay ? data.NeedCoins.ToString() : string.Empty;

            card.sprite = data.Config.card;
            card.preserveAspect = true;
            cards.text = data.MaxStars ? $"Карт {data.Cards}" : $"Карт {data.Cards}/{data.NeedCards}";
            rankUp.interactable = data.CanRankUp;
            rankUpLabel.text = data.MaxStars ? "ВСЕ ЗВЁЗДЫ" : $"ПОВЫСИТЬ РАНГ\n{data.NeedGems} крист.";

            for (var i = 0; i < abilityIcons.Length; i++)
            {
                var ability = data.Abilities[i];
                abilityIcons[i].sprite = ability.Icon;
                abilityIcons[i].preserveAspect = true;
                abilityIcons[i].color = ability.Locked ? new Color(0.5f, 0.5f, 0.5f, 0.8f) : Color.white;
                abilityTitles[i].text = ability.Caption;
                abilityLocks[i].SetActive(ability.Locked);
            }
        }

        private static string[] Values(CharacterStats stats) => new[]
            { stats.hp.ToString(), stats.attack.ToString(), stats.armor.ToString(), $"{stats.critChance:0.#}%" };
    }
}
