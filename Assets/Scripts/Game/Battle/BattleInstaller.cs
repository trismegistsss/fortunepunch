using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Progress;
using com.FortunePunch.Skills;
using com.Modules.UIModule;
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
        [SerializeField] private SkillCatalog skillCatalog;

        private PlayerBalance _balance;
        private HeroRoster _roster;
        private SkillInventory _skills;
        private TaskService _tasks;

        protected override void SetManagers()
        {
            UIManager.Instance.DestroyAllItems();    // менеджер живёт между сценами
            UIManager.Instance.Reinstall();
            var storage = Container.Register<ISaveStorage>(new JsonFileStorage());
            _balance = Container.Register(new PlayerBalance(balanceConfig, storage, Bus));
            _roster = Container.Register(new HeroRoster(characters, _balance, storage, Bus,
                battleConfig.tables.heroRanks));
            _skills = Container.Register(new SkillInventory(skillCatalog, battleConfig.tables, _balance, storage));
            var progress = Container.Register(new ProgressStore(storage));
            var rewards = Container.Register(new RewardService(_balance, _roster));
            _tasks = Container.Register(new TaskService(battleConfig.tables, _balance, _roster, progress, rewards));
        }

        protected override void Awake()
        {
            base.Awake();
            controller.Construct(battleConfig, _balance, _roster, characters, _skills, _tasks);
            arena.Show(_roster.Arena.battleBackground);
        }
    }
}
