using System;
using com.FortunePunch.Characters;
using com.FortunePunch.Data;
using com.FortunePunch.Slot;
using UnityEngine;

namespace com.FortunePunch.Battle
{
    public sealed class Fighter
    {
        public string Name;
        public int Cups;
        public CharacterConfig Hero;
        public CharacterStats Stats;
        public int Hp;
        public int Shield;
        public int Charges;      // прогресс до фриспина
        public int Gems;         // у игрока - его счёт, у бота - запас на бой
    }

    public struct SpinOutcome
    {
        public int Payout;
        public bool Attack;
        public int Damage;       // снято здоровья
        public int Absorbed;     // поглощено щитом
        public bool Crit;
        public int Shield;
        public int Heal;
        public bool FreeSpin;

        public bool Miss => Payout == 0;
    }

    // Что даёт выпавшая линия. Не зависит от сцены и UI.
    public static class BattleLogic
    {
        private const string Shield = "shield";
        private const string Heart = "heart";
        private const string Swords = "swords";
        private const string BattleSet = "battle_set";

        public static SpinOutcome Resolve(BattleConfig config, Fighter attacker, Fighter defender, SlotResult result,
            SlotSymbolConfig[] line, int bet, float coefficient, Func<float> random01)
        {
            var outcome = new SpinOutcome();
            var chip = attacker.Hero.chip;
            AddCharges(config, attacker, line, chip, ref outcome);
            if (!result.IsWin) return outcome;

            outcome.Payout = bet * result.Multiplier;
            var power = attacker.Stats.attack * result.Multiplier * (0.5f + bet / 100f) * coefficient;
            var symbol = result.Symbol != null ? result.Symbol.id : null;

            if (result.WinType == SlotWinType.Mix && result.MixId == BattleSet)
            {
                var third = Mathf.CeilToInt(power / 3f);
                Hit(config, attacker, defender, third, false, random01, ref outcome);
                AddShield(attacker, third, ref outcome);
                AddHeal(attacker, third, ref outcome);
            }
            else if (symbol == Shield)
                AddShield(attacker, Mathf.RoundToInt(power), ref outcome);
            else if (symbol == Heart)
                AddHeal(attacker, Mathf.RoundToInt(power / 2f), ref outcome);
            else
            {
                var own = chip != null && (result.Symbol == chip ||
                          result.WinType == SlotWinType.Mix && Array.IndexOf(line, chip) >= 0);
                if (own) power *= config.ownChipBonus;
                var sureCrit = symbol == Swords && result.WinType == SlotWinType.Triple;
                Hit(config, attacker, defender, power, sureCrit, random01, ref outcome);
            }

            return outcome;
        }

        // номер лиги по порядку в трофейной дороге (Malstones.csv)
        public static int League(GameTables tables, int trophies)
        {
            var league = -1;
            var reached = 0;
            string name = null;
            foreach (var step in tables.trophyRoad)
            {
                if (step.league != name)
                {
                    name = step.league;
                    league++;
                }

                if (trophies >= step.trophies) reached = league;
            }

            return reached;
        }

        // result: > 0 победа, < 0 поражение, 0 ничья (трофеи не меняются)
        public static int TrophyDelta(GameTables tables, int result, int playerTrophies, int enemyTrophies)
        {
            if (result == 0) return 0;
            var difference = Mathf.Clamp(League(tables, enemyTrophies) - League(tables, playerTrophies), -2, 2);
            var key = result > 0 ? "win" : "lose";
            return tables.trophies.Find(r => r.result == key && r.enemyLeague == difference).trophy;
        }

        // каждый символ цвета героя на линии - деление, даже без выигрыша
        private static void AddCharges(BattleConfig config, Fighter fighter, SlotSymbolConfig[] line,
            SlotSymbolConfig chip, ref SpinOutcome outcome)
        {
            if (chip == null) return;
            foreach (var symbol in line)
                if (symbol == chip) fighter.Charges++;

            if (fighter.Charges < config.freeSpinCharges) return;
            fighter.Charges = 0;
            outcome.FreeSpin = true;
        }

        private static void Hit(BattleConfig config, Fighter attacker, Fighter defender, float power, bool sureCrit,
            Func<float> random01, ref SpinOutcome outcome)
        {
            var damage = power * 100f / (100f + defender.Stats.armor);
            outcome.Crit = sureCrit || random01() * 100f < attacker.Stats.critChance;
            if (outcome.Crit) damage *= config.critMultiplier;

            var total = Mathf.Max(1, Mathf.RoundToInt(damage));
            outcome.Attack = true;
            outcome.Absorbed = Mathf.Min(defender.Shield, total);
            defender.Shield -= outcome.Absorbed;
            outcome.Damage = Mathf.Min(defender.Hp, total - outcome.Absorbed);
            defender.Hp -= outcome.Damage;
        }

        private static void AddShield(Fighter fighter, int amount, ref SpinOutcome outcome)
        {
            fighter.Shield += amount;
            outcome.Shield = amount;
        }

        private static void AddHeal(Fighter fighter, int amount, ref SpinOutcome outcome)
        {
            outcome.Heal = Mathf.Min(amount, fighter.Stats.hp - fighter.Hp);
            fighter.Hp += outcome.Heal;
        }
    }
}
