using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.Services;

public class WaterQualityAnalyzer
{
    private readonly IReadOnlyDictionary<string, WaterParameterNorm> _norms;

    public WaterQualityAnalyzer(IReadOnlyDictionary<string, WaterParameterNorm> norms)
    {
        _norms = norms;
    }

    public List<ParameterCheckResult> Analyze(WaterSample sample)
    {
        var results = new List<ParameterCheckResult>();

        foreach (var parameter in sample.Parameters)
        {
            if (!_norms.TryGetValue(parameter.Key, out var norm))
            {
                continue;
            }

            var result = norm.Check(parameter.Value);
            results.Add(result);
        }

        sample.OverallStatus = CalculateOverallStatus(results);

        return results;
    }

    private static WaterStatus CalculateOverallStatus(List<ParameterCheckResult> results)
    {
        if (results.Any(result => result.Status == WaterStatus.Critical))
        {
            return WaterStatus.Critical;
        }

        if (results.Any(result => result.Status == WaterStatus.Warning))
        {
            return WaterStatus.Warning;
        }

        return WaterStatus.Normal;
    }
}