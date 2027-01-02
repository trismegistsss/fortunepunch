using System.Collections;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Data;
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
        private int _betLimit;
        private float _turnLeft;
        private BattleRule _rule;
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

            _player = Create("ВЫ", balance.Cups, hero, level, balance.Gems);
            _enemy = Create(BattleSetup.HasOpponent ? BattleSetup.OpponentName : Leaderboard.RandomFakeName(),
                BattleSetup.HasOpponent ? BattleSetup.OpponentCups : balance.Cups, opponent, level, balance.Gems);
            _bet = config.defaultBet;
            _betLimit = config.maxBet;
            _rule = config.Rule(balance.Level);
        }

        private static Fighter Create(string name, int cups, CharacterConfig hero, int level, int gems)
        {
            var stats = hero.GetStats(level);
            return new Fighter { Name = name, Cups = cups, Hero = hero, Stats = stats, Hp = stats.hp, Gems = gems };
        }

        private void Start()
        {
            view.SpinClicked += OnSpin;
            view.BetUpClicked += () => SetBet(_bet + _config.betStep);
            view.BetDownClicked += () => SetBet(_bet - _config.betStep);
            view.BetMaxClicked += () => SetBet(_betLimit);
            view.BetMinClicked += () => SetBet(_config.minBet);
            view.MenuClicked += () => Pause(true);
            view.ExitCancelled += () => Pause(false);
            view.ExitConfirmed += Surrender;
            view.ContinueClicked += () => SceneManager.LoadScene(MainScene);

            view.player.Setup(_player, _config.freeSpinCharges);
            view.enemy.Setup(_enemy, _config.freeSpinCharges);
            view.SetControls(false);
            view.ShowTime(0f, _config.turnSeconds);
            view.ShowSteps(true, _rule.spins, _rule.spins);
            view.ShowSteps(false, _rule.spins, _rule.spins);
            SetBet(_bet);
            StartCoroutine(Run());
        }

        private void Update()
        {
            var back = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (back && !_finished) Pause(!_paused);
        }

        private bool CanBet(Fighter fighter) => fighter.Gems >= _config.minBet;

        private void SetBet(int value)
        {
            _bet = Mathf.Clamp(value, _config.minBet, _betLimit);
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
            var rounds = _rule.rounds;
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
                    if (CanBet(side)) yield return Turn(own, Mathf.Max(0, rounds - round));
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

        // ход: несколько вращений под один таймер; тройка возвращает вращение, фриспин его не тратит
        private IEnumerator Turn(bool own, int roundsAfter)
        {
            var side = own ? _player : _enemy;
            var other = own ? _enemy : _player;
            var spins = _rule.spins;
            var left = spins;
            var bet = 0;
            var free = false;
            _turnLeft = _config.turnSeconds;
            view.ShowSteps(own, left, spins);

            yield return Show(own ? BattleBanner.PlayerTurn : BattleBanner.EnemyTurn);

            while ((free || left > 0 && CanBet(side)) && _player.Hp > 0 && _enemy.Hp > 0)
            {
                var limit = _config.MaxBet(side.Gems, left + spins * roundsAfter);
                if (own)
                {
                    if (!free) _betLimit = limit;
                    yield return WaitPlayer(free, bet);
                    if (!_spinRequested) break;      // время вышло: остальные вращения сгорают
                }
                else yield return WaitBot();

                if (!free)
                {
                    bet = own ? _bet : Mathf.Clamp(_config.botBets[_rng.Next(_config.botBets.Length)], _config.minBet, limit);
                    if (own) _balance.TrySpend(CurrencyType.Gems, bet);
                    side.Gems = own ? _balance.Gems : side.Gems - bet;
                    view.ShowSteps(own, --left, spins);
                }

                view.ShowBet(bet);
                Redraw();

                var line = new SlotSymbolConfig[3];
                for (var i = 0; i < line.Length; i++) line[i] = slot.Config.RandomSymbol(_rng);
                var done = false;
                var result = default(SlotResult);
                slot.Spin(r => { result = r; done = true; }, line);
                while (!done) yield return null;

                var outcome = BattleLogic.Resolve(_config, side, other, result, line, bet,
                    _config.DamageCoefficient(spins), () => (float)_rng.NextDouble());
                if (outcome.Payout > 0)
                {
                    if (own) _balance.Add(CurrencyType.Gems, outcome.Payout);
                    side.Gems = own ? _balance.Gems : side.Gems + outcome.Payout;
                }

                if (result.WinType == SlotWinType.Triple && left < spins) view.ShowSteps(own, ++left, spins);

                yield return Present(own, outcome);
                free = outcome.FreeSpin;
            }

            view.ShowTime(0f, _config.turnSeconds);
        }

        // фриспин идёт по прошлой ставке, менять её нельзя
        private IEnumerator WaitPlayer(bool free, int freeBet)
        {
            if (free) view.ShowBet(freeBet);
            else SetBet(_bet);

            view.SetControls(true);
            _waitingSpin = true;
            _spinRequested = false;

            while (!_spinRequested && _turnLeft > 0f)
            {
                if (!_paused) _turnLeft -= Time.deltaTime;
                view.ShowTime(_turnLeft, _config.turnSeconds);
                yield return null;
            }

            while (_paused) yield return null;
            _waitingSpin = false;
            view.SetControls(false);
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

            var trophies = BattleLogic.TrophyDelta(_config.tables, result, _balance.Cups, _enemy.Cups);
            var reward = Grant(result, trophies, out var rest);
            _player.Gems = _balance.Gems;
            Redraw();
            var title = result > 0 ? "ПОБЕДА" : result < 0 ? "ПОРАЖЕНИЕ" : "НИЧЬЯ";
            if (result != 0) yield return Show(result > 0 ? BattleBanner.Victory : BattleBanner.Defeat);
            else yield return new WaitForSeconds(0.8f);

            var text = $"Кристаллы +{reward.gems}\nМонеты +{reward.coins}\nОпыт игрока +{reward.playerExperience}\n" +
                       $"Опыт героя +{reward.heroExperience}\nКубки {trophies:+0;-0;0}";
            if (rest > System.TimeSpan.Zero) text += $"\nГерой отдыхает {(int)rest.TotalMinutes} мин";
            view.ShowResult(title, text);
        }

        private BattleReward Grant(int result, int trophies, out System.TimeSpan rest, bool surrender = false)
        {
            var reward = result > 0 ? _config.victory : result < 0 ? _config.defeat : _config.draw;
            if (surrender) reward.gems = 0;     // иначе кристаллы можно набирать выходами из боя
            // герой отдыхает только после поражения
            rest = result < 0
                ? _roster.StartRecovery(_player.Hero, _config.tables.recovery[(int)_player.Hero.rarity].seconds)
                : System.TimeSpan.Zero;
            _balance.Add(CurrencyType.Gems, reward.gems);
            _balance.Add(CurrencyType.Coins, reward.coins);
            _balance.AddExperience(reward.playerExperience);
            _roster.AddExperience(_player.Hero, reward.heroExperience);
            _balance.AddCups(trophies);
            Leaderboard.Report(LeaderboardType.Rating, _balance.Cups);
            return reward;
        }

        // выход из боя - поражение; ставки не возвращаются
        private void Surrender()
        {
            if (_finished) return;
            _finished = true;
            StopAllCoroutines();
            Grant(-1, BattleLogic.TrophyDelta(_config.tables, -1, _balance.Cups, _enemy.Cups), out _, true);
            SceneManager.LoadScene(MainScene);
        }
    }
}
