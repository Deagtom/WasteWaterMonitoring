namespace WasteWaterMonitoring.Models;

public class WaterParameterNorm
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public double? MinValue { get; set; }

    public double? MaxValue { get; set; }

    public double? WarningMinValue { get; set; }

    public double? WarningMaxValue { get; set; }

    public ParameterCheckResult Check(double value)
    {
        if (MinValue.HasValue && value < MinValue.Value)
        {
            return CreateResult(
                value,
                WaterStatus.Critical,
                $"Значение ниже допустимой нормы: {FormatValue(value)}"
            );
        }

        if (MaxValue.HasValue && value > MaxValue.Value)
        {
            return CreateResult(
                value,
                WaterStatus.Critical,
                $"Превышение допустимой нормы: {FormatValue(value)}"
            );
        }

        if (WarningMinValue.HasValue && value < WarningMinValue.Value)
        {
            return CreateResult(
                value,
                WaterStatus.Warning,
                $"Значение приближается к нижней границе нормы: {FormatValue(value)}"
            );
        }

        if (WarningMaxValue.HasValue && value > WarningMaxValue.Value)
        {
            return CreateResult(
                value,
                WaterStatus.Warning,
                $"Значение приближается к верхней границе нормы: {FormatValue(value)}"
            );
        }

        return CreateResult(
            value,
            WaterStatus.Normal,
            "Показатель находится в пределах нормы"
        );
    }

    private ParameterCheckResult CreateResult(
        double value,
        WaterStatus status,
        string message)
    {
        return new ParameterCheckResult(
            Key,
            Name,
            value,
            Unit,
            MinValue,
            MaxValue,
            status,
            message
        );
    }

    private string FormatValue(double value)
    {
        if (string.IsNullOrWhiteSpace(Unit))
        {
            return value.ToString("0.##");
        }

        return $"{value:0.##} {Unit}";
    }
}