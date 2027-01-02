using System.Collections;
using System.Collections.Generic;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Data;
using com.FortunePunch.Leaderboards;
using com.FortunePunch.Progress;
using com.FortunePunch.Skills;
using com.FortunePunch.UI;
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
        private SkillInventory _skills;
        private TaskService _tasks;
        private List<string> _perks;
        private readonly HashSet<string> _usedPerks = new();
        private string _targeting;          // ждём выбор барабана для этого умения
        private string _reroll;             // выбранный переспин после остановки
        private int _rerollReel;
        private bool _afterStop;
        private int _bonusSpins;            // вращения, добавленные усилителем

        public Fighter Player => _player;
        public Fighter Enemy => _enemy;

        public void Construct(BattleConfig config, PlayerBalance balance, HeroRoster roster, CharacterDatabase characters,
            SkillInventory skills, TaskService tasks)
        {
            _tasks = tasks;
            _skills = skills;
            _perks = skills.Loadout();
            _config = config;
            _balance = balance;
            _roster = roster;

            var hero = roster.Selected;
            var level = roster.Level(hero);
            var opponent = BattleSetup.HasOpponent ? BattleSetup.Opponent
                : characters.characters[Random.Range(0, characters.characters.Count)];

            var stars = roster.Stars(hero);     // соперник той же силы: уровень и звёзды ваши
            _player = Create("ВЫ", balance.Cups, hero, roster.Stats(hero, level, stars), balance.Gems);
            _enemy = Create(BattleSetup.HasOpponent ? BattleSetup.OpponentName : Leaderboard.RandomFakeName(),
                BattleSetup.HasOpponent ? BattleSetup.OpponentCups : balance.Cups, opponent,
                roster.Stats(opponent, level, stars), balance.Gems);
            Equip(_player, skills.Booster(hero.id, level));
            Equip(_enemy, skills.Catalog.DefaultBooster(opponent.id, level));
            _bet = config.defaultBet;
            _betLimit = config.maxBet;
            _rule = config.Rule(balance.Level);
        }

        private void Equip(Fighter fighter, string booster)
        {
            fighter.Booster = booster;
            fighter.ChargeMax = _config.tables.boosters.Find(b => b.id == booster).charge;
        }

        private static Fighter Create(string name, int cups, CharacterConfig hero, CharacterStats stats, int gems)
        {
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

            view.BoosterClicked += OnBooster;
            view.PerkClicked += OnPerk;
            view.ReelClicked += OnReel;
            view.player.Setup(_player, _player.ChargeMax);
            view.enemy.Setup(_enemy, _enemy.ChargeMax);
            RefreshSkills();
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
            if (!_waitingSpin || _paused) return;
            CancelTargeting();
            _spinRequested = true;
        }

        private void OnBooster()
        {
            if (!_waitingSpin || _paused || _afterStop || !SkillRules.BoosterReady(_player)) return;
            Choose(_player.Booster);
        }

        private void OnPerk(int index)
        {
            if (!_waitingSpin || _paused || index >= _perks.Count || !PerkUsable(_perks[index])) return;
            Choose(_perks[index]);
        }

        private void Choose(string id)
        {
            if (!SkillRules.NeedsReel(id))
            {
                CancelTargeting();
                Use(id, 0);
                return;
            }

            _targeting = id;
            view.ShowTargets(true);
            view.ShowHint("Выберите барабан");
        }

        private void OnReel(int reel)
        {
            if (_targeting == null || _paused) return;
            var id = _targeting;
            CancelTargeting();
            Use(id, reel);
        }

        private void CancelTargeting()
        {
            _targeting = null;
            view.ShowTargets(false);
        }

        private void Use(string id, int reel)
        {
            if (id != _player.Booster)
            {
                _usedPerks.Add(id);
                _skills.Consume(id);
                _tasks.Track(TaskMetric.Perks);
            }
            else _tasks.Track(TaskMetric.Boosters);

            var title = id == _player.Booster ? _skills.Catalog.Booster(id).title : _skills.Catalog.Perk(id).title;
            view.ShowHint(title);
            if (_afterStop)
            {
                _reroll = id;
                _rerollReel = reel;
                _spinRequested = true;
            }
            else _bonusSpins += SkillRules.Activate(_player, id, reel);

            Redraw();
            RefreshSkills();
        }

        // перед вращением доступны обычные перки, после остановки - только переспины
        private bool PerkUsable(string id)
        {
            if (_usedPerks.Contains(id) || SkillRules.AfterStop(id) != _afterStop) return false;
            return !SkillRules.NeedsPrevious(id) || _player.Previous != null;
        }

        private void RefreshSkills()
        {
            var booster = _skills.Catalog.Booster(_player.Booster);
            view.ShowBooster(booster.icon, _waitingSpin && !_afterStop && SkillRules.BoosterReady(_player),
                _player.Armed.FindIndex(a => a.id == _player.Booster) >= 0);
            for (var i = 0; i < view.PerkSlots; i++)
            {
                var id = i < _perks.Count ? _perks[i] : null;
                view.ShowPerk(i, id == null ? null : _skills.Catalog.Perk(id).icon,
                    id != null && _waitingSpin && PerkUsable(id),
                    id != null && _player.Armed.FindIndex(a => a.id == id) >= 0);
            }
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

        // ход: несколько вращений под один таймер; тройка возвращает вращение
        private IEnumerator Turn(bool own, int roundsAfter)
        {
            var side = own ? _player : _enemy;
            var other = own ? _enemy : _player;
            var spins = _rule.spins;
            var left = spins;
            _turnLeft = _config.turnSeconds;
            _bonusSpins = 0;
            view.ShowSteps(own, left, spins);

            yield return Show(own ? BattleBanner.PlayerTurn : BattleBanner.EnemyTurn);

            while (left > 0 && CanBet(side) && _player.Hp > 0 && _enemy.Hp > 0)
            {
                var limit = _config.MaxBet(side.Gems, left + spins * roundsAfter);
                if (own)
                {
                    _betLimit = limit;
                    yield return WaitPlayer();
                    if (!_spinRequested) break;      // время вышло: остальные вращения сгорают
                    left += _bonusSpins;
                    _bonusSpins = 0;
                }
                else
                {
                    yield return WaitBot();
                    left += SkillRules.UseBooster(side, _rng);
                    Redraw();
                }

                var roll = SkillRules.Roll(slot.Config, side, _rng);
                var bet = roll.Altered ? 0
                    : own ? _bet : Mathf.Clamp(_config.botBets[_rng.Next(_config.botBets.Length)], _config.minBet, limit);
                if (own) _balance.TrySpend(CurrencyType.Gems, bet);
                side.Gems = own ? _balance.Gems : side.Gems - bet;
                left--;
                view.ShowSteps(own, left, Mathf.Max(spins, left));

                view.ShowBet(bet);
                view.ShowHint(roll.Altered ? "Без ставки: линию изменило умение" : "");
                if (own) RefreshSkills();
                Redraw();

                var line = roll.Line;
                var result = default(SlotResult);
                yield return Spin(line, r => result = r);
                var paid = bet * result.Multiplier;     // выплата всегда по первой линии

                if (own)
                {
                    yield return WaitReroll();
                    if (_reroll != null)
                    {
                        line = SkillRules.Reroll(slot.Config, line, _reroll, _rerollReel, _rng);
                        yield return Spin(line, r => result = r);
                    }
                }

                var outcome = BattleLogic.Resolve(_config, side, other, result, line,
                    roll.Altered ? _config.defaultBet : bet, _config.DamageCoefficient(spins) * roll.Power,
                    () => (float)_rng.NextDouble(), !roll.Altered);
                side.Previous = line;
                if (own) TrackSpin(result, line, outcome);
                if (paid > 0)
                {
                    if (own) _balance.Add(CurrencyType.Gems, paid);
                    side.Gems = own ? _balance.Gems : side.Gems + paid;
                }

                if (result.WinType == SlotWinType.Triple && left < spins) view.ShowSteps(own, ++left, spins);

                view.ShowHint("");
                yield return Present(own, outcome);
            }

            view.ShowTime(0f, _config.turnSeconds);
        }

        private IEnumerator Spin(SlotSymbolConfig[] line, System.Action<SlotResult> done)
        {
            var stopped = false;
            slot.Spin(r =>
            {
                done(r);
                stopped = true;
            }, line);
            while (!stopped) yield return null;
        }

        private IEnumerator WaitPlayer()
        {
            SetBet(_bet);
            view.SetControls(true);
            _waitingSpin = true;
            _spinRequested = false;
            RefreshSkills();

            while (!_spinRequested && _turnLeft > 0f)
            {
                if (!_paused) _turnLeft -= Time.deltaTime;
                view.ShowTime(_turnLeft, _config.turnSeconds);
                yield return null;
            }

            while (_paused) yield return null;
            _waitingSpin = false;
            CancelTargeting();
            view.SetControls(false);
            RefreshSkills();
        }

        // окно после остановки барабанов: молот или перемешивание; SPIN - оставить как есть
        private IEnumerator WaitReroll()
        {
            _reroll = null;
            _afterStop = true;
            if (!_perks.Exists(PerkUsable))
            {
                _afterStop = false;
                yield break;
            }

            view.SetControls(false);
            view.SetSpin(true);
            view.ShowHint("Переспин? SPIN - оставить");
            _waitingSpin = true;
            _spinRequested = false;
            RefreshSkills();

            var wait = _config.rerollSeconds;
            while (!_spinRequested && (wait > 0f || _targeting != null))
            {
                if (!_paused) wait -= Time.deltaTime;
                if (!_paused && _targeting != null && wait < -_config.rerollSeconds) CancelTargeting();
                yield return null;
            }

            while (_paused) yield return null;
            _waitingSpin = false;
            _afterStop = false;
            CancelTargeting();
            view.SetSpin(false);
            view.ShowHint("");
            RefreshSkills();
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
            Redraw();
            yield return new WaitForSeconds(0.9f);
        }

        private void Redraw()
        {
            view.player.Show(_player, _player.ChargeMax);
            view.enemy.Show(_enemy, _enemy.ChargeMax);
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
            if (result != 0) yield return Show(result > 0 ? BattleBanner.Victory : BattleBanner.Defeat);
            else yield return new WaitForSeconds(0.8f);

            view.ShowResult(new ResultData
            {
                Outcome = result,
                Hero = _player.Hero,
                Gems = reward.gems,
                Coins = reward.coins,
                PlayerExperience = reward.playerExperience,
                HeroExperience = reward.heroExperience,
                Cups = trophies,
                Cards = reward.heroCards,
                RestMinutes = (int)System.Math.Ceiling(rest.TotalMinutes)
            });
        }

        // что из этого вращения идёт в задания
        private void TrackSpin(SlotResult result, SlotSymbolConfig[] line, SpinOutcome outcome)
        {
            var own = 0;
            var chips = 0;
            foreach (var symbol in line)
            {
                if (symbol == _player.Hero.chip) own++;
                if (symbol.id.StartsWith("chip_")) chips++;
            }

            _tasks.Track(TaskMetric.OwnChips, own);
            _tasks.Track(TaskMetric.Chips, chips);
            if (outcome.Crit && outcome.Attack) _tasks.Track(TaskMetric.Crits);
            _tasks.Track(TaskMetric.Damage, outcome.Damage);
            if (!result.IsWin) return;

            _tasks.Track(TaskMetric.WinningSpins);
            _tasks.Track(TaskMetric.Symbols, result.WinType == SlotWinType.Pair ? 2 : 3);
            if (result.WinType == SlotWinType.Triple) _tasks.Track(TaskMetric.Triples);
            if (result.WinType == SlotWinType.Mix) _tasks.Track(TaskMetric.Mixes);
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
            _roster.AddCards(_player.Hero, reward.heroCards);
            _balance.AddCups(trophies);
            _tasks.TrackMatch(_player.Hero, result > 0, trophies, reward.coins);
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
