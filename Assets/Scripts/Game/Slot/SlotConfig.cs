using System;
using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Slot
{
    // Комбинация из разных символов в любом порядке (например, три цветные фишки).
    [Serializable]
    public sealed class SlotMixCombination
    {
        public string id;
        public SlotSymbolConfig[] symbols = new SlotSymbolConfig[3];
        [Min(0)] public int pay;
    }

    [CreateAssetMenu(fileName = "SlotConfig", menuName = "FortunePunch/Slot/Slot Config")]
    public sealed class SlotConfig : ScriptableObject
    {
        public List<SlotSymbolConfig> symbols = new();
        public List<SlotMixCombination> mixCombinations = new();

        [Tooltip("Выигрыш за пару одинаковых символов; 0 отключает пары")]
        [Min(0)] public int pairPay = 1;

        [NonSerialized] private int _totalWeight;

        private void OnEnable() => _totalWeight = 0;
        private void OnValidate() => _totalWeight = 0;

        public SlotSymbolConfig RandomSymbol(System.Random rng)
        {
            if (_totalWeight <= 0)
                foreach (var s in symbols) _totalWeight += s.weight;
            if (_totalWeight <= 0) throw new InvalidOperationException($"{name}: нет символов с весом больше 0");

            var roll = rng.Next(_totalWeight);
            foreach (var s in symbols)
            {
                roll -= s.weight;
                if (roll < 0) return s;
            }

            return symbols[symbols.Count - 1];
        }
    }
}
