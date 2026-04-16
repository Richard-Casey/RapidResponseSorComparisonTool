namespace RapidResponseSorComparisonTool.Models;

public class AppSettings
{
    public string ExcelCodeColumn { get; set; } = "A";
    public string ExcelQuantityColumn { get; set; } = "B";
    public string ExcelTotalSalesColumn { get; set; } = "C";
    public int ExcelWorksheetIndex { get; set; } = 1;
}