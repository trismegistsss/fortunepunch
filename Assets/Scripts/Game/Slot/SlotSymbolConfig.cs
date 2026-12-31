using UnityEngine;

namespace com.FortunePunch.Slot
{
    public enum SlotSymbolKind
    {
        Normal,
        Wild,           // заменяет любой обычный символ
        Multiplier,     // работает как Wild и умножает выигрыш
        Respin          // даёт бесплатное вращение и ломает линию
    }

    [CreateAssetMenu(fileName = "SlotSymbol", menuName = "FortunePunch/Slot/Symbol")]
    public sealed class SlotSymbolConfig : ScriptableObject
    {
        public string id;
        public Sprite sprite;
        public SlotSymbolKind kind;

        [Tooltip("Чем больше вес, тем чаще выпадает")]
        [Min(0)] public int weight = 10;

        [Tooltip("Множитель ставки за три в ряд (только Normal)")]
        [Min(0)] public int triplePay;

        [Tooltip("Во сколько раз умножает выигрыш (только Multiplier)")]
        [Min(1)] public int multiplier = 2;
    }
}
