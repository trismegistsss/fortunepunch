using System.Collections.Generic;
using com.FortunePunch.Slot;
using UnityEngine;

namespace com.FortunePunch.Battle
{
    public struct SpinRoll
    {
        public SlotSymbolConfig[] Line;
        public bool Altered;    // линию изменил усилитель или перк: без ставки и без выплаты
        public float Power;     // множитель силы действия
    }

    // Что делают усилители и перки. Не зависит от сцены и UI.
    public static class SkillRules
    {
        public const string Hammer = "powerup_hammer";
        public const string Shuffle = "powerup_shuffle";

        private const string Swords = "swords";

        // игрок должен указать барабан
        public static bool NeedsReel(string id) =>
            id is "booster_hummer_down" or "booster_precision_strike" or "booster_teleport" or "powerup_remove_cross"
                or Hammer;

        // нужна прошлая линия этого бойца
        public static bool NeedsPrevious(string id) => id is "booster_teleport" or "powerup_remove_cross";

        // переспин после остановки барабанов
        public static bool AfterStop(string id) => id is Hammer or Shuffle;

        private static bool AltersLine(string id) =>
            id is not ("booster_multipler" or "booster_power_crystal");

        private static float PowerOf(string id) => id switch
        {
            "booster_multipler" => 2f,
            "booster_shockwave" => 1.5f,
            "booster_power_crystal" => 2.5f,
            _ => 1f
        };

        // Применяет перк или усилитель перед вращением. Возвращает добавленные вращения.
        public static int Activate(Fighter fighter, string id, int reel)
        {
            if (id == fighter.Booster) fighter.Charges = 0;
            switch (id)
            {
                case "powerup_strength_boost": fighter.NextHit *= 1.2f; break;
                case "powerup_double_damage": fighter.NextHit *= 2f; break;
                case "powerup_shield": fighter.Guard = 0.5f; break;
                case "powerup_power_surge":
                    fighter.Charges = Mathf.Min(fighter.ChargeMax, fighter.Charges + 3);
                    break;
                case "powerup_instant_recharge": fighter.Charges = fighter.ChargeMax; break;
                case "booster_twin_blast": return 1;
                default: fighter.Armed.Add((id, reel)); break;
            }

            return 0;
        }

        public static bool BoosterReady(Fighter fighter) =>
            fighter.Booster != null && fighter.Charges >= fighter.ChargeMax
            && (!NeedsPrevious(fighter.Booster) || fighter.Previous != null)
            && fighter.Armed.FindIndex(a => a.id == fighter.Booster) < 0;

        // бот включает усилитель, как только шкала полна
        public static int UseBooster(Fighter fighter, System.Random rng) =>
            BoosterReady(fighter) ? Activate(fighter, fighter.Booster, rng.Next(3)) : 0;

        // линия следующего вращения с учётом всего включённого
        public static SpinRoll Roll(SlotConfig slot, Fighter fighter, System.Random rng)
        {
            var roll = new SpinRoll { Line = RandomLine(slot, rng), Power = 1f };
            var armed = fighter.Armed;

            if (armed.FindIndex(a => a.id == "booster_chaos_sweep") >= 0)
            {
                var other = RandomLine(slot, rng);
                if (SlotEvaluator.Evaluate(slot, other).Multiplier > SlotEvaluator.Evaluate(slot, roll.Line).Multiplier)
                    roll.Line = other;
            }

            foreach (var (id, reel) in armed)
            {
                roll.Altered |= AltersLine(id);
                roll.Power *= PowerOf(id);
                Change(slot, fighter, id, reel, roll.Line, rng);
            }

            armed.Clear();
            return roll;
        }

        private static void Change(SlotConfig slot, Fighter fighter, string id, int reel, SlotSymbolConfig[] line,
            System.Random rng)
        {
            var chip = fighter.Hero.chip;
            switch (id)
            {
                case "booster_hummer_down": line[reel] = Find(slot, Swords); break;
                case "booster_precision_strike": line[reel] = Find(slot, SlotSymbolKind.Wild); break;
                case "booster_shockwave": line[1] = Find(slot, SlotSymbolKind.Wild); break;
                case "booster_teleport":
                case "powerup_remove_cross":
                    if (fighter.Previous != null) line[reel] = fighter.Previous[reel];
                    break;
                case "booster_lighting_strike":
                    var skip = rng.Next(line.Length);
                    for (var i = 0; i < line.Length; i++)
                        if (i != skip) line[i] = Find(slot, SlotSymbolKind.Wild);
                    break;
                case "booster_color_cascade":
                case "powerup_color_merge":
                    for (var i = 0; i < line.Length; i++)
                        if (IsChip(line[i])) line[i] = chip;
                    break;
                case "booster_power_spark": line[rng.Next(line.Length)] = Find(slot, SlotSymbolKind.Multiplier); break;
                case "booster_gem_forge":
                    var changed = 0;
                    for (var i = 0; i < line.Length && changed < 2; i++)
                        if (IsChip(line[i]))
                        {
                            line[i] = Find(slot, Swords);
                            changed++;
                        }

                    break;
                case "powerup_lucky_strike": line[rng.Next(line.Length)] = Find(slot, SlotSymbolKind.Wild); break;
            }
        }

        // переспин молотом (один барабан) или перемешиванием (все)
        public static SlotSymbolConfig[] Reroll(SlotConfig slot, SlotSymbolConfig[] line, string id, int reel,
            System.Random rng)
        {
            var result = (SlotSymbolConfig[])line.Clone();
            for (var i = 0; i < result.Length; i++)
                if (id == Shuffle || i == reel) result[i] = slot.RandomSymbol(rng);
            return result;
        }

        private static SlotSymbolConfig[] RandomLine(SlotConfig slot, System.Random rng) =>
            new[] { slot.RandomSymbol(rng), slot.RandomSymbol(rng), slot.RandomSymbol(rng) };

        // все цветные фишки названы chip_<цвет>
        private static bool IsChip(SlotSymbolConfig symbol) => symbol.id.StartsWith("chip_");

        private static SlotSymbolConfig Find(SlotConfig slot, string id) => slot.symbols.Find(s => s.id == id);

        private static SlotSymbolConfig Find(SlotConfig slot, SlotSymbolKind kind) =>
            slot.symbols.Find(s => s.kind == kind);
    }
}
