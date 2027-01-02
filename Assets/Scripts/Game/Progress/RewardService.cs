using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;

namespace com.FortunePunch.Progress
{
    public enum RewardKind
    {
        Coins,
        Gems,
        Potion,
        HeroExperience,
        HeroCard
    }

    // Выдаёт награду по id предмета из таблиц PuzzleArena. Опыт и карты идут выбранному герою.
    public sealed class RewardService
    {
        private readonly PlayerBalance _balance;
        private readonly HeroRoster _roster;

        public RewardService(PlayerBalance balance, HeroRoster roster)
        {
            _balance = balance;
            _roster = roster;
        }

        public static RewardKind Kind(string itemId) =>
            itemId.StartsWith("coin") ? RewardKind.Coins
            : itemId.StartsWith("gem") ? RewardKind.Gems
            : itemId.StartsWith("potion") ? RewardKind.Potion
            : itemId.StartsWith("xp") ? RewardKind.HeroExperience
            : RewardKind.HeroCard;

        public static string Describe(string itemId, int amount) => Kind(itemId) switch
        {
            RewardKind.Coins => $"монеты ×{amount}",
            RewardKind.Gems => $"кристаллы ×{amount}",
            RewardKind.Potion => $"зелья ×{amount}",
            RewardKind.HeroExperience => $"опыт героя +{amount}",
            _ => $"карты героя ×{amount}"
        };

        public void Grant(string itemId, int amount)
        {
            switch (Kind(itemId))
            {
                case RewardKind.Coins: _balance.Add(CurrencyType.Coins, amount); break;
                case RewardKind.Gems: _balance.Add(CurrencyType.Gems, amount); break;
                case RewardKind.Potion: _balance.AddPotions(amount); break;
                case RewardKind.HeroExperience: _roster.AddExperience(_roster.Selected, amount); break;
                default: _roster.AddCards(_roster.Selected, amount); break;
            }
        }
    }
}
