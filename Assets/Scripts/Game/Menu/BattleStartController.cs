using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using com.FortunePunch.Matchmaking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Кнопка START: открывает поиск соперника. Вход в бой стоит энергии, её не хватает - остаёмся на месте.
    public sealed class BattleStartController : IInitializable, IDisposable
    {
        private const string BattleScene = "Battle";

        private readonly Button _play;
        private readonly TopPanelView _topPanel;
        private readonly PlayerBalance _balance;
        private readonly int _cost;
        private readonly OpponentSearchController _search;
        private bool _loading;

        public BattleStartController(Button play, TopPanelView topPanel, PlayerBalance balance, int cost,
            OpponentSearchController search)
        {
            _play = play;
            _topPanel = topPanel;
            _balance = balance;
            _cost = cost;
            _search = search;
        }

        public void Initialize() => _play.onClick.AddListener(OnPlay);

        public void Dispose()
        {
            if (_play != null) _play.onClick.RemoveListener(OnPlay);
        }

        private void OnPlay()
        {
            if (_loading) return;
            if (_balance.Energy < _cost)
            {
                _topPanel.ShakeEnergy();
                return;
            }

            _search.Open(EnterBattle);
        }

        // энергию уже списал поиск соперника
        private void EnterBattle()
        {
            _loading = true;
            SceneManager.LoadScene(BattleScene);
        }
    }
}
