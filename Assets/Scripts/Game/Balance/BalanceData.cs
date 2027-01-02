using System;

namespace com.FortunePunch.Balance
{
    [Serializable]
    public sealed class BalanceData
    {
        public int coins;
        public int gems;
        public bool gemsGranted;    // стартовые кристаллы выданы (в том числе старому сохранению)
        public int level = 1;
        public int experience;      // опыт внутри текущего уровня
        public int potions;         // зелья восстановления героя
        public int cups;
        public int[] perkCards = new int[4];   // неоткрытые перки: обычный .. легендарный
        public string dailyGemsDay;     // день последней бесплатной выдачи (UTC)
        public string exchangeDay;      // день, к которому относится счётчик обменов
        public int exchangesUsed;
    }
}
