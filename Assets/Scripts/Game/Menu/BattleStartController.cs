using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Battle;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Matchmaking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Кнопка START: открывает поиск соперника. Герой отдыхает - окно восстановления,
    // не хватает кристаллов на ставки - окно пополнения.
    public sealed class BattleStartController : IInitializable, IDisposable
    {
        private const string BattleScene = "Battle";

        private readonly Button _play;
        private readonly PlayerBalance _balance;
        private readonly BattleConfig _battle;
        private readonly OpponentSearchController _search;
        private readonly GemPopupController _gems;
        private readonly HeroRoster _roster;
        private readonly RecoveryPopupController _recovery;
        private readonly PrepController _prep;
        private bool _loading;

        public BattleStartController(Button play, PlayerBalance balance, BattleConfig battle,
            OpponentSearchController search, GemPopupController gems,
            HeroRoster roster, RecoveryPopupController recovery, PrepController prep)
        {
            _play = play;
            _balance = balance;
            _battle = battle;
            _search = search;
            _gems = gems;
            _roster = roster;
            _recovery = recovery;
            _prep = prep;
        }

        public void Initialize() => _play.onClick.AddListener(OnPlay);

        public void Dispose()
        {
            if (_play != null) _play.onClick.RemoveListener(OnPlay);
        }

        private void OnPlay()
        {
            if (_loading) return;
            if (_roster.RecoveryLeft(_roster.Selected) > TimeSpan.Zero)
            {
                _recovery.Open();
                return;
            }

            if (_balance.Gems < _battle.EntryGems(_balance.Level))
            {
                _gems.Open();
                return;
            }

            _prep.Open(() => _search.Open(EnterBattle));
        }

        private void EnterBattle()
        {
            _loading = true;
            SceneManager.LoadScene(BattleScene);
        }
    }
}
