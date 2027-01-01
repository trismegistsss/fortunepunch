using com.FortunePunch.Balance;
using com.FortunePunch.Battle;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Heroes;
using com.FortunePunch.Iap;
using com.FortunePunch.Matchmaking;
using com.FortunePunch.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Сборка сервисов сцены Main.
    public sealed class MainInstaller : BaseInstaller
    {
        [SerializeField] private BalanceConfig balanceConfig;
        [SerializeField] private CharacterDatabase characters;
        [SerializeField] private HeroPageView heroPage;
        [SerializeField] private IapCatalog purchases;
        [SerializeField] private ShopPageView shopPage;
        [SerializeField] private SelectedHeroView[] selectedHero;  // фигура на главной и аватар

        [SerializeField] private TopPanelView topPanel;
        [SerializeField] private Button playButton;              // START на главной
        [SerializeField] private OpponentSearchView opponentSearch;
        [SerializeField] private BattleConfig battleConfig;
        [SerializeField] private MainMenuController menu;
        [SerializeField] private EnergyPopupView energyPopup;
        [SerializeField] private GameObject dailyNotice;

        private ISaveStorage _storage;
        private PlayerBalance _balance;
        private HeroRoster _roster;
        private IapService _iap;

        protected override void SetManagers()
        {
            _storage = Container.Register<ISaveStorage>(new JsonFileStorage());
            _balance = Container.Register(new PlayerBalance(balanceConfig, _storage, Bus));
            _roster = Container.Register(new HeroRoster(characters, _balance, _storage, Bus));
            _iap = Container.Register(new IapService(purchases, _balance, _storage));
        }

        protected override void SetControllers()
        {
            Container.Register(new TopPanelController(topPanel, _balance, Bus));
            var search = Container.Register(new OpponentSearchController(opponentSearch, _roster, characters, _balance,
                balanceConfig.energyPerBattle));
            var energy = Container.Register(new EnergyPopupController(energyPopup, _balance, balanceConfig.energyPerBattle,
                balanceConfig.secondsPerEnergy));
            Container.Register(new BattleStartController(playButton, topPanel, _balance, balanceConfig.energyPerBattle,
                battleConfig.minBet, search, energy, menu));
            Container.Register(new ShopPageController(shopPage, purchases, _iap));
            Container.Register(new HeroPageController(heroPage, _roster, Bus));
            Container.Register(new SelectedHeroController(selectedHero, _roster, Bus));
            Container.Register(new DailyCoinsController(_balance, dailyNotice));
        }
    }
}
