using System;
using System.Text;
using com.FortunePunch.Battle;
using com.FortunePunch.Characters;
using com.FortunePunch.Skills;
using com.FortunePunch.Slot;
using UnityEditor;
using UnityEngine;

namespace com.FortunePunch.EditorTools
{
    // Прогоняет много боёв по правилам BattleController без сцены: длина боя, нокауты, расход кристаллов.
    public static class BattleSimulator
    {
        private const int Battles = 4000;

        [MenuItem("FortunePunch/Simulate Battles")]
        public static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Configs/Balance/BattleConfig.asset");
            var slot = AssetDatabase.LoadAssetAtPath<SlotConfig>("Assets/Configs/Slot/SlotConfig.asset");
            var heroes = AssetDatabase.LoadAssetAtPath<CharacterDatabase>("Assets/Configs/Characters/CharacterDatabase.asset");
            _catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/Configs/SkillCatalog.asset");
            var report = new StringBuilder("[Simulator] зеркальные бои; оба включают усилитель, когда шкала полна\n");

            foreach (var playerLevel in new[] { 1, 4, 7 })
            foreach (var bet in new[] { 10, 50, 100 })
                report.AppendLine(Series(config, slot, heroes, playerLevel, bet, 1));

            // прокачанные герои: параметры из таблиц растут неравномерно, бои меняют длину
            foreach (var heroLevel in new[] { 20, 60, 100 })
                report.AppendLine(Series(config, slot, heroes, 4, 50, heroLevel));

            Debug.Log(report.ToString());
        }

        private static string Series(BattleConfig config, SlotConfig slot, CharacterDatabase heroes, int playerLevel,
            int wanted, int heroLevel)
        {
            var rng = new System.Random(12345);
            var rule = config.Rule(playerLevel);
            long knockouts = 0, firstWins = 0, draws = 0, rounds = 0, spinsDone = 0, staked = 0, paid = 0;

            for (var battle = 0; battle < Battles; battle++)
            {
                var hero = heroes.characters[rng.Next(heroes.characters.Count)];
                var sides = new[] { Create(config, hero, heroLevel), Create(config, hero, heroLevel) };
                int round;
                for (round = 1; round <= rule.rounds + 10; round++)
                {
                    for (var turn = 0; turn < 2; turn++)
                    {
                        var side = sides[turn];
                        var other = sides[1 - turn];
                        var left = rule.spins;
                        while (left > 0 && side.Gems >= config.minBet && side.Hp > 0 && other.Hp > 0)
                        {
                            var limit = config.MaxBet(side.Gems, left + rule.spins * Mathf.Max(0, rule.rounds - round));
                            left += SkillRules.UseBooster(side, rng);
                            var roll = SkillRules.Roll(slot, side, rng);
                            var bet = roll.Altered ? 0 : Mathf.Clamp(wanted, config.minBet, limit);
                            side.Gems -= bet;
                            staked += bet;
                            left--;

                            var result = SlotEvaluator.Evaluate(slot, roll.Line);
                            var outcome = BattleLogic.Resolve(config, side, other, result, roll.Line,
                                roll.Altered ? config.defaultBet : bet,
                                config.DamageCoefficient(rule.spins) * roll.Power, () => (float)rng.NextDouble(),
                                !roll.Altered);
                            side.Previous = roll.Line;
                            var payout = roll.Altered ? 0 : outcome.Payout;
                            side.Gems += payout;
                            paid += payout;
                            spinsDone++;
                            if (result.WinType == SlotWinType.Triple && left < rule.spins) left++;
                        }

                        other.Shield = 0;
                        if (sides[0].Hp <= 0 || sides[1].Hp <= 0) break;
                    }

                    var compare = Share(sides[0]).CompareTo(Share(sides[1]));
                    if (sides[0].Hp <= 0 || sides[1].Hp <= 0 || round >= rule.rounds && compare != 0) break;
                }

                rounds += Math.Min(round, rule.rounds + 10);
                if (sides[0].Hp <= 0 || sides[1].Hp <= 0) knockouts++;
                var final = Share(sides[0]).CompareTo(Share(sides[1]));
                if (final > 0) firstWins++;
                else if (final == 0) draws++;
            }

            return $"герой {heroLevel} ур., игрок {playerLevel} ({rule.rounds}x{rule.spins}), ставка {wanted}: раундов {(double)rounds / Battles:0.00}, " +
                   $"нокаутов {100.0 * knockouts / Battles:0}%, победы первого {100.0 * firstWins / Battles:0}%, " +
                   $"ничьих {100.0 * draws / Battles:0.0}%, вращений {(double)spinsDone / Battles / 2:0.0}, " +
                   $"возврат ставки {100.0 * paid / staked:0}%, " +
                   $"чистый доход кристаллов за бой {(double)(paid - staked) / Battles / 2:+0;-0;0}";
        }

        private static float Share(Fighter fighter) => (float)fighter.Hp / fighter.Stats.hp;

        private static SkillCatalog _catalog;

        private static Fighter Create(BattleConfig config, CharacterConfig hero, int level)
        {
            var stats = hero.GetStats(level);
            var booster = _catalog.DefaultBooster(hero.id, level);
            return new Fighter
            {
                Hero = hero, Stats = stats, Hp = stats.hp, Gems = 1000, Booster = booster,
                ChargeMax = config.tables.boosters.Find(b => b.id == booster).charge
            };
        }
    }
}
