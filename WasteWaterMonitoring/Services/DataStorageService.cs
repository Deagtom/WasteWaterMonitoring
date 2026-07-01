using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.Services;

public class DataStorageService
{
    private readonly string _dataDirectory;
    private readonly string _historyFilePath;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public DataStorageService()
    {
        _dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        _historyFilePath = Path.Combine(_dataDirectory, "monitoring_history.json");
    }

    public List<WaterSample> LoadHistory()
    {
        try
        {
            if (!File.Exists(_historyFilePath))
            {
                return new List<WaterSample>();
            }

            var json = File.ReadAllText(_historyFilePath);

            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<WaterSample>();
            }

            return JsonSerializer.Deserialize<List<WaterSample>>(json, JsonOptions)
                   ?? new List<WaterSample>();
        }
        catch
        {
            return new List<WaterSample>();
        }
    }

    public void SaveHistory(IReadOnlyList<WaterSample> samples)
    {
        Directory.CreateDirectory(_dataDirectory);

        var json = JsonSerializer.Serialize(samples, JsonOptions);

        File.WriteAllText(_historyFilePath, json);
    }

    public void ClearHistory()
    {
        if (File.Exists(_historyFilePath))
        {
            File.Delete(_historyFilePath);
        }
    }
}