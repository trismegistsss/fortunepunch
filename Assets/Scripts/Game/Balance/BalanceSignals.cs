namespace com.FortunePunch.Balance
{
    public enum CurrencyType { Coins }

    public struct BalanceChangedSignal { }

    public struct PlayerLevelUpSignal
    {
        public int Level;
    }
}
