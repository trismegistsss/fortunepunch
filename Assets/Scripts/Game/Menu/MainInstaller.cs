using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Heroes;
using UnityEngine;

namespace com.FortunePunch.MainMenu
{
    // Сборка сервисов сцены Main.
    public sealed class MainInstaller : BaseInstaller
    {
        [SerializeField] private BalanceConfig balanceConfig;
        [SerializeField] private CharacterDatabase characters;
        [SerializeField] private HeroPageView heroPage;

        private ISaveStorage _storage;
        private PlayerBalance _balance;
        private HeroRoster _roster;

        protected override void SetManagers()
        {
            _storage = Container.Register<ISaveStorage>(new JsonFileStorage());
            _balance = Container.Register(new PlayerBalance(balanceConfig, _storage, Bus));
            _roster = Container.Register(new HeroRoster(characters, _balance, _storage, Bus));
        }

        protected override void SetControllers() =>
            Container.Register(new HeroPageController(heroPage, _roster, Bus));
    }
}
