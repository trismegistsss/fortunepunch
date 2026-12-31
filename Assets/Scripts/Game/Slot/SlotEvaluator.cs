using System.Collections.Generic;

namespace com.FortunePunch.Slot
{
    public enum SlotWinType { None, Pair, Mix, Triple }

    public struct SlotResult
    {
        public SlotWinType WinType;
        public int Multiplier;              // множитель ставки с учётом умножающих символов, 0 = проигрыш
        public bool FreeSpin;
        public bool Boosted;                // сработал умножающий символ
        public SlotSymbolConfig Symbol;     // символ тройки или пары
        public string MixId;
        public bool IsWin => Multiplier > 0;
    }

    // Оценка одной линии из трёх символов. Не зависит от сцены и UI.
    public static class SlotEvaluator
    {
        public const int LineLength = 3;

        public static SlotResult Evaluate(SlotConfig config, IReadOnlyList<SlotSymbolConfig> line)
        {
            if (line.Count != LineLength)
                throw new System.ArgumentException($"Линия должна содержать {LineLength} символа", nameof(line));

            var result = new SlotResult();
            var wilds = 0;
            var factor = 1;
            var normals = new List<SlotSymbolConfig>(LineLength);

            foreach (var symbol in line)
            {
                switch (symbol.kind)
                {
                    case SlotSymbolKind.Wild: wilds++; break;
                    case SlotSymbolKind.Multiplier: wilds++; factor *= symbol.multiplier; break;
                    case SlotSymbolKind.Respin: result.FreeSpin = true; break;
                    default: normals.Add(symbol); break;
                }
            }

            if (result.FreeSpin) return result;

            var best = 0;
            foreach (var target in config.symbols)
            {
                if (target.kind != SlotSymbolKind.Normal || target.triplePay <= best) continue;
                if (Count(normals, target) + wilds != LineLength) continue;
                best = target.triplePay;
                result.WinType = SlotWinType.Triple;
                result.Symbol = target;
            }

            foreach (var mix in config.mixCombinations)
            {
                if (mix.pay <= best || !Matches(mix, normals)) continue;
                best = mix.pay;
                result.WinType = SlotWinType.Mix;
                result.Symbol = null;
                result.MixId = mix.id;
            }

            if (best == 0 && config.pairPay > 0 && TryFindPair(normals, wilds, out var pairSymbol))
            {
                best = config.pairPay;
                result.WinType = SlotWinType.Pair;
                result.Symbol = pairSymbol;
            }

            result.Boosted = best > 0 && factor > 1;
            result.Multiplier = best * factor;
            return result;
        }

        private static int Count(List<SlotSymbolConfig> line, SlotSymbolConfig target)
        {
            var count = 0;
            foreach (var s in line)
                if (s == target) count++;
            return count;
        }

        // все не-Wild символы линии должны входить в комбинацию, каждый не больше раза; остальное добирают Wild
        private static bool Matches(SlotMixCombination mix, List<SlotSymbolConfig> normals)
        {
            if (mix.symbols.Length != LineLength) return false;

            var free = new List<SlotSymbolConfig>(mix.symbols);
            foreach (var s in normals)
                if (!free.Remove(s)) return false;
            return true;
        }

        private static bool TryFindPair(List<SlotSymbolConfig> normals, int wilds, out SlotSymbolConfig symbol)
        {
            for (var i = 0; i < normals.Count; i++)
                for (var j = i + 1; j < normals.Count; j++)
                    if (normals[i] == normals[j])
                    {
                        symbol = normals[i];
                        return true;
                    }

            symbol = normals.Count > 0 ? normals[0] : null;
            return wilds > 0 && normals.Count > 0;
        }
    }
}
