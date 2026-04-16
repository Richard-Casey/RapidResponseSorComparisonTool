using Microsoft.Win32;
using RapidResponseSorComparisonTool.Models;
using RapidResponseSorComparisonTool.Services;
using System.IO;
using System.Windows;

namespace RapidResponseSorComparisonTool;

public partial class MainWindow : Window
{
    private readonly PdfReaderService _pdfReaderService = new();
    private readonly ExcelReaderService _excelReaderService = new();
    private readonly ComparisonService _comparisonService = new();

    private FileWatcherService? _excelWatcher;

    private string _pdfPath = string.Empty;
    private string _excelPath = string.Empty;

    private bool _allowReadWhileExcelOpen = true;

    private List<ComparisonResult> _allComparisonResults = new();

    public MainWindow()
    {
        InitializeComponent();
        PopulateColumnDropdowns();
    }

    private void PopulateColumnDropdowns()
    {
        var columns = Enumerable.Range('A', 26)
            .Select(c => ((char)c).ToString())
            .ToList();

        CodeColumnComboBox.ItemsSource = columns;
        QuantityColumnComboBox.ItemsSource = columns;
        TotalSalesColumnComboBox.ItemsSource = columns;

        CodeColumnComboBox.SelectedItem = "A";
        QuantityColumnComboBox.SelectedItem = "B";
        TotalSalesColumnComboBox.SelectedItem = "C";
    }

    private void BrowsePdfButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "PDF Files (*.pdf)|*.pdf"
        };

        if (dialog.ShowDialog() == true)
        {
            SetPdfPath(dialog.FileName);
        }
    }

    private void BrowseExcelButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Excel Files (*.xlsx;*.xlsm)|*.xlsx;*.xlsm"
        };

        if (dialog.ShowDialog() == true)
        {
            SetExcelPath(dialog.FileName);
        }
    }

    private void SetPdfPath(string path)
    {
        _pdfPath = path;
        PdfPathTextBlock.Text = path;
        StatusTextBlock.Text = "PDF selected.";
    }

    private void SetExcelPath(string path)
    {
        _excelPath = path;
        ExcelPathTextBlock.Text = path;
        StatusTextBlock.Text = "Excel file selected.";

        _excelWatcher?.Dispose();
        _excelWatcher = new FileWatcherService(_excelPath, OnExcelFileChanged);
        _excelWatcher.Start();
    }

    private void OnExcelFileChanged()
    {
        Dispatcher.Invoke(() =>
        {
            StatusTextBlock.Text = "Excel file changed. Refreshing comparison...";
        });

        Dispatcher.Invoke(async () =>
        {
            await Task.Delay(300);
            RunComparison();
        });
    }

    private void CompareButton_Click(object sender, RoutedEventArgs e)
    {
        RunComparison();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        RunComparison();
    }

    private void AllowReadWhileOpenCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        _allowReadWhileExcelOpen = AllowReadWhileOpenCheckBox.IsChecked == true;
    }

    private void ResultFilterComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void RunComparison()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_pdfPath) || !File.Exists(_pdfPath))
            {
                MessageBox.Show("Please select a valid PDF file.");
                return;
            }

            if (string.IsNullOrWhiteSpace(_excelPath) || !File.Exists(_excelPath))
            {
                MessageBox.Show("Please select a valid Excel file.");
                return;
            }

            string codeColumn = CodeColumnComboBox.SelectedItem?.ToString() ?? "A";
            string quantityColumn = QuantityColumnComboBox.SelectedItem?.ToString() ?? "B";
            string totalSalesColumn = TotalSalesColumnComboBox.SelectedItem?.ToString() ?? "C";

            StatusTextBlock.Text = "Reading Clik PDF...";
            var pdfRows = _pdfReaderService.ReadPdfRows(_pdfPath);
            var clikSummary = _pdfReaderService.SummariseRows(pdfRows);

            StatusTextBlock.Text = "Reading Excel...";
            var excelRows = _excelReaderService.ReadExcelRows(
                _excelPath,
                codeColumn,
                quantityColumn,
                totalSalesColumn,
                1,
                _allowReadWhileExcelOpen);

            var excelSummary = _excelReaderService.SummariseValidRows(excelRows);

            StatusTextBlock.Text = "Comparing Clik against Excel...";
            _allComparisonResults = _comparisonService.Compare(clikSummary, excelSummary);

            ApplyFilter();

            int skippedRows = excelRows.Count(x => !x.IsValid);

            StatusTextBlock.Text =
                $"Done. Clik codes: {clikSummary.Count}, Excel codes: {excelSummary.Count}, " +
                $"Results: {_allComparisonResults.Count}, Skipped Excel rows: {skippedRows}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}", "Comparison Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusTextBlock.Text = "Error occurred.";
        }
    }

    private void ApplyFilter()
    {
        if (ResultsDataGrid == null)
            return;

        if (_allComparisonResults == null || _allComparisonResults.Count == 0)
        {
            ResultsDataGrid.ItemsSource = null;
            return;
        }

        string selectedFilter = "All Results";

        if (ResultFilterComboBox?.SelectedItem is System.Windows.Controls.ComboBoxItem selectedItem &&
            selectedItem.Content is string selectedText)
        {
            selectedFilter = selectedText;
        }

        List<ComparisonResult> filteredResults = selectedFilter switch
        {
            "Only found in Excel" => _allComparisonResults
                .Where(r => r.Status == "Missing in Clik")
                .ToList(),

            "Only found in Clik" => _allComparisonResults
                .Where(r => r.Status == "Missing in Excel")
                .ToList(),

            "Only mismatches" => _allComparisonResults
                .Where(r => r.Status == "Quantity mismatch"
                         || r.Status == "Value mismatch"
                         || r.Status == "Quantity + value mismatch")
                .ToList(),

            _ => _allComparisonResults
        };

        ResultsDataGrid.ItemsSource = filteredResults;
    }

    private void DropBorder_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }

        e.Handled = true;
    }

    private void PdfDropBorder_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return;

        string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

        if (files.Length == 0)
            return;

        string file = files[0];

        if (Path.GetExtension(file).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            SetPdfPath(file);
        }
        else
        {
            MessageBox.Show("Please drop a PDF file here.");
        }
    }

    private void ExcelDropBorder_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return;

        string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

        if (files.Length == 0)
            return;

        string file = files[0];
        string extension = Path.GetExtension(file).ToLowerInvariant();

        if (extension == ".xlsx" || extension == ".xlsm")
        {
            SetExcelPath(file);
        }
        else
        {
            MessageBox.Show("Please drop an Excel file here.");
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _excelWatcher?.Dispose();
        base.OnClosed(e);
    }
}