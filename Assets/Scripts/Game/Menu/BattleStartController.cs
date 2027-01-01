using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using com.FortunePunch.Matchmaking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Кнопка START: открывает поиск соперника. Не хватает энергии - окно пополнения, монет на ставку - магазин.
    public sealed class BattleStartController : IInitializable, IDisposable
    {
        private const string BattleScene = "Battle";

        private readonly Button _play;
        private readonly TopPanelView _topPanel;
        private readonly PlayerBalance _balance;
        private readonly int _cost;
        private readonly int _minBet;
        private readonly OpponentSearchController _search;
        private readonly EnergyPopupController _energy;
        private readonly MainMenuController _menu;
        private bool _loading;

        public BattleStartController(Button play, TopPanelView topPanel, PlayerBalance balance, int cost, int minBet,
            OpponentSearchController search, EnergyPopupController energy, MainMenuController menu)
        {
            _play = play;
            _topPanel = topPanel;
            _balance = balance;
            _cost = cost;
            _minBet = minBet;
            _search = search;
            _energy = energy;
            _menu = menu;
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
                _energy.Open();
                return;
            }

            if (_balance.Coins < _minBet)
            {
                _menu.OpenShop();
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
