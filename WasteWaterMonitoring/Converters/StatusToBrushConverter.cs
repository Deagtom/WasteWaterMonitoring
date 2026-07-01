using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.Converters;

public class StatusToBrushConverter : IValueConverter
{
    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        if (value is not WaterStatus status)
        {
            return new SolidColorBrush(Color.FromRgb(148, 163, 184));
        }

        return status switch
        {
            WaterStatus.Normal => new SolidColorBrush(Color.FromRgb(34, 197, 94)),
            WaterStatus.Warning => new SolidColorBrush(Color.FromRgb(245, 158, 11)),
            WaterStatus.Critical => new SolidColorBrush(Color.FromRgb(239, 68, 68)),
            _ => new SolidColorBrush(Color.FromRgb(148, 163, 184))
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