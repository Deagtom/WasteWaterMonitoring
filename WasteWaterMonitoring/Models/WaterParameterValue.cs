namespace WasteWaterMonitoring.Models;

public class WaterParameterValue
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public double Value { get; set; }

    public string Unit { get; set; } = string.Empty;
}