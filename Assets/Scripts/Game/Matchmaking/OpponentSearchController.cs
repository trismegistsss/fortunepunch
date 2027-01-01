using System;
using System.Collections.Generic;
using System.Linq;
using com.FortunePunch.Balance;
using com.FortunePunch.Battle;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Heroes;
using com.FortunePunch.Leaderboards;
using UnityEngine;
using Random = UnityEngine.Random;

namespace com.FortunePunch.Matchmaking
{
    // Процесс поиска соперника (имитация, по образцу MatchmakingScreen из Sixseventris). Соперник берётся из таблицы
    // рейтинга, героя получает случайного. Энергия списывается только при входе в бой - отмена бесплатна.
    public sealed class OpponentSearchController : IInitializable, ITickable, IDisposable
    {
        private const float MinSearch = 2f;        // из них около секунды окно только собирается
        private const float MaxSearch = 4f;
        private const int TrophiesPerDivision = 200;
        private const int ClosestOpponents = 3;

        private static readonly string[] Leagues =
            { "БРОНЗОВАЯ ЛИГА", "СЕРЕБРЯНАЯ ЛИГА", "ЗОЛОТАЯ ЛИГА", "АЛМАЗНАЯ ЛИГА", "ЛЕГЕНДАРНАЯ ЛИГА" };
        private static readonly string[] Divisions = { "III", "II", "I" };

        private readonly OpponentSearchView _view;
        private readonly HeroRoster _roster;
        private readonly CharacterDatabase _characters;
        private readonly PlayerBalance _balance;
        private readonly int _cost;

        private Action _enterBattle;
        private List<LeaderboardEntry> _entries;
        private FighterData _player;
        private FighterData _opponent;
        private float _elapsed;
        private float _searchTime;
        private bool _searching;
        private int _session;        // ответы таблицы от закрытого окна не должны попадать в новое

        public OpponentSearchController(OpponentSearchView view, HeroRoster roster, CharacterDatabase characters,
            PlayerBalance balance, int cost)
        {
            _view = view;
            _roster = roster;
            _characters = characters;
            _balance = balance;
            _cost = cost;
        }

        public void Initialize()
        {
            _view.CancelClicked += Cancel;
            _view.ReadyClicked += Fight;
        }

        public void Dispose()
        {
            _view.CancelClicked -= Cancel;
            _view.ReadyClicked -= Fight;
            _session++;
        }

        public void Open(Action enterBattle)
        {
            _enterBattle = enterBattle;
            _entries = null;
            _elapsed = 0f;
            _searchTime = Random.Range(MinSearch, MaxSearch);
            _searching = true;
            var session = ++_session;

            _player = new FighterData { Name = "ВЫ", Portrait = _roster.Selected.icon, Trophies = _balance.Cups };
            _view.Open(_player, _balance.Coins, _balance.Energy, _balance.MaxEnergy);
            ShowLeague(_player.Trophies);

            Leaderboard.LoadProfiles(list =>
            {
                if (session != _session || list == null) return;
                _entries = list;
            });
        }

        public void Tick()
        {
            if (!_searching) return;

            _elapsed += Time.deltaTime;
            _view.ShowElapsed(_elapsed);
            if (_elapsed < _searchTime) return;

            _searching = false;
            _opponent = PickOpponent();
            _view.Reveal(_opponent);
        }

        private FighterData PickOpponent()
        {
            // герой той же или соседней редкости
            var rarity = (int)_roster.Selected.rarity;
            var heroes = _characters.characters.Where(h => Mathf.Abs((int)h.rarity - rarity) <= 1).ToList();
            var hero = heroes[Random.Range(0, heroes.Count)];
            var opponent = new FighterData { Portrait = hero.icon, Hero = hero };

            // «игрока вашего уровня»: один из ближайших по кубкам
            var close = _entries?.Where(e => !e.isPlayer)
                .OrderBy(e => Mathf.Abs(e.score - _player.Trophies)).Take(ClosestOpponents).ToList();
            if (close != null && close.Count > 0)
            {
                var entry = close[Random.Range(0, close.Count)];
                opponent.Name = entry.name;
                opponent.Trophies = entry.score;
            }

            // таблица не успела ответить или в ней никого
            if (string.IsNullOrEmpty(opponent.Name))
            {
                opponent.Name = Leaderboard.RandomFakeName();
                opponent.Trophies = Mathf.Max(0, _player.Trophies + Random.Range(-50, 51));
            }

            return opponent;
        }

        private void ShowLeague(int trophies)
        {
            var step = Mathf.Clamp(trophies / TrophiesPerDivision, 0, Leagues.Length * Divisions.Length - 1);
            var league = step / Divisions.Length;
            _view.ShowLeague(league, Leagues[league], Divisions[step % Divisions.Length]);
        }

        private void Fight()
        {
            var session = _session;
            _view.PlayVersus(() =>
            {
                if (session != _session) return;
                if (!_balance.TrySpendEnergy(_cost))
                {
                    Cancel();
                    return;
                }

                BattleSetup.Set(_opponent.Hero, _opponent.Name, _opponent.Trophies);
                _enterBattle?.Invoke();
            });
        }

        private void Cancel()
        {
            _session++;
            _searching = false;
            _view.Close();
        }
    }
}
