namespace Eindproject.Services;

/// <summary>
/// Pure calculation helper for proxy auto-bidding increments up to a user's maximum ceiling.
/// </summary>
public static class AutoBidCalculator
{
    public const decimal DefaultMinimumStep = 1m;

    /// <summary>
    /// Computes the smallest increment needed above competingAmount without exceeding maxLimit.
    /// Returns null if the user's maxLimit cannot surpass the competing bid.
    /// </summary>
    public static decimal? CalculateAutoRaiseAmount(
        decimal competingAmount,
        decimal maxLimit,
        decimal minStep = DefaultMinimumStep)
    {
        if (maxLimit <= competingAmount)
        {
            return null;
        }

        var step = minStep > 0 ? minStep : DefaultMinimumStep;
        return Math.Min(maxLimit, competingAmount + step);
    }
}
