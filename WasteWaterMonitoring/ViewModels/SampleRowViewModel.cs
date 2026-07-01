using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.ViewModels;

public class SampleRowViewModel
{
    public SampleRowViewModel(WaterSample sample)
    {
        MeasurementTime = sample.MeasurementTime;

        Ph = GetValue(sample, "ph");
        Temperature = GetValue(sample, "temperature");
        Turbidity = GetValue(sample, "turbidity");
        Ammonium = GetValue(sample, "ammonium");
        Nitrates = GetValue(sample, "nitrates");
        Phosphates = GetValue(sample, "phosphates");
        OilProducts = GetValue(sample, "oil_products");
        SuspendedSolids = GetValue(sample, "suspended_solids");
        Cod = GetValue(sample, "cod");

        OverallStatus = sample.OverallStatus;
    }

    public DateTime MeasurementTime { get; }

    public string TimeText => MeasurementTime.ToString("HH:mm:ss");

    public double Ph { get; }

    public double Temperature { get; }

    public double Turbidity { get; }

    public double Ammonium { get; }

    public double Nitrates { get; }

    public double Phosphates { get; }

    public double OilProducts { get; }

    public double SuspendedSolids { get; }

    public double Cod { get; }

    public WaterStatus OverallStatus { get; }

    public string StatusText => OverallStatus switch
    {
        WaterStatus.Normal => "Норма",
        WaterStatus.Warning => "Предупреждение",
        WaterStatus.Critical => "Превышение",
        _ => "Неизвестно"
    };

    private static double GetValue(WaterSample sample, string key)
    {
        return sample.Parameters
            .FirstOrDefault(parameter => parameter.Key == key)
            ?.Value ?? 0;
    }
}