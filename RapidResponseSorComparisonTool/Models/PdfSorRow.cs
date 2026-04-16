namespace RapidResponseSorComparisonTool.Models;

public class PdfSorRow
{
    public string GroupId { get; set; } = string.Empty;
    public string SorCode { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal PriceTotal { get; set; }
    public string Description { get; set; } = string.Empty;
}