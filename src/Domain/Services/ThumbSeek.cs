namespace Domain.Services;

public static class ThumbSeek
{
    public static IReadOnlyList<(int Index, double Seconds)> Resolve(double durationSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(durationSeconds, 0);

        var max = Math.Max(0, durationSeconds - 0.05);
        double[] raw =
        [
            1.0,
            durationSeconds - 1.0,
            durationSeconds / 2.0,
            durationSeconds * 2.0 / 5.0,
            durationSeconds * 4.0 / 5.0
        ];

        var rounded = new double[raw.Length];
        for (var i = 0; i < raw.Length; i++)
        {
            var clamped = Math.Clamp(raw[i], 0, max);
            rounded[i] = Math.Round(clamped, 1, MidpointRounding.AwayFromZero);
        }

        var seen = new HashSet<double>();
        var result = new List<(int Index, double Seconds)>(raw.Length);
        for (var i = 0; i < rounded.Length; i++)
        {
            if (!seen.Add(rounded[i]))
            {
                continue;
            }

            result.Add((i, rounded[i]));
        }

        return result;
    }
}
