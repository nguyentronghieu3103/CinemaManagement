namespace Cinema.Shared;

public static class PosMemberPolicy
{
    public const int PointsPerDiscount = 100;
    public const decimal DiscountPerPoint = 100m;
    public const long GoldThreshold = 2_000;
    public const long DiamondThreshold = 5_000;

    public static decimal GetDiscount(long points) => points * DiscountPerPoint;

    public static long MaxRedeemable(long availablePoints, decimal ticketTotal) =>
        Math.Min(availablePoints, (long)(ticketTotal / DiscountPerPoint)) / PointsPerDiscount * PointsPerDiscount;

    public static (long Tier, long Spendable) Earn(decimal paidTicketTotal, string tier)
    {
        decimal basePoints = paidTicketTotal / 1_000m;
        long tierPoints = (long)basePoints;
        decimal rate = tier switch { "Gold" => 1.2m, "Diamond" => 1.5m, _ => 1m };
        return tierPoints == 0 ? (0, 0) : (tierPoints, (long)(basePoints * rate));
    }

    public static string TierFor(long tierPoints) => tierPoints >= DiamondThreshold ? "Diamond" :
        tierPoints >= GoldThreshold ? "Gold" : "Silver";
}
