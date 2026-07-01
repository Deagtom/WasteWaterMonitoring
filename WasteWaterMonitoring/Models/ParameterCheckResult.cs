namespace WasteWaterMonitoring.Models;

public class ParameterCheckResult
{
    public ParameterCheckResult(
        string key,
        string name,
        double value,
        string unit,
        double? minValue,
        double? maxValue,
        WaterStatus status,
        string message)
    {
        Key = key;
        Name = name;
        Value = value;
        Unit = unit;
        MinValue = minValue;
        MaxValue = maxValue;
        Status = status;
        Message = message;
    }

    public string Key { get; }

    public string Name { get; }

    public double Value { get; }

    public string Unit { get; }

    public double? MinValue { get; }

    public double? MaxValue { get; }

    public WaterStatus Status { get; }

    public string Message { get; }
}