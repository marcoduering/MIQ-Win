namespace MIQ;

/// <summary>
/// Cross-target helpers so the parser/renderer compile identically on .NET 8
/// (the <c>MIQ</c> project) and .NET Framework 4.6.2 (the QuickLook plugin,
/// whose host CLR lacks <c>Math.Clamp</c>, <c>MathF</c>,
/// <c>BitConverter.Int32BitsToSingle</c>, etc.). Behaviour matches the .NET 8
/// originals exactly.
/// </summary>
internal static class MiqCompat
{
    public static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
    public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
    public static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);

    /// Round-half-to-even then truncate to int — matches <c>(int)MathF.Round(x)</c>.
    public static int RoundToInt(float v) =>
        (int)System.Math.Round((double)v, System.MidpointRounding.ToEven);

    public static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

    /// Invariant-culture float parse for header text. .NET Framework matches
    /// "NaN"/"Infinity" case-sensitively, .NET 8 does not, and teem/pynrrd/MRtrix
    /// write lower-case "nan" — so the special values are matched explicitly and
    /// both targets agree.
    public static bool TryParseFloat(string token, out float value)
    {
        var t = token.Trim();
        var unsigned = t.StartsWith("+", System.StringComparison.Ordinal)
            || t.StartsWith("-", System.StringComparison.Ordinal) ? t.Substring(1) : t;
        if (unsigned.Equals("nan", System.StringComparison.OrdinalIgnoreCase))
        {
            value = float.NaN;
            return true;
        }
        if (unsigned.Equals("infinity", System.StringComparison.OrdinalIgnoreCase))
        {
            value = t[0] == '-' ? float.NegativeInfinity : float.PositiveInfinity;
            return true;
        }
        return float.TryParse(t, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out value);
    }

    public static unsafe float Int32BitsToSingle(int value) => *(float*)&value;

    public static unsafe double Int64BitsToDouble(long value) => *(double*)&value;
}
