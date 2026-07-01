namespace WasteWaterMonitoring.Models;

public class WaterSample
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTime MeasurementTime { get; set; }

    public List<WaterParameterValue> Parameters { get; set; } = new();

    public List<ParameterCheckResult> CheckResults { get; set; } = new();

    public WaterStatus OverallStatus { get; set; } = WaterStatus.Normal;
}