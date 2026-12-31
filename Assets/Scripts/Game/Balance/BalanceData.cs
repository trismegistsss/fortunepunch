using System;

namespace com.FortunePunch.Balance
{
    [Serializable]
    public sealed class BalanceData
    {
        public int coins;
        public int gems;
        public int energy;
        public long energyStampTicks;
        public int level = 1;
        public int experience;      // опыт внутри текущего уровня
    }
}
