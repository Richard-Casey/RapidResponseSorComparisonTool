using System.Text.RegularExpressions;

namespace RapidResponseSorComparisonTool.Services;

public static class SorCodeExtractor
{
    // Valid SOR codes are exactly 6 characters and must be either:
    // - all digits, e.g. 390923
    // - mixed letters and digits, e.g. TMC003
    //
    // Invalid:
    // - all letters, e.g. RATION
    // - short item refs like L007, P273, K010
    private static readonly Regex ValidSorCodePattern =
        new(@"\b(?:\d{6}|(?![A-Z]{6}\b)[A-Z0-9]{6})\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Extract(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        string cleaned = input.Trim().ToUpperInvariant();

        if (ValidSorCodePattern.IsMatch(cleaned) && ValidSorCodePattern.Match(cleaned).Value == cleaned)
            return cleaned;

        Match match = ValidSorCodePattern.Match(cleaned);
        if (match.Success)
            return match.Value.ToUpperInvariant();

        return string.Empty;
    }
}