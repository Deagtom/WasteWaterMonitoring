using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.Services;

public class NormRepository
{
    public IReadOnlyDictionary<string, WaterParameterNorm> GetNorms()
    {
        var norms = new List<WaterParameterNorm>
        {
            new()
            {
                Key = "ph",
                Name = "pH",
                Unit = "",
                MinValue = 6.5,
                MaxValue = 8.5,
                WarningMinValue = 6.8,
                WarningMaxValue = 8.2
            },

            new()
            {
                Key = "temperature",
                Name = "Температура",
                Unit = "°C",
                MaxValue = 35,
                WarningMaxValue = 30
            },

            new()
            {
                Key = "turbidity",
                Name = "Мутность",
                Unit = "мг/л",
                MaxValue = 2.6,
                WarningMaxValue = 2.0
            },

            new()
            {
                Key = "ammonium",
                Name = "Аммоний",
                Unit = "мг/л",
                MaxValue = 2.0,
                WarningMaxValue = 1.6
            },

            new()
            {
                Key = "nitrates",
                Name = "Нитраты",
                Unit = "мг/л",
                MaxValue = 45,
                WarningMaxValue = 36
            },

            new()
            {
                Key = "phosphates",
                Name = "Фосфаты",
                Unit = "мг/л",
                MaxValue = 3.5,
                WarningMaxValue = 2.8
            },

            new()
            {
                Key = "oil_products",
                Name = "Нефтепродукты",
                Unit = "мг/л",
                MaxValue = 0.3,
                WarningMaxValue = 0.24
            },

            new()
            {
                Key = "suspended_solids",
                Name = "Взвешенные вещества",
                Unit = "мг/л",
                MaxValue = 10,
                WarningMaxValue = 8
            },

            new()
            {
                Key = "cod",
                Name = "ХПК",
                Unit = "мгО₂/л",
                MaxValue = 30,
                WarningMaxValue = 24
            }
        };

        return norms.ToDictionary(
            norm => norm.Key,
            norm => norm,
            StringComparer.OrdinalIgnoreCase
        );
    }
}