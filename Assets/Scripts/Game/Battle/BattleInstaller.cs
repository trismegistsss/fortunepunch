using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using UnityEngine;

namespace com.FortunePunch.Battle
{
    // Сборка сервисов сцены Battle.
    public sealed class BattleInstaller : BaseInstaller
    {
        [SerializeField] private BalanceConfig balanceConfig;
        [SerializeField] private BattleConfig battleConfig;
        [SerializeField] private CharacterDatabase characters;
        [SerializeField] private BattleController controller;
        [SerializeField] private CharacterArenaBackground arena;

        private PlayerBalance _balance;
        private HeroRoster _roster;

        protected override void SetManagers()
        {
            var storage = Container.Register<ISaveStorage>(new JsonFileStorage());
            _balance = Container.Register(new PlayerBalance(balanceConfig, storage, Bus));
            _roster = Container.Register(new HeroRoster(characters, _balance, storage, Bus));
        }

        protected override void Awake()
        {
            base.Awake();
            controller.Construct(battleConfig, _balance, _roster, characters);
            var background = _roster.Selected.battleBackground;
            if (background != null) arena.GetComponent<UnityEngine.UI.Image>().sprite = background;
        }
    }
}
