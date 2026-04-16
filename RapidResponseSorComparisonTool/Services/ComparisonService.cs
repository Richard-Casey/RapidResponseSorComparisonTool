using RapidResponseSorComparisonTool.Models;

namespace RapidResponseSorComparisonTool.Services;

public class ComparisonService
{
    private const decimal MoneyTolerance = 0.02m;

    public List<ComparisonResult> Compare(
        Dictionary<string, SorSummaryRow> clikSummary,
        Dictionary<string, SorSummaryRow> excelSummary)
    {
        var results = new List<ComparisonResult>();

        var allCodes = clikSummary.Keys
            .Union(excelSummary.Keys)
            .OrderBy(x => x)
            .ToList();

        foreach (string code in allCodes)
        {
            bool inClik = clikSummary.TryGetValue(code, out SorSummaryRow? clikRow);
            bool inExcel = excelSummary.TryGetValue(code, out SorSummaryRow? excelRow);

            if (inClik && inExcel)
            {
                bool quantityMatches = clikRow!.Quantity == excelRow!.Quantity;
                bool valueMatches = AreMoneyEqual(clikRow.TotalSales, excelRow.TotalSales);

                if (quantityMatches && valueMatches)
                {
                    results.Add(new ComparisonResult
                    {
                        SorCode = code,
                        PdfQuantity = clikRow.Quantity,
                        ExcelQuantity = excelRow.Quantity,
                        PdfTotalSales = clikRow.TotalSales,
                        ExcelTotalSales = excelRow.TotalSales,
                        Status = "Match",
                        Notes = "Quantity and total sales match"
                    });
                }
                else if (!quantityMatches && valueMatches)
                {
                    results.Add(new ComparisonResult
                    {
                        SorCode = code,
                        PdfQuantity = clikRow.Quantity,
                        ExcelQuantity = excelRow.Quantity,
                        PdfTotalSales = clikRow.TotalSales,
                        ExcelTotalSales = excelRow.TotalSales,
                        Status = "Quantity mismatch",
                        Notes = $"Qty difference: {clikRow.Quantity - excelRow.Quantity}"
                    });
                }
                else if (quantityMatches && !valueMatches)
                {
                    results.Add(new ComparisonResult
                    {
                        SorCode = code,
                        PdfQuantity = clikRow.Quantity,
                        ExcelQuantity = excelRow.Quantity,
                        PdfTotalSales = clikRow.TotalSales,
                        ExcelTotalSales = excelRow.TotalSales,
                        Status = "Value mismatch",
                        Notes = $"Sales difference: {(clikRow.TotalSales - excelRow.TotalSales):0.00}"
                    });
                }
                else
                {
                    results.Add(new ComparisonResult
                    {
                        SorCode = code,
                        PdfQuantity = clikRow.Quantity,
                        ExcelQuantity = excelRow.Quantity,
                        PdfTotalSales = clikRow.TotalSales,
                        ExcelTotalSales = excelRow.TotalSales,
                        Status = "Quantity + value mismatch",
                        Notes = $"Qty difference: {clikRow.Quantity - excelRow.Quantity}, Sales difference: {(clikRow.TotalSales - excelRow.TotalSales):0.00}"
                    });
                }
            }
            else if (inClik && !inExcel)
            {
                results.Add(new ComparisonResult
                {
                    SorCode = code,
                    PdfQuantity = clikRow!.Quantity,
                    ExcelQuantity = null,
                    PdfTotalSales = clikRow.TotalSales,
                    ExcelTotalSales = null,
                    Status = "Missing in Excel",
                    Notes = "Code found in Clik only"
                });
            }
            else if (!inClik && inExcel)
            {
                results.Add(new ComparisonResult
                {
                    SorCode = code,
                    PdfQuantity = null,
                    ExcelQuantity = excelRow!.Quantity,
                    PdfTotalSales = null,
                    ExcelTotalSales = excelRow.TotalSales,
                    Status = "Missing in Clik",
                    Notes = "Code found in Excel only"
                });
            }
        }

        return results;
    }

    private static bool AreMoneyEqual(decimal a, decimal b)
    {
        return Math.Abs(a - b) <= MoneyTolerance;
    }
}