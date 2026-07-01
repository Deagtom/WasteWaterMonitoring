using System.Globalization;
using System.Windows.Data;
using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.Converters;

public class StatusToTextConverter : IValueConverter
{
    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        if (value is not WaterStatus status)
        {
            return "Нет данных";
        }

        return status switch
        {
            WaterStatus.Normal => "Норма",
            WaterStatus.Warning => "Предупреждение",
            WaterStatus.Critical => "Превышение",
            _ => "Неизвестно"
        };
    }

    public object ConvertBack(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}