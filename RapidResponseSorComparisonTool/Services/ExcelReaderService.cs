using System.Globalization;
using System.IO;
using ClosedXML.Excel;
using RapidResponseSorComparisonTool.Models;

namespace RapidResponseSorComparisonTool.Services;

public class ExcelReaderService
{
    public List<ExcelSorRow> ReadExcelRows(
        string filePath,
        string codeColumn,
        string quantityColumn,
        string totalSalesColumn,
        int worksheetIndex = 1,
        bool allowReadWhileExcelOpen = true)
    {
        var results = new List<ExcelSorRow>();

        XLWorkbook workbook;

        if (allowReadWhileExcelOpen)
        {
            using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite);

            workbook = new XLWorkbook(stream);

            ReadWorksheetRows(workbook, worksheetIndex, codeColumn, quantityColumn, totalSalesColumn, results);
            workbook.Dispose();
        }
        else
        {
            using var directWorkbook = new XLWorkbook(filePath);
            ReadWorksheetRows(directWorkbook, worksheetIndex, codeColumn, quantityColumn, totalSalesColumn, results);
        }

        return results;
    }

    private static void ReadWorksheetRows(
        XLWorkbook workbook,
        int worksheetIndex,
        string codeColumn,
        string quantityColumn,
        string totalSalesColumn,
        List<ExcelSorRow> results)
    {
        var worksheet = workbook.Worksheet(worksheetIndex);

        int lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;

        for (int row = 1; row <= lastRow; row++)
        {
            string rawCodeText = worksheet.Cell($"{codeColumn}{row}").GetValue<string>().Trim();
            string quantityText = worksheet.Cell($"{quantityColumn}{row}").GetValue<string>().Trim();
            string totalSalesText = worksheet.Cell($"{totalSalesColumn}{row}").GetValue<string>().Trim();

            var excelRow = new ExcelSorRow
            {
                RowNumber = row,
                RawCodeOrDescription = rawCodeText
            };

            string extractedSorCode = SorCodeExtractor.Extract(rawCodeText);
            if (string.IsNullOrWhiteSpace(extractedSorCode))
            {
                excelRow.IsValid = false;
                excelRow.SkipReason = "No valid SOR code found";
                results.Add(excelRow);
                continue;
            }

            if (!TryParseDecimal(quantityText, out decimal quantity))
            {
                excelRow.IsValid = false;
                excelRow.SorCode = extractedSorCode;
                excelRow.SkipReason = "Invalid quantity";
                results.Add(excelRow);
                continue;
            }

            if (!TryParseDecimal(totalSalesText, out decimal totalSales))
            {
                excelRow.IsValid = false;
                excelRow.SorCode = extractedSorCode;
                excelRow.SkipReason = "Invalid total sales";
                results.Add(excelRow);
                continue;
            }

            excelRow.SorCode = extractedSorCode;
            excelRow.Quantity = quantity;
            excelRow.TotalSales = totalSales;
            excelRow.IsValid = true;

            results.Add(excelRow);
        }
    }

    public Dictionary<string, SorSummaryRow> SummariseValidRows(List<ExcelSorRow> rows)
    {
        return rows
            .Where(r => r.IsValid)
            .GroupBy(r => r.SorCode)
            .ToDictionary(
                g => g.Key,
                g => new SorSummaryRow
                {
                    SorCode = g.Key,
                    Quantity = g.Sum(x => x.Quantity),
                    TotalSales = g.Sum(x => x.TotalSales)
                });
    }

    private static bool TryParseDecimal(string input, out decimal value)
    {
        value = 0;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        string cleaned = input
            .Replace("£", string.Empty)
            .Replace(",", string.Empty)
            .Trim();

        return decimal.TryParse(
            cleaned,
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out value);
    }
}