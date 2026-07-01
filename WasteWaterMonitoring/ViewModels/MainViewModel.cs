using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using System.Windows.Threading;
using WasteWaterMonitoring.Models;
using WasteWaterMonitoring.Services;

namespace WasteWaterMonitoring.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly IReadOnlyDictionary<string, WaterParameterNorm> _norms;
    private readonly WaterQualityAnalyzer _analyzer;
    private readonly SensorSimulator _sensorSimulator;
    private readonly ReportService _reportService;
    private readonly DataStorageService _dataStorageService;
    private readonly DispatcherTimer _timer;
    private readonly List<WaterSample> _samples = new();

    private bool _isMonitoring;
    private string _overallStatusText = "Нет данных";
    private WaterStatus _overallStatus = WaterStatus.Normal;
    private string _lastMeasurementTimeText = "—";
    private string _reportStatusText = "Для отчёта нужны измерения";

    public MainViewModel()
    {
        var normRepository = new NormRepository();

        _norms = normRepository.GetNorms();
        _analyzer = new WaterQualityAnalyzer(_norms);
        _sensorSimulator = new SensorSimulator(_norms);
        _reportService = new ReportService();
        _dataStorageService = new DataStorageService();

        CurrentParameters = new ObservableCollection<ParameterCardViewModel>();
        History = new ObservableCollection<SampleRowViewModel>();

        foreach (var norm in _norms.Values)
        {
            CurrentParameters.Add(new ParameterCardViewModel(
                norm.Key,
                norm.Name,
                norm.Unit,
                norm.MinValue,
                norm.MaxValue
            ));
        }

        StartMonitoringCommand = new RelayCommand(_ => StartMonitoring(), _ => !IsMonitoring);
        StopMonitoringCommand = new RelayCommand(_ => StopMonitoring(), _ => IsMonitoring);
        GenerateMeasurementCommand = new RelayCommand(_ => GenerateMeasurement());
        GenerateReportCommand = new RelayCommand(_ => GenerateReport(), _ => History.Count > 0);
        ExportCsvCommand = new RelayCommand(_ => ExportCsv(), _ => History.Count > 0);
        ClearHistoryCommand = new RelayCommand(_ => ClearHistory(), _ => History.Count > 0);

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };

        _timer.Tick += (_, _) => GenerateMeasurement();

        LoadSavedHistory();
    }

    public ObservableCollection<ParameterCardViewModel> CurrentParameters { get; }

    public ObservableCollection<SampleRowViewModel> History { get; }

    public ICommand StartMonitoringCommand { get; }

    public ICommand StopMonitoringCommand { get; }

    public ICommand GenerateMeasurementCommand { get; }

    public ICommand GenerateReportCommand { get; }

    public ICommand ExportCsvCommand { get; }

    public ICommand ClearHistoryCommand { get; }

    public bool IsMonitoring
    {
        get => _isMonitoring;
        private set
        {
            if (SetProperty(ref _isMonitoring, value))
            {
                OnPropertyChanged(nameof(MonitoringStateText));
                RefreshCommands();
            }
        }
    }

    public string MonitoringStateText => IsMonitoring
        ? "Мониторинг запущен"
        : "Мониторинг остановлен";

    public WaterStatus OverallStatus
    {
        get => _overallStatus;
        private set => SetProperty(ref _overallStatus, value);
    }

    public string OverallStatusText
    {
        get => _overallStatusText;
        private set => SetProperty(ref _overallStatusText, value);
    }

    public string LastMeasurementTimeText
    {
        get => _lastMeasurementTimeText;
        private set => SetProperty(ref _lastMeasurementTimeText, value);
    }

    public string ReportStatusText
    {
        get => _reportStatusText;
        private set => SetProperty(ref _reportStatusText, value);
    }

    private void StartMonitoring()
    {
        GenerateMeasurement();
        _timer.Start();
        IsMonitoring = true;
    }

    private void StopMonitoring()
    {
        _timer.Stop();
        IsMonitoring = false;
    }

    private void GenerateMeasurement()
    {
        var sample = _sensorSimulator.GenerateSample();
        var results = _analyzer.Analyze(sample);

        sample.CheckResults = results;

        ApplyLatestSampleToDashboard(sample);

        _samples.Insert(0, sample);
        History.Insert(0, new SampleRowViewModel(sample));

        if (History.Count > 100)
        {
            History.RemoveAt(History.Count - 1);
        }

        if (_samples.Count > 100)
        {
            _samples.RemoveAt(_samples.Count - 1);
        }

        SaveHistory();

        ReportStatusText = $"Готово измерений для отчёта: {_samples.Count}";

        RefreshCommands();
    }

    private void GenerateReport()
    {
        if (_samples.Count == 0)
        {
            ReportStatusText = "Нет данных для формирования отчёта";
            return;
        }

        try
        {
            var filePath = _reportService.GenerateHtmlReport(_samples);

            ReportStatusText = $"HTML-отчёт создан: {Path.GetFileName(filePath)}";

            Process.Start(new ProcessStartInfo(filePath)
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            ReportStatusText = $"Ошибка формирования отчёта: {ex.Message}";
        }

        RefreshCommands();
    }

    private void ExportCsv()
    {
        if (_samples.Count == 0)
        {
            ReportStatusText = "Нет данных для экспорта";
            return;
        }

        try
        {
            var filePath = _reportService.GenerateCsvReport(_samples);

            ReportStatusText = $"CSV-экспорт создан: {Path.GetFileName(filePath)}";

            Process.Start(new ProcessStartInfo(filePath)
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            ReportStatusText = $"Ошибка экспорта CSV: {ex.Message}";
        }

        RefreshCommands();
    }

    private void ClearHistory()
    {
        StopMonitoring();

        _samples.Clear();
        History.Clear();

        _dataStorageService.ClearHistory();

        foreach (var parameter in CurrentParameters)
        {
            parameter.Reset();
        }

        OverallStatus = WaterStatus.Normal;
        OverallStatusText = "Нет данных";
        LastMeasurementTimeText = "—";
        ReportStatusText = "История измерений очищена";

        RefreshCommands();
    }

    private void LoadSavedHistory()
    {
        var savedSamples = _dataStorageService
            .LoadHistory()
            .Take(100)
            .ToList();

        foreach (var sample in savedSamples)
        {
            if (sample.CheckResults.Count == 0)
            {
                sample.CheckResults = _analyzer.Analyze(sample);
            }

            _samples.Add(sample);
            History.Add(new SampleRowViewModel(sample));
        }

        if (_samples.Count > 0)
        {
            ApplyLatestSampleToDashboard(_samples.First());
            ReportStatusText = $"Загружено измерений из истории: {_samples.Count}";
        }
        else
        {
            ReportStatusText = "Для отчёта нужны измерения";
        }

        RefreshCommands();
    }

    private void SaveHistory()
    {
        try
        {
            _dataStorageService.SaveHistory(_samples);
        }
        catch
        {
            ReportStatusText = "Не удалось сохранить историю измерений";
        }
    }

    private void ApplyLatestSampleToDashboard(WaterSample sample)
    {
        if (sample.CheckResults.Count == 0)
        {
            sample.CheckResults = _analyzer.Analyze(sample);
        }

        foreach (var result in sample.CheckResults)
        {
            var card = CurrentParameters.FirstOrDefault(parameter => parameter.Key == result.Key);

            if (card is not null)
            {
                card.Update(result);
            }
        }

        OverallStatus = sample.OverallStatus;
        OverallStatusText = GetStatusText(sample.OverallStatus);
        LastMeasurementTimeText = sample.MeasurementTime.ToString("dd.MM.yyyy HH:mm:ss");
    }

    private void RefreshCommands()
    {
        if (StartMonitoringCommand is RelayCommand startCommand)
        {
            startCommand.RaiseCanExecuteChanged();
        }

        if (StopMonitoringCommand is RelayCommand stopCommand)
        {
            stopCommand.RaiseCanExecuteChanged();
        }

        if (GenerateReportCommand is RelayCommand reportCommand)
        {
            reportCommand.RaiseCanExecuteChanged();
        }

        if (ExportCsvCommand is RelayCommand exportCommand)
        {
            exportCommand.RaiseCanExecuteChanged();
        }

        if (ClearHistoryCommand is RelayCommand clearCommand)
        {
            clearCommand.RaiseCanExecuteChanged();
        }
    }

    private static string GetStatusText(WaterStatus status)
    {
        return status switch
        {
            WaterStatus.Normal => "Норма",
            WaterStatus.Warning => "Предупреждение",
            WaterStatus.Critical => "Превышение",
            _ => "Неизвестно"
        };
    }
}