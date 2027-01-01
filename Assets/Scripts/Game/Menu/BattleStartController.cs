using System;
using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Кнопка START: вход в бой стоит энергии. Не хватает - остаёмся на месте.
    public sealed class BattleStartController : IInitializable, IDisposable
    {
        private const string BattleScene = "Battle";

        private readonly Button _play;
        private readonly TopPanelView _topPanel;
        private readonly PlayerBalance _balance;
        private readonly int _cost;
        private bool _loading;

        public BattleStartController(Button play, TopPanelView topPanel, PlayerBalance balance, int cost)
        {
            _play = play;
            _topPanel = topPanel;
            _balance = balance;
            _cost = cost;
        }

        public void Initialize() => _play.onClick.AddListener(OnPlay);

        public void Dispose()
        {
            if (_play != null) _play.onClick.RemoveListener(OnPlay);
        }

        private void OnPlay()
        {
            if (_loading) return;               // второе нажатие не должно списать энергию ещё раз
            if (!_balance.TrySpendEnergy(_cost))
            {
                _topPanel.ShakeEnergy();
                return;
            }

            _loading = true;
            SceneManager.LoadScene(BattleScene);
        }
    }
}
