using System.Globalization;
using System.Text.RegularExpressions;
using RapidResponseSorComparisonTool.Models;
using UglyToad.PdfPig;

namespace RapidResponseSorComparisonTool.Services;

public class PdfReaderService
{
    // Step 1:
    // Split the flattened table text into generic rows:
    // qty + body + £priceEach + discount + £total
    //
    // Important:
    // This does NOT try to decide whether the row is a valid SOR row yet.
    // It just finds row-shaped chunks one by one.
    private static readonly Regex GenericRowRegex = new(
        @"(?<qty>\d+\.\d{2})" +
        @"(?<body>.*?)" +
        @"£(?<priceEach>\d[\d,]*\.\d{2})" +
        @"(?<discount>-?\d+\.\d{2})" +
        @"£(?<total>\d[\d,]*\.\d{2})",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    // Step 2:
    // From the start of the row body, accept only:
    // - 6 digits, e.g. 453027
    // - 3 letters + 3 digits, e.g. TMC039
    //
    // This rejects things like:
    // - L007
    // - P273
    // - K010
    // - 1.7m
    private static readonly Regex ValidSorAtBodyStartRegex = new(
        @"^\s*(?<sor>(?:\d{6}|[A-Z]{3}\d{3}))(?<rest>.*)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    public List<PdfSorRow> ReadPdfRows(string filePath)
    {
        var results = new List<PdfSorRow>();

        using var document = PdfDocument.Open(filePath);

        foreach (var page in document.GetPages())
        {
            string pageText = page.Text ?? string.Empty;
            if (string.IsNullOrWhiteSpace(pageText))
                continue;

            string normalised = Normalise(pageText);
            string tableText = ExtractRelevantTableText(normalised);

            if (string.IsNullOrWhiteSpace(tableText))
                continue;

            MatchCollection rowMatches = GenericRowRegex.Matches(tableText);

            foreach (Match rowMatch in rowMatches)
            {
                if (!rowMatch.Success)
                    continue;

                string qtyText = rowMatch.Groups["qty"].Value.Trim();
                string body = rowMatch.Groups["body"].Value.Trim();
                string totalText = rowMatch.Groups["total"].Value.Trim().Replace(",", "");

                if (!decimal.TryParse(qtyText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal quantity))
                    continue;

                // Ignore zero-qty rows
                if (quantity == 0)
                    continue;

                if (!decimal.TryParse(totalText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal priceTotal))
                    continue;

                // Now decide whether this row starts with a valid SOR code
                Match sorMatch = ValidSorAtBodyStartRegex.Match(body);
                if (!sorMatch.Success)
                    continue;

                string sorCode = sorMatch.Groups["sor"].Value.Trim().ToUpperInvariant();
                string description = sorMatch.Groups["rest"].Value.Trim();

                results.Add(new PdfSorRow
                {
                    GroupId = string.Empty,
                    SorCode = sorCode,
                    Quantity = quantity,
                    PriceTotal = priceTotal,
                    Description = description
                });
            }
        }

        return results;
    }

    public Dictionary<string, SorSummaryRow> SummariseRows(List<PdfSorRow> rows)
    {
        return rows
            .GroupBy(r => r.SorCode)
            .ToDictionary(
                g => g.Key,
                g => new SorSummaryRow
                {
                    SorCode = g.Key,
                    Quantity = g.Sum(x => x.Quantity),
                    TotalSales = g.Sum(x => x.PriceTotal)
                });
    }

    private static string ExtractRelevantTableText(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        const string header = "QtyPart RefDescriptionPrice EachDiscountPrice Total";

        int start = input.IndexOf(header, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
            return string.Empty;

        start += header.Length;

        string afterHeader = input[start..];

        int end = afterHeader.Length;

        string[] endMarkers =
        {
            "All quotations",
            "Created by:",
            "Nett Estimate Total:",
            "DescrptionImagesLinked folder"
        };

        foreach (string marker in endMarkers)
        {
            int markerIndex = afterHeader.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (markerIndex >= 0 && markerIndex < end)
            {
                end = markerIndex;
            }
        }

        return afterHeader[..end].Trim();
    }

    private static string Normalise(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        string text = input
            .Replace('\u00A0', ' ')
            .Replace('\r', ' ')
            .Replace('\n', ' ');

        text = Regex.Replace(text, @"\s+", " ").Trim();

        return text;
    }
}