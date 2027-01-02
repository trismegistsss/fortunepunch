namespace com.FortunePunch.Balance
{
    public enum CurrencyType { Coins, Gems }

    public struct BalanceChangedSignal { }

    public struct PlayerLevelUpSignal
    {
        public int Level;
    }
}
