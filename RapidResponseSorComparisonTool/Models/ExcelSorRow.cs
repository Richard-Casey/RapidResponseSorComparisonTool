namespace RapidResponseSorComparisonTool.Models;

public class ExcelSorRow
{
    public int RowNumber { get; set; }
    public string RawCodeOrDescription { get; set; } = string.Empty;
    public string SorCode { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal TotalSales { get; set; }
    public bool IsValid { get; set; }
    public string SkipReason { get; set; } = string.Empty;
}