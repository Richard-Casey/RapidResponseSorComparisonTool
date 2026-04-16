namespace RapidResponseSorComparisonTool.Models;

public class ComparisonResult
{
    public string SorCode { get; set; } = string.Empty;

    public decimal? PdfQuantity { get; set; }
    public decimal? ExcelQuantity { get; set; }

    public decimal? PdfTotalSales { get; set; }
    public decimal? ExcelTotalSales { get; set; }

    public string Status { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}