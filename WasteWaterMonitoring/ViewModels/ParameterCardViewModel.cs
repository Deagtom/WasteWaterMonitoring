using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.ViewModels;

public class ParameterCardViewModel : ObservableObject
{
    private double _value;
    private WaterStatus _status = WaterStatus.Normal;
    private string _message = "Нет данных";

    public ParameterCardViewModel(
        string key,
        string name,
        string unit,
        double? minValue,
        double? maxValue)
    {
        Key = key;
        Name = name;
        Unit = unit;
        MinValue = minValue;
        MaxValue = maxValue;
    }

    public string Key { get; }

    public string Name { get; }

    public string Unit { get; }

    public double? MinValue { get; }

    public double? MaxValue { get; }

    public double Value
    {
        get => _value;
        private set
        {
            if (SetProperty(ref _value, value))
            {
                OnPropertyChanged(nameof(DisplayValue));
            }
        }
    }

    public WaterStatus Status
    {
        get => _status;
        private set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public string DisplayValue
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Unit))
            {
                return Value.ToString("0.##");
            }

            return $"{Value:0.##} {Unit}";
        }
    }

    public string StatusText => Status switch
    {
        WaterStatus.Normal => "Норма",
        WaterStatus.Warning => "Предупреждение",
        WaterStatus.Critical => "Превышение",
        _ => "Неизвестно"
    };

    public string NormText
    {
        get
        {
            if (MinValue.HasValue && MaxValue.HasValue)
            {
                return $"Норма: {MinValue:0.##}–{MaxValue:0.##} {Unit}".Trim();
            }

            if (MaxValue.HasValue)
            {
                return $"Норма: до {MaxValue:0.##} {Unit}".Trim();
            }

            if (MinValue.HasValue)
            {
                return $"Норма: от {MinValue:0.##} {Unit}".Trim();
            }

            return "Норма не задана";
        }
    }

    public void Update(ParameterCheckResult result)
    {
        Value = result.Value;
        Status = result.Status;
        Message = result.Message;
    }

    public void Reset()
    {
        Value = 0;
        Status = WaterStatus.Normal;
        Message = "Нет данных";
    }
}