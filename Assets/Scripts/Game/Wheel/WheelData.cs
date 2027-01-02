using System;

namespace com.FortunePunch.Wheel
{
    [Serializable]
    public sealed class WheelData
    {
        public string freeDay;      // день последнего бесплатного вращения (UTC)
        public int tickets;         // бонусные билеты
        public int pending = -1;    // выпавший, но ещё не выданный сектор таблицы
    }
}
