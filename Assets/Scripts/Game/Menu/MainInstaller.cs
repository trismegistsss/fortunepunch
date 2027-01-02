using com.FortunePunch.Balance;
using com.FortunePunch.Battle;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Heroes;
using com.FortunePunch.Iap;
using com.FortunePunch.Matchmaking;
using com.FortunePunch.Progress;
using com.FortunePunch.Shop;
using com.FortunePunch.Skills;
using com.FortunePunch.UI;
using com.Modules.UIModule;
using com.FortunePunch.Wheel;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Сборка сервисов сцены Main.
    public sealed class MainInstaller : BaseInstaller
    {
        [SerializeField] private BalanceConfig balanceConfig;
        [SerializeField] private CharacterDatabase characters;
        [SerializeField] private HeroPageView heroPage;
        [SerializeField] private HeroUpgradeView heroUpgrade;
        [SerializeField] private IapCatalog purchases;
        [SerializeField] private ShopPageView shopPage;
        [SerializeField] private SelectedHeroView[] selectedHero;  // фигура на главной и аватар

        [SerializeField] private TopPanelView topPanel;
        [SerializeField] private Button playButton;              // START на главной
        [SerializeField] private OpponentSearchView opponentSearch;
        [SerializeField] private BattleConfig battleConfig;
        [SerializeField] private MainMenuController menu;
        [SerializeField, FormerlySerializedAs("energyPopup")] private GemPopupView gemPopup;
        [SerializeField] private NoticeView dailyNoticeWindow;
        [SerializeField] private RecoveryPopupView recoveryPopup;
        [SerializeField] private WheelView wheelWindow;
        [SerializeField] private Button wheelButton;
        [SerializeField] private PrepView prepWindow;
        [SerializeField] private SkillCatalog skillCatalog;

        [Header("Награды и задания")]
        [SerializeField] private TasksView tasksWindow;
        [SerializeField] private DailyBonusView bonusWindow;
        [SerializeField] private LevelUpView levelWindow;
        [SerializeField] private TaskButton dayTasksButton;
        [SerializeField] private TaskButton weekTasksButton;
        [SerializeField] private RewardsController.Icons rewardIcons;

        private ISaveStorage _storage;
        private PlayerBalance _balance;
        private HeroRoster _roster;
        private IapService _iap;
        private WheelService _wheel;
        private SkillInventory _skills;
        private ProgressStore _progress;
        private TaskService _tasks;
        private RewardService _rewards;

        protected override void SetManagers()
        {
            UIManager.Instance.DestroyAllItems();    // менеджер живёт между сценами
            UIManager.Instance.Reinstall();
            _storage = Container.Register<ISaveStorage>(new JsonFileStorage());
            _balance = Container.Register(new PlayerBalance(balanceConfig, _storage, Bus));
            _roster = Container.Register(new HeroRoster(characters, _balance, _storage, Bus,
                battleConfig.tables.heroRanks));
            _iap = Container.Register(new IapService(purchases, _balance, _storage));
            _wheel = Container.Register(new WheelService(battleConfig.tables, _balance, _storage));
            _skills = Container.Register(new SkillInventory(skillCatalog, battleConfig.tables, _balance, _storage));
            _progress = Container.Register(new ProgressStore(_storage));
            _rewards = Container.Register(new RewardService(_balance, _roster));
            _tasks = Container.Register(new TaskService(battleConfig.tables, _balance, _roster, _progress, _rewards));
        }

        protected override void SetControllers()
        {
            Container.Register(new TopPanelController(topPanel, _balance, Bus));
            var search = Container.Register(new OpponentSearchController(opponentSearch, _roster, characters, _balance,
                battleConfig));
            var gems = Container.Register(new GemPopupController(gemPopup, topPanel.AddGemsButton, _balance, balanceConfig,
                Bus));
            var recovery = Container.Register(new RecoveryPopupController(recoveryPopup, _roster, _balance, balanceConfig,
                menu.OpenHeroes));
            var prep = Container.Register(new PrepController(prepWindow, _skills, _roster, _balance));
            Container.Register(new BattleStartController(playButton, _balance, battleConfig, search, gems, _roster,
                recovery, prep));
            Container.Register(new ShopPageController(shopPage, purchases, _iap));
            var upgrade = Container.Register(new HeroUpgradeController(heroUpgrade, _roster, _balance, skillCatalog, menu,
                Bus, heroPage.GetComponent<CanvasGroup>()));
            Container.Register(new HeroPageController(heroPage, _roster, Bus, upgrade));
            Container.Register(new SelectedHeroController(selectedHero, _roster, Bus));
            Container.Register(new DailyGemsController(_balance, dailyNoticeWindow));
            Container.Register(new WheelController(wheelWindow, wheelButton, _wheel, _tasks));
            Container.Register(new TasksController(tasksWindow, dayTasksButton, weekTasksButton, _tasks,
                rewardIcons.coins, rewardIcons.gems));
            Container.Register(new RewardsController(bonusWindow, levelWindow,
                new DailyBonusService(battleConfig.tables, _progress, _rewards), _tasks, _balance, _progress,
                rewardIcons));
        }
    }
}
