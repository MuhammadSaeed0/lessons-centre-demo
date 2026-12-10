namespace LessonCentre.Api.Data;

/// <summary>
/// توزيع مبلغ على كام مجموعة بنسبة مصروفاتها.
/// الحساب بالقرش بالظبط، وأي كسر بسيط بيروح على أكبر مجموعة عشان المجموع يفضل زي ما هو.
/// </summary>
public static class Allocation
{
    public static decimal[] ByFee(decimal amount, IReadOnlyList<decimal> fees)
    {
        var count = fees.Count;
        if (count == 0) return [];
        if (amount <= 0) return new decimal[count];

        var weights = fees.Select(f => Math.Max(0m, f)).ToArray();
        var total = weights.Sum();
        var cents = new long[count];
        if (total <= 0)
        {
            cents[0] = (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
        }
        else
        {
            var target = (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
            var used = 0L;
            for (var i = 0; i < count; i++)
            {
                cents[i] = (long)Math.Floor(target * weights[i] / total);
                used += cents[i];
            }

            var left = target - used;
            if (left != 0)
            {
                // الباقي على أكبر مجموعة (أو أول مجموعة لو الكل بصفر).
                var biggest = 0;
                for (var i = 1; i < count; i++)
                    if (weights[i] > weights[biggest]) biggest = i;
                cents[biggest] += left;
            }
        }

        return cents.Select(c => c / 100m).ToArray();
    }
}
