using System.IO;

namespace RapidResponseSorComparisonTool.Services;

public class FileWatcherService : IDisposable
{
    private FileSystemWatcher? _watcher;
    private readonly Action _onFileChanged;
    private readonly string _filePath;
    private DateTime _lastHandled = DateTime.MinValue;

    public FileWatcherService(string filePath, Action onFileChanged)
    {
        _filePath = filePath;
        _onFileChanged = onFileChanged;
    }

    public void Start()
    {
        string? directory = Path.GetDirectoryName(_filePath);
        string fileName = Path.GetFileName(_filePath);

        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return;

        _watcher = new FileSystemWatcher(directory, fileName)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
        };

        _watcher.Changed += WatcherOnChanged;
        _watcher.Created += WatcherOnChanged;
        _watcher.Renamed += WatcherOnChanged;
        _watcher.EnableRaisingEvents = true;
    }

    private void WatcherOnChanged(object sender, FileSystemEventArgs e)
    {
        DateTime now = DateTime.Now;

        if ((now - _lastHandled).TotalMilliseconds < 1000)
            return;

        _lastHandled = now;

        Task.Run(async () =>
        {
            await Task.Delay(800);
            _onFileChanged.Invoke();
        });
    }

    public void Dispose()
    {
        if (_watcher != null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            _watcher = null;
        }
    }
}