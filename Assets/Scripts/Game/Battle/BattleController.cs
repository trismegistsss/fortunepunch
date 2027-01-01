using System.Collections;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Leaderboards;
using com.FortunePunch.Slot;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace com.FortunePunch.Battle
{
    // Ход боя: раунды, ходы по очереди, таймер, ставка, бот и итог.
    public sealed class BattleController : MonoBehaviour
    {
        private const string MainScene = "Main";

        [SerializeField] private BattleView view;
        [SerializeField] private SlotMachine slot;

        private static readonly Color DamageColor = new(1f, 0.25f, 0.2f);
        private static readonly Color HealColor = new(0.35f, 0.9f, 0.3f);
        private static readonly Color ShieldColor = new(0.35f, 0.7f, 1f);

        private readonly System.Random _rng = new();
        private BattleConfig _config;
        private PlayerBalance _balance;
        private HeroRoster _roster;
        private Fighter _player;
        private Fighter _enemy;
        private int _bet;
        private bool _waitingSpin;
        private bool _spinRequested;
        private bool _paused;
        private bool _finished;

        public Fighter Player => _player;
        public Fighter Enemy => _enemy;

        public void Construct(BattleConfig config, PlayerBalance balance, HeroRoster roster, CharacterDatabase characters)
        {
            _config = config;
            _balance = balance;
            _roster = roster;

            var hero = roster.Selected;
            var level = roster.Level(hero);
            var opponent = BattleSetup.HasOpponent ? BattleSetup.Opponent
                : characters.characters[Random.Range(0, characters.characters.Count)];

            _player = Create("ВЫ", balance.Cups, hero, level, balance.Coins);
            _enemy = Create(BattleSetup.HasOpponent ? BattleSetup.OpponentName : Leaderboard.RandomFakeName(),
                BattleSetup.HasOpponent ? BattleSetup.OpponentCups : balance.Cups, opponent, level, balance.Coins);
            _bet = config.defaultBet;
        }

        private static Fighter Create(string name, int cups, CharacterConfig hero, int level, int coins)
        {
            var stats = hero.GetStats(level);
            return new Fighter { Name = name, Cups = cups, Hero = hero, Stats = stats, Hp = stats.hp, Coins = coins };
        }

        private void Start()
        {
            view.SpinClicked += OnSpin;
            view.BetUpClicked += () => SetBet(_bet + _config.betStep);
            view.BetDownClicked += () => SetBet(_bet - _config.betStep);
            view.BetMaxClicked += () => SetBet(_config.maxBet);
            view.BetMinClicked += () => SetBet(_config.minBet);
            view.MenuClicked += () => Pause(true);
            view.ExitCancelled += () => Pause(false);
            view.ExitConfirmed += Surrender;
            view.ContinueClicked += () => SceneManager.LoadScene(MainScene);

            view.player.Setup(_player, _config.freeSpinCharges);
            view.enemy.Setup(_enemy, _config.freeSpinCharges);
            view.SetControls(false);
            view.ShowTime(0f, _config.turnSeconds);
            SetBet(_bet);
            StartCoroutine(Run());
        }

        private void Update()
        {
            var back = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (back && !_finished) Pause(!_paused);
        }

        private bool CanBet(Fighter fighter) => fighter.Coins >= _config.minBet;

        // ставка не выше того, что есть на счёте
        private int Limit(int value, int coins) => Mathf.Max(_config.minBet,
            Mathf.Min(value, _config.maxBet, coins / _config.betStep * _config.betStep));

        private void SetBet(int value)
        {
            _bet = Limit(value, _player.Coins);
            view.ShowBet(_bet);
        }

        private void Pause(bool pause)
        {
            if (_finished) return;
            _paused = pause;
            view.ShowExit(pause);
        }

        private void OnSpin()
        {
            if (_waitingSpin && !_paused) _spinRequested = true;
        }

        private IEnumerator Run()
        {
            var rounds = _config.Rounds(_balance.Level);
            var playerFirst = _rng.Next(2) == 0;

            for (var round = 1; ; round++)
            {
                view.ShowRound(round, rounds);
                yield return Show(round >= rounds ? BattleBanner.FinalRound : BattleBanner.Round,
                    round >= rounds ? null : $"РАУНД {round}");

                for (var i = 0; i < 2; i++)
                {
                    var own = (i == 0) == playerFirst;
                    var side = own ? _player : _enemy;
                    var other = own ? _enemy : _player;
                    if (CanBet(side)) yield return Turn(own);
                    other.Shield = 0;       // щит держится до конца хода соперника
                    Redraw();
                    if (_player.Hp <= 0 || _enemy.Hp <= 0) break;
                }

                var broke = !CanBet(_player) && !CanBet(_enemy);
                if (_player.Hp <= 0 || _enemy.Hp <= 0 || broke || round >= rounds && CompareHealth() != 0) break;
            }

            yield return Finish(CompareHealth());
        }

        // сравниваются доли здоровья; целыми числами, чтобы равные доли были строго равны
        private int CompareHealth() =>
            ((long)_player.Hp * _enemy.Stats.hp).CompareTo((long)_enemy.Hp * _player.Stats.hp);

        private IEnumerator Turn(bool own)
        {
            var side = own ? _player : _enemy;
            var other = own ? _enemy : _player;
            var bet = 0;
            var free = false;

            yield return Show(own ? BattleBanner.PlayerTurn : BattleBanner.EnemyTurn);

            do
            {
                if (own) yield return WaitPlayer(free, bet);
                else yield return WaitBot();

                if (!free)
                {
                    bet = own ? _bet : BotBet(side.Coins);
                    if (own) _balance.TrySpend(CurrencyType.Coins, bet);
                    side.Coins = own ? _balance.Coins : side.Coins - bet;
                }

                view.ShowBet(bet);
                Redraw();

                var line = new SlotSymbolConfig[3];
                for (var i = 0; i < line.Length; i++) line[i] = slot.Config.RandomSymbol(_rng);
                var done = false;
                var result = default(SlotResult);
                slot.Spin(r => { result = r; done = true; }, line);
                while (!done) yield return null;

                var outcome = BattleLogic.Resolve(_config, side, other, result, line, bet, () => (float)_rng.NextDouble());
                if (outcome.Payout > 0)
                {
                    if (own) _balance.Add(CurrencyType.Coins, outcome.Payout);
                    side.Coins = own ? _balance.Coins : side.Coins + outcome.Payout;
                }

                yield return Present(own, outcome);
                free = outcome.FreeSpin;
            } while (free && _player.Hp > 0 && _enemy.Hp > 0);

            if (own) SetBet(_bet);
        }

        // фриспин идёт по прошлой ставке, менять её нельзя
        private IEnumerator WaitPlayer(bool free, int freeBet)
        {
            if (free) view.ShowBet(freeBet);
            else SetBet(_bet);

            view.SetControls(true);
            _waitingSpin = true;
            _spinRequested = false;

            var left = _config.turnSeconds;
            while (!_spinRequested && left > 0f)
            {
                if (!_paused) left -= Time.deltaTime;
                view.ShowTime(left, _config.turnSeconds);
                yield return null;
            }

            while (_paused) yield return null;
            _waitingSpin = false;
            view.SetControls(false);
            view.ShowTime(0f, _config.turnSeconds);
        }

        private IEnumerator WaitBot()
        {
            var left = 1f;
            while (left > 0f)
            {
                if (!_paused) left -= Time.deltaTime;
                yield return null;
            }
        }

        private int BotBet(int coins) => Limit(_config.botBets[_rng.Next(_config.botBets.Length)], coins);

        private IEnumerator Present(bool own, SpinOutcome outcome)
        {
            var side = own ? view.player : view.enemy;
            var other = own ? view.enemy : view.player;

            if (outcome.Miss) view.Float(own, "Промах", Color.white);
            if (outcome.Attack)
            {
                side.Play(outcome.Crit ? "attack2" : "attack1");
                yield return new WaitForSeconds(0.35f);
                other.Play("hurt");
                if (outcome.Absorbed > 0) view.Float(!own, $"Щит -{outcome.Absorbed}", ShieldColor);
                if (outcome.Damage > 0)
                    view.Float(!own, outcome.Crit ? $"КРИТ -{outcome.Damage}" : $"-{outcome.Damage}", DamageColor);
            }

            if (outcome.Shield > 0) view.Float(own, $"Щит +{outcome.Shield}", ShieldColor);
            if (outcome.Heal > 0) view.Float(own, $"+{outcome.Heal}", HealColor);
            if (outcome.FreeSpin) view.Float(own, "ФРИСПИН!", Color.yellow);

            Redraw();
            yield return new WaitForSeconds(0.9f);
        }

        private void Redraw()
        {
            view.player.Show(_player, _config.freeSpinCharges);
            view.enemy.Show(_enemy, _config.freeSpinCharges);
        }

        private IEnumerator Show(BattleBanner banner, string title = null)
        {
            while (_paused) yield return null;
            var sequence = view.Banner(banner, title);
            yield return new WaitForSeconds(sequence.Duration(false));
        }

        // result: > 0 победа, < 0 поражение, 0 ничья
        private IEnumerator Finish(int result)
        {
            _finished = true;
            view.ShowExit(false);
            view.SetControls(false);

            if (result != 0)
            {
                var winner = result > 0 ? view.player : view.enemy;
                var loser = result > 0 ? view.enemy : view.player;
                winner.Play("win", false);
                loser.Play((result > 0 ? _enemy : _player).Hp <= 0 ? "death" : "lose", false);
            }

            var reward = Grant(result);
            _player.Coins = _balance.Coins;
            Redraw();
            var title = result > 0 ? "ПОБЕДА" : result < 0 ? "ПОРАЖЕНИЕ" : "НИЧЬЯ";
            if (result != 0) yield return Show(result > 0 ? BattleBanner.Victory : BattleBanner.Defeat);
            else yield return new WaitForSeconds(0.8f);

            view.ShowResult(title, $"Монеты +{reward.coins}\nОпыт игрока +{reward.playerExperience}\n" +
                $"Опыт героя +{reward.heroExperience}\nКубки {reward.cups:+0;-0;0}");
        }

        private BattleReward Grant(int result)
        {
            var reward = result > 0 ? _config.victory : result < 0 ? _config.defeat : _config.draw;
            _balance.Add(CurrencyType.Coins, reward.coins);
            _balance.AddExperience(reward.playerExperience);
            _roster.AddExperience(_player.Hero, reward.heroExperience);
            _balance.AddCups(reward.cups);
            Leaderboard.Report(LeaderboardType.Rating, _balance.Cups);
            return reward;
        }

        // выход из боя - поражение; энергия и ставки не возвращаются
        private void Surrender()
        {
            if (_finished) return;
            _finished = true;
            StopAllCoroutines();
            Grant(-1);
            SceneManager.LoadScene(MainScene);
        }
    }
}
